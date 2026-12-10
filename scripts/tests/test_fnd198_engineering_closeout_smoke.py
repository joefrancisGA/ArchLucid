#!/usr/bin/env python3
"""Smoke: FND-198 engineering closeout and ACTIVE backlog hygiene."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND198_ENGINEERING_CLOSEOUT.md"
WORKFLOW = ROOT / ".github" / "workflows" / "fnd198-vendor-neutral-ports.yml"
CI_CHECK = ROOT / "scripts" / "ci" / "check_fnd198_vendor_neutral_ports.sh"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd198EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_ci_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering complete", text)
        self.assertIn("iembeddinggenerationclient", text)
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(CI_CHECK.is_file())

    def test_active_backlog_has_no_fnd198_table_row(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-198", active)
        row = re.search(r"^\|\s*FND-198\s*\|", active, re.MULTILINE)
        self.assertIsNone(row, msg="FND-198 must not remain in the ACTIVE table after closeout")


if __name__ == "__main__":
    unittest.main()