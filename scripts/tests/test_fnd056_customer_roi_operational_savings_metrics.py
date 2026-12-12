"""FND-056 customer ROI operational savings metrics contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ROI_BASE = ROOT / "schemas" / "architecture" / "customer-roi-operational-savings-metrics"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ROI_MODULE = ROOT / "scripts" / "integration" / "fnd056_customer_roi_operational_savings_metrics.py"


def _load_roi():
    spec = importlib.util.spec_from_file_location(
        "fnd056_customer_roi_operational_savings_metrics", ROI_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


roi_mod = _load_roi()


class CustomerRoiOperationalSavingsMetricsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ROI_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = roi_mod.build_sample_offline_fixture_customer_roi_operational_savings_metrics(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["customerRoiOperationalSavingsPlanningOnly"])

    def test_offline_fixture_roi_metrics_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = roi_mod.build_sample_offline_fixture_customer_roi_operational_savings_metrics(declared)
        self.assertEqual(document["roiMetricsVerdict"]["verdict"], "roi_metrics_gap")

    def test_entitlements_plan_ready_yields_roi_ready(self) -> None:
        verdict = roi_mod.derive_roi_metrics_verdict(entitlements_verdict="entitlements_plan_ready")
        self.assertEqual(verdict["verdict"], "roi_metrics_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ROI_BASE / "fixtures" / "invalid-missing-roi-metrics.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()