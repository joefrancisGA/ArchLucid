#!/usr/bin/env python3
"""Smoke: FND-167 engineering closeout and ACTIVE backlog hygiene."""

from __future__ import annotations

import re
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND167_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
RECONCILE = ROOT / "scripts" / "ci" / "reconcile_test_scope.py"
WORKFLOW = ROOT / ".github/workflows/fnd167-test-governance-reconciliation.yml"
_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd167EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_workflow_present(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertIn("TG-AUD-05", CLOSEOUT.read_text(encoding="utf-8"))
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(RECONCILE.is_file())

    def test_active_backlog_closed_and_row_removed(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-167", text)
        table_ids = set(_ROW.findall(text))
        self.assertNotIn("FND-167", table_ids)

    def test_verify_inventories_exits_zero(self) -> None:
        result = subprocess.run(
            [sys.executable, str(RECONCILE), "verify-inventories"],
            cwd=str(ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, result.returncode, msg=result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()