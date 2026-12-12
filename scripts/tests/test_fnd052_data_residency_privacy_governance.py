"""FND-052 data residency and privacy governance contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
RES_BASE = ROOT / "schemas" / "architecture" / "data-residency-privacy-governance"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
RES_MODULE = ROOT / "scripts" / "integration" / "fnd052_data_residency_privacy_governance.py"


def _load_residency():
    spec = importlib.util.spec_from_file_location(
        "fnd052_data_residency_privacy_governance", RES_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


res_mod = _load_residency()


class DataResidencyPrivacyGovernanceSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((RES_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = res_mod.build_sample_offline_fixture_data_residency_privacy_governance(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["dataResidencyPrivacyGovernancePlanningOnly"])

    def test_offline_fixture_residency_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = res_mod.build_sample_offline_fixture_data_residency_privacy_governance(declared)
        self.assertEqual(document["residencyPrivacyVerdict"]["verdict"], "residency_gap")
        self.assertGreaterEqual(document["summary"]["regionalRoutingPolicyCount"], 1)

    def test_recovery_plan_ready_yields_governance_ready(self) -> None:
        verdict = res_mod.derive_residency_privacy_verdict(disaster_recovery_verdict="recovery_plan_ready")
        self.assertEqual(verdict["verdict"], "residency_governance_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (RES_BASE / "fixtures" / "invalid-missing-privacy-policies.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()