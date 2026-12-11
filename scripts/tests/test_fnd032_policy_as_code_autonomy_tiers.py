"""FND-032 policy-as-code autonomy tiers contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
POLICY_BASE = ROOT / "schemas" / "architecture" / "policy-as-code-autonomy-tiers"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
POLICY_MODULE = ROOT / "scripts" / "integration" / "fnd032_policy_as_code_autonomy_tiers.py"


def _load_policy():
    spec = importlib.util.spec_from_file_location("fnd032_policy_as_code_autonomy_tiers", POLICY_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


policy_mod = _load_policy()


class PolicyAsCodeAutonomyTiersSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((POLICY_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = policy_mod.build_sample_offline_fixture_autonomy_policy(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["denyByDefault"])
        self.assertEqual(document["assignedAutonomyTier"], "stage")

    def test_deploy_explicitly_denied(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = policy_mod.build_sample_offline_fixture_autonomy_policy(declared)
        deploy = next(row for row in document["effectiveGrants"] if row["capabilityId"] == "remediation.deploy")
        self.assertEqual(deploy["grantStatus"], "denied_explicit")

    def test_stage_tier_grants_stage_capabilities(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = policy_mod.build_sample_offline_fixture_autonomy_policy(declared)
        granted_ids = {
            row["capabilityId"] for row in document["effectiveGrants"] if row["grantStatus"] == "granted"
        }
        self.assertEqual(granted_ids, {"remediation.observe", "remediation.recommend", "remediation.stage"})

    def test_approve_denied_insufficient_tier(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = policy_mod.build_sample_offline_fixture_autonomy_policy(declared)
        approve = next(row for row in document["effectiveGrants"] if row["capabilityId"] == "remediation.approve")
        self.assertEqual(approve["grantStatus"], "denied_insufficient_tier")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (POLICY_BASE / "fixtures" / "invalid-missing-tier-definitions.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()