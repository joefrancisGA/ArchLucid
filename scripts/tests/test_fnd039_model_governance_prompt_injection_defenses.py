"""FND-039 model governance prompt-injection defenses contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
GOV_BASE = ROOT / "schemas" / "architecture" / "model-governance-prompt-injection-defenses"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
GOV_MODULE = ROOT / "scripts" / "integration" / "fnd039_model_governance_prompt_injection_defenses.py"


def _load_gov():
    spec = importlib.util.spec_from_file_location(
        "fnd039_model_governance_prompt_injection_defenses", GOV_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


gov_mod = _load_gov()


class ModelGovernancePromptInjectionDefensesSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((GOV_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = gov_mod.build_sample_offline_fixture_model_governance(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryGovernanceOnly"])

    def test_offline_fixture_needs_hardening(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = gov_mod.build_sample_offline_fixture_model_governance(declared)
        self.assertEqual(document["governanceVerdict"]["verdict"], "needs_hardening")
        degraded = [row for row in document["injectionDefenses"] if row["status"] == "degraded"]
        self.assertEqual(len(degraded), 1)

    def test_tool_scopes_deny_by_default(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = gov_mod.build_sample_offline_fixture_model_governance(declared)
        self.assertTrue(all(row["denyByDefault"] for row in document["toolScopes"]))

    def test_calibrated_fp_fn_yields_sufficient_verdict(self) -> None:
        defenses = gov_mod.build_injection_defenses(calibration_verdict="calibrated")
        verdict = gov_mod.derive_governance_verdict(defenses)
        self.assertEqual(verdict["verdict"], "sufficient")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (GOV_BASE / "fixtures" / "invalid-missing-trust-boundaries.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()