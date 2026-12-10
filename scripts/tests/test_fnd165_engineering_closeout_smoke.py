#!/usr/bin/env python3
"""Smoke: FND-165 engineering closeout and ACTIVE backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND165_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
WORKFLOW = ROOT / ".github/workflows/pr-test-integrity-report.yml"
RECONCILE_WORKFLOW = ROOT / ".github/workflows/fnd165-test-integrity-reconciliation.yml"
_ROW = re.compile(r"^\|\|?\s*FND-165\s*\|", re.MULTILINE)


class Fnd165EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_workflows_present(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("report_test_integrity_diff.py", text)
        self.assertIn("TG-AUD-03", text)
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(RECONCILE_WORKFLOW.is_file())

    def test_report_workflow_manual_input_contract(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n(?:\s+.+\n)*?\s*base_sha:\s*\n")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n(?:\s+.+\n)*?\s*head_sha:\s*\n")
        self.assertRegex(workflow, r"\$\{\{\s*inputs\.base_sha\s*\}\}")
        self.assertRegex(workflow, r"\$\{\{\s*inputs\.head_sha\s*\}\}")
        self.assertNotIn("github.event.pull_request", workflow)

    def test_active_backlog_records_closure(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-165", text)
        self.assertIsNone(_ROW.search(text), msg="FND-165 must not remain in the ACTIVE table after closeout")


if __name__ == "__main__":
    unittest.main()