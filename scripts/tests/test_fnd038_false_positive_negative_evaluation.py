"""FND-038 false-positive / false-negative evaluation contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
FP_FN_BASE = ROOT / "schemas" / "architecture" / "false-positive-negative-evaluation"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
FP_FN_MODULE = ROOT / "scripts" / "integration" / "fnd038_false_positive_negative_evaluation.py"


def _load_fp_fn():
    spec = importlib.util.spec_from_file_location("fnd038_false_positive_negative_evaluation", FP_FN_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


fp_fn_mod = _load_fp_fn()


class FalsePositiveNegativeEvaluationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((FP_FN_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = fp_fn_mod.build_sample_offline_fixture_fp_fn_evaluation(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryOnly"])

    def test_offline_fixture_under_sampled(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = fp_fn_mod.build_sample_offline_fixture_fp_fn_evaluation(declared)
        self.assertEqual(document["evaluationVerdict"]["verdict"], "under_sampled")
        self.assertLess(document["calibrationMetrics"]["adjudicatedSampleSize"], 30)

    def test_conformal_pilot_includes_prediction_counts(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = fp_fn_mod.build_sample_offline_fixture_fp_fn_evaluation(declared)
        pilot = document["conformalRoutingPilot"]
        total = (
            pilot["singletonPredictionCount"]
            + pilot["multiPredictionCount"]
            + pilot["emptyPredictionCount"]
        )
        self.assertEqual(total, pilot["evaluatedCaseCount"])

    def test_calibrated_when_sample_and_coverage_sufficient(self) -> None:
        metrics = fp_fn_mod.default_offline_calibration_metrics(under_sampled=False)
        pilot = fp_fn_mod.default_conformal_routing_pilot(under_sampled=False)
        verdict = fp_fn_mod.derive_fp_fn_evaluation_verdict(
            metrics=metrics,
            pilot=pilot,
            coverage_findings=[],
        )
        self.assertEqual(verdict["verdict"], "calibrated")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads((FP_FN_BASE / "fixtures" / "invalid-missing-calibration.json").read_text(encoding="utf-8"))
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()