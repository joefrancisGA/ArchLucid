"""FND-037 risk reduction impact estimator contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ESTIMATOR_BASE = ROOT / "schemas" / "architecture" / "risk-reduction-impact-estimator"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ESTIMATOR_MODULE = ROOT / "scripts" / "integration" / "fnd037_risk_reduction_impact_estimator.py"


def _load_estimator():
    spec = importlib.util.spec_from_file_location("fnd037_risk_reduction_impact_estimator", ESTIMATOR_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


estimator_mod = _load_estimator()


class RiskReductionImpactEstimatorSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ESTIMATOR_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = estimator_mod.build_sample_offline_fixture_risk_reduction_impact(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryEstimateOnly"])

    def test_offline_fixture_bounded_only(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = estimator_mod.build_sample_offline_fixture_risk_reduction_impact(declared)
        self.assertEqual(document["impactVerdict"]["verdict"], "bounded_only")
        estimate = document["impactEstimates"][0]
        self.assertEqual(estimate["estimatedPeopleProtected"], 0)
        self.assertGreater(estimate["uncertaintyUpper"], 0)

    def test_advantage_demonstrated_yields_quantified(self) -> None:
        segment = estimator_mod.default_workspace_segment(
            {
                "projectId": "33333333-3333-4333-8333-333333333333",
            }
        )
        measurement_document = {
            "measurementDocumentId": "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
            "measurementVerdict": {"verdict": "advantage_demonstrated"},
            "advantageMetrics": {"verifiedRemediationCount": 1},
        }
        estimate = estimator_mod.build_impact_estimate_for_measurement(
            segment,
            measurement_document=measurement_document,
            measurement_document_id=measurement_document["measurementDocumentId"],
        )
        verdict = estimator_mod.derive_impact_verdict([estimate])
        self.assertEqual(estimate["causalEvidenceGrade"], "inferred")
        self.assertEqual(verdict["verdict"], "quantified")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ESTIMATOR_BASE / "fixtures" / "invalid-missing-impact-estimates.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()