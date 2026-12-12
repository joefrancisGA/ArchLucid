"""FND-054 free-tier assessment isolation quotas contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
FT_BASE = ROOT / "schemas" / "architecture" / "free-tier-assessment-isolation-quotas"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
FT_MODULE = ROOT / "scripts" / "integration" / "fnd054_free_tier_assessment_isolation_quotas.py"


def _load_free_tier():
    spec = importlib.util.spec_from_file_location(
        "fnd054_free_tier_assessment_isolation_quotas", FT_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


ft_mod = _load_free_tier()


class FreeTierAssessmentIsolationQuotasSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((FT_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = ft_mod.build_sample_offline_fixture_free_tier_assessment_isolation_quotas(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["freeTierAssessmentIsolationQuotasPlanningOnly"])

    def test_offline_fixture_free_tier_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = ft_mod.build_sample_offline_fixture_free_tier_assessment_isolation_quotas(declared)
        self.assertEqual(document["freeTierVerdict"]["verdict"], "free_tier_gap")
        self.assertGreaterEqual(document["summary"]["assessmentQuotaCount"], 1)

    def test_onboarding_plan_ready_yields_free_tier_plan_ready(self) -> None:
        verdict = ft_mod.derive_free_tier_verdict(onboarding_verdict="onboarding_plan_ready")
        self.assertEqual(verdict["verdict"], "free_tier_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (FT_BASE / "fixtures" / "invalid-missing-isolation-quotas.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()