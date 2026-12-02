"""Tests for V1 scale envelope evidence pack."""

from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

_CI_DIR = Path(__file__).resolve().parents[1]
if str(_CI_DIR) not in sys.path:
    sys.path.insert(0, str(_CI_DIR))

from report_scale_envelope_evidence import build_scale_envelope_summary, format_markdown


class TestReportScaleEnvelopeEvidence(unittest.TestCase):
    def test_summary_separates_measured_configured_untested(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            baseline_path = Path(tmp) / "baseline.json"
            baseline_path.write_text(
                json.dumps({
                    "disposition": "COLLECTED",
                    "steps": [{"stepKey": "commit", "status": "RUN", "elapsedMs": 25}],
                }),
                encoding="utf-8",
            )

            summary = build_scale_envelope_summary(
                performance_baseline_path=baseline_path,
                k6_summary_path=None,
            )

        self.assertGreater(len(summary["measured_evidence"]), 0)
        self.assertGreater(len(summary["configured_targets"]), 0)
        self.assertGreater(len(summary["untested_assumptions"]), 0)

    def test_markdown_does_not_claim_multi_region_sla(self) -> None:
        summary = build_scale_envelope_summary(
            performance_baseline_path=None,
            k6_summary_path=None,
        )
        md = format_markdown(summary)

        self.assertIn("multi-region active/active", md)
        self.assertIn("load-test", md.lower())


    def test_placeholder_artifacts_do_not_prove_latency_was_measured(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            baseline_path = root / "baseline.json"
            k6_path = root / "k6.json"
            baseline_path.write_text(
                json.dumps({"disposition": "NOT_COLLECTED", "steps": []}), encoding="utf-8"
            )
            k6_path.write_text(json.dumps({"metrics": {}}), encoding="utf-8")
            summary = build_scale_envelope_summary(
                performance_baseline_path=baseline_path, k6_summary_path=k6_path
            )

        self.assertEqual(summary["measured_evidence"], [])
        self.assertIn("first-pilot-step-latencies", {row["signal"] for row in summary["untested_assumptions"]})

    def test_raw_k6_summary_can_supply_measured_evidence_without_staging_timings(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            k6_path = Path(tmp) / "k6.json"
            k6_path.write_text(
                json.dumps({"metrics": {"http_req_duration": {"values": {"p(95)": 42.5}}}}),
                encoding="utf-8",
            )
            summary = build_scale_envelope_summary(
                performance_baseline_path=None, k6_summary_path=k6_path
            )

        self.assertEqual([row["signal"] for row in summary["measured_evidence"]], ["k6-summary-attached"])


if __name__ == "__main__":
    unittest.main()
