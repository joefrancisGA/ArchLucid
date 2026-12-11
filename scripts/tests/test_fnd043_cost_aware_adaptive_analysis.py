"""FND-043 cost-aware adaptive analysis contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ADAPTIVE_BASE = ROOT / "schemas" / "architecture" / "cost-aware-adaptive-analysis"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ADAPTIVE_MODULE = ROOT / "scripts" / "integration" / "fnd043_cost_aware_adaptive_analysis.py"


def _load_adaptive():
    spec = importlib.util.spec_from_file_location(
        "fnd043_cost_aware_adaptive_analysis", ADAPTIVE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


adaptive_mod = _load_adaptive()


class CostAwareAdaptiveAnalysisSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ADAPTIVE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = adaptive_mod.build_sample_offline_fixture_cost_aware_adaptive_analysis(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["budgetAwarePlanningOnly"])

    def test_offline_fixture_staged_throttle(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = adaptive_mod.build_sample_offline_fixture_cost_aware_adaptive_analysis(declared)
        self.assertEqual(document["analysisControlVerdict"]["verdict"], "staged_throttle")
        self.assertEqual(document["summary"]["stageCount"], 2)

    def test_citation_gate_stop_rule_present(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = adaptive_mod.build_sample_offline_fixture_cost_aware_adaptive_analysis(declared)
        triggers = {row["triggerKind"] for row in document["stopRules"]}
        self.assertIn("citation_gate_active", triggers)

    def test_full_depth_when_citations_complete(self) -> None:
        budget = adaptive_mod.standard_compute_budget_envelope()
        stages = adaptive_mod.standard_analysis_stages(throttle=False)
        verdict = adaptive_mod.derive_analysis_control_verdict(
            explanation_verdict="citations_complete",
            stages=stages,
            budget=budget,
        )
        self.assertEqual(verdict["verdict"], "proceed_full_depth")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ADAPTIVE_BASE / "fixtures" / "invalid-missing-analysis-stages.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()