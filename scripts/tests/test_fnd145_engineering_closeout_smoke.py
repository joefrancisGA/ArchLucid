#!/usr/bin/env python3
"""Smoke: FND-145 engineering closeout and ACTIVE backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND145_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
WORKFLOW = ROOT / ".github/workflows/fnd145-systemic-remediation.yml"
WORLDS = ROOT / "tests/assurance/fnd145/systemic-worlds.json"
_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd145EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_artifacts_and_workflow(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(WORLDS.is_file())
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("SystemicRemediationPortfolioAssuranceTests", workflow)
        self.assertIn("test_evaluate_systemic_remediation", workflow)

    def test_active_backlog_row_removed(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-142 through FND-145", text)
        for fid in ("FND-142", "FND-143", "FND-144", "FND-145"):
            self.assertNotIn(fid, set(_ROW.findall(text)))


if __name__ == "__main__":
    unittest.main()