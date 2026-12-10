#!/usr/bin/env python3
"""Smoke: FND-171 engineering closeout and ACTIVE backlog hygiene."""

from __future__ import annotations

import json
import re
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND171_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
RECONCILE = ROOT / "scripts" / "ci" / "reconcile_oracle_traceability.py"
WORKFLOW = ROOT / ".github/workflows/fnd171-oracle-traceability-reconciliation.yml"
_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd171EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_workflow_present(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertIn("independent-oracles.json", CLOSEOUT.read_text(encoding="utf-8"))
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(RECONCILE.is_file())

    def test_active_backlog_records_closure(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-171", text)
        table_ids = set(_ROW.findall(text))
        self.assertNotIn("FND-171", table_ids)

    def test_verify_exits_zero_at_head(self) -> None:
        head = subprocess.check_output(
            ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
            text=True,
        ).strip()
        result = subprocess.run(
            [sys.executable, str(RECONCILE), "verify", "--head", head],
            cwd=str(ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, result.returncode, msg=result.stdout + result.stderr)
        payload = json.loads(result.stdout)
        self.assertEqual("complete", payload["status"])


if __name__ == "__main__":
    unittest.main()