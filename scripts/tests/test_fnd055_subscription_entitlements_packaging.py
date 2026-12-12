"""FND-055 subscription entitlements packaging contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ENT_BASE = ROOT / "schemas" / "architecture" / "subscription-entitlements-packaging"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ENT_MODULE = ROOT / "scripts" / "integration" / "fnd055_subscription_entitlements_packaging.py"


def _load_entitlements():
    spec = importlib.util.spec_from_file_location(
        "fnd055_subscription_entitlements_packaging", ENT_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


ent_mod = _load_entitlements()


class SubscriptionEntitlementsPackagingSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ENT_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = ent_mod.build_sample_offline_fixture_subscription_entitlements_packaging(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["subscriptionEntitlementsPackagingPlanningOnly"])

    def test_offline_fixture_entitlements_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = ent_mod.build_sample_offline_fixture_subscription_entitlements_packaging(declared)
        self.assertEqual(document["entitlementsVerdict"]["verdict"], "entitlements_gap")
        self.assertGreaterEqual(document["summary"]["upgradePathCount"], 1)

    def test_free_tier_plan_ready_yields_entitlements_plan_ready(self) -> None:
        verdict = ent_mod.derive_entitlements_verdict(free_tier_verdict="free_tier_plan_ready")
        self.assertEqual(verdict["verdict"], "entitlements_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ENT_BASE / "fixtures" / "invalid-missing-entitlement-gates.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()