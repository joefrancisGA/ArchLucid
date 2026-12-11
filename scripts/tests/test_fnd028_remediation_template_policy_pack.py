"""FND-028 remediation template policy pack contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
PACK_BASE = ROOT / "schemas" / "architecture" / "remediation-template-policy-pack"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
PACK_MODULE = ROOT / "scripts" / "integration" / "fnd028_remediation_template_policy_pack.py"


def _load_pack():
    spec = importlib.util.spec_from_file_location(
        "fnd028_remediation_template_policy_pack", PACK_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


pack_mod = _load_pack()


class RemediationTemplatePolicyPackSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((PACK_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = pack_mod.build_sample_offline_fixture_template_pack(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["templateCount"], 2)
        self.assertEqual(document["summary"]["validBindingCount"], 1)
        self.assertEqual(document["summary"]["invalidBindingCount"], 1)

    def test_missing_required_parameter_detected(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = pack_mod.build_sample_offline_fixture_template_pack(declared)
        invalid_bindings = [
            row for row in document["templateBindings"] if row["validationStatus"] == "missing_required_parameter"
        ]
        self.assertEqual(len(invalid_bindings), 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (PACK_BASE / "fixtures" / "invalid-missing-policy-packs.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()