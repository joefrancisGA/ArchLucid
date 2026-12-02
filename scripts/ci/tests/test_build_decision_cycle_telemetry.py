"""Tests for build_decision_cycle_telemetry.py."""

from __future__ import annotations

import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

from scripts.ci.build_decision_cycle_telemetry import build_summary

REPO_ROOT = Path(__file__).resolve().parents[3]
SCRIPT = REPO_ROOT / "scripts" / "ci" / "build_decision_cycle_telemetry.py"
TEMPLATE = REPO_ROOT / "docs" / "go-to-market" / "templates" / "decision-cycle-events.template.json"


class DecisionCycleTelemetryTests(unittest.TestCase):
    def test_accounts_without_pilot_start_do_not_enter_demo_to_pilot_median(self) -> None:
        summary = build_summary({"events": [
            {"accountLabel": "completed", "eventType": "demo_complete",
             "occurredUtc": "2026-11-01T09:00:00Z"},
            {"accountLabel": "completed", "eventType": "pilot_start",
             "occurredUtc": "2026-11-01T15:00:00Z"},
            {"accountLabel": "waiting", "eventType": "demo_complete",
             "occurredUtc": "2026-11-01T09:00:00Z"},
        ]})

        self.assertEqual(2, summary["accountCount"])
        self.assertEqual(6.0, summary["cohortMediansHours"]["demoToPilot"])
        waiting = next(row for row in summary["accounts"] if row["accountLabel"] == "waiting")
        self.assertIn("pilot_start", waiting["missingMilestones"])
        self.assertNotIn("demoToPilotHours", waiting["durationsHours"])

    def test_template_builds_summary_with_medians(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out_json = root / "summary.json"
            completed = subprocess.run(
                [
                    sys.executable,
                    str(SCRIPT),
                    "--events-json",
                    str(TEMPLATE),
                    "--json-out",
                    str(out_json),
                    "--markdown-out",
                    str(root / "summary.md"),
                ],
                cwd=REPO_ROOT,
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(0, completed.returncode, msg=completed.stderr)

            payload = json.loads(out_json.read_text(encoding="utf-8"))
            self.assertEqual("archlucid.decision-cycle-telemetry-summary.v1", payload["schema"])
            self.assertEqual(1, payload["accountCount"])
            self.assertIsNotNone(payload["cohortMediansHours"]["demoToPilot"])


if __name__ == "__main__":
    unittest.main()
