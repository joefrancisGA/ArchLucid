#!/usr/bin/env python3
"""Smoke: FND-193 engineering closeout doc and ACTIVE backlog hygiene."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND193_ENGINEERING_CLOSEOUT.md"
WORKFLOW = ROOT / ".github" / "workflows" / "fnd193-ai-agent-exposure-assurance.yml"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
ORACLE = ROOT / "tests" / "assurance" / "fnd193" / "ai-agent-exposure-regression-cases.json"


class Fnd193EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_workflow_exist(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering complete", text)
        self.assertTrue(WORKFLOW.is_file())

    def test_active_backlog_has_no_fnd193_table_row(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-193", text, msg="missing ACTIVE closed-FND-193 changelog bullet")
        row = re.search(r"^\|+\s*\**FND-193\**\s*\|", text, re.MULTILINE)
        self.assertIsNone(row, msg="FND-193 must not remain in the ACTIVE table after engineering closeout")

    def test_oracle_scope_covers_fnd190(self) -> None:
        scope = ORACLE.read_text(encoding="utf-8")
        self.assertIn("FND-190", scope)


if __name__ == "__main__":
    unittest.main()