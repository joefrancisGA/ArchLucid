"""FND-045 resilience contingency analysis contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
RESILIENCE_BASE = ROOT / "schemas" / "architecture" / "resilience-contingency-analysis"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
RESILIENCE_MODULE = ROOT / "scripts" / "integration" / "fnd045_resilience_contingency_analysis.py"


def _load_resilience():
    spec = importlib.util.spec_from_file_location(
        "fnd045_resilience_contingency_analysis", RESILIENCE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


resilience_mod = _load_resilience()


class ResilienceContingencyAnalysisSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((RESILIENCE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = resilience_mod.build_sample_offline_fixture_resilience_contingency_analysis(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryResilienceOnly"])

    def test_offline_fixture_continuity_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = resilience_mod.build_sample_offline_fixture_resilience_contingency_analysis(declared)
        self.assertEqual(document["resilienceVerdict"]["verdict"], "continuity_gap")
        self.assertEqual(document["summary"]["commonModeScenarioCount"], 0)

    def test_critical_service_tier_present(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = resilience_mod.build_sample_offline_fixture_resilience_contingency_analysis(declared)
        self.assertGreaterEqual(document["summary"]["criticalServiceCount"], 1)

    def test_full_counterfactual_adds_common_mode(self) -> None:
        scenarios = resilience_mod.standard_dependency_failure_scenarios(include_common_mode=True)
        self.assertEqual(resilience_mod.summarize_resilience_contingency_document(
            {
                "dependencyFailureScenarios": scenarios,
                "continuityAssessments": resilience_mod.standard_continuity_assessments(),
            }
        )["commonModeScenarioCount"], 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (RESILIENCE_BASE / "fixtures" / "invalid-missing-continuity-assessments.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()