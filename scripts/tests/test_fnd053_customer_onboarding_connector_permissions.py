"""FND-053 customer onboarding connector permissions contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ONB_BASE = ROOT / "schemas" / "architecture" / "customer-onboarding-connector-permissions"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONB_MODULE = ROOT / "scripts" / "integration" / "fnd053_customer_onboarding_connector_permissions.py"


def _load_onboarding():
    spec = importlib.util.spec_from_file_location(
        "fnd053_customer_onboarding_connector_permissions", ONB_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


onb_mod = _load_onboarding()


class CustomerOnboardingConnectorPermissionsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ONB_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = onb_mod.build_sample_offline_fixture_customer_onboarding_connector_permissions(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["customerOnboardingConnectorPermissionsPlanningOnly"])

    def test_offline_fixture_onboarding_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = onb_mod.build_sample_offline_fixture_customer_onboarding_connector_permissions(declared)
        self.assertEqual(document["onboardingVerdict"]["verdict"], "onboarding_gap")
        self.assertGreaterEqual(document["summary"]["readOnlyBootstrapCount"], 1)

    def test_residency_governance_ready_yields_plan_ready(self) -> None:
        verdict = onb_mod.derive_onboarding_verdict(residency_privacy_verdict="residency_governance_ready")
        self.assertEqual(verdict["verdict"], "onboarding_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ONB_BASE / "fixtures" / "invalid-missing-connector-permissions.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()