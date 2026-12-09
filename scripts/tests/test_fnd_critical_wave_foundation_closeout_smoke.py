#!/usr/bin/env python3
"""Smoke: FND-151–156 / FND-173–176 / FND-181–184 foundation closeouts and ACTIVE hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUTS = (
    ROOT / "docs/assurance/FND151_156_FOUNDATION_ENGINEERING_CLOSEOUT.md",
    ROOT / "docs/assurance/FND173_176_FOUNDATION_ENGINEERING_CLOSEOUT.md",
    ROOT / "docs/assurance/FND181_184_FOUNDATION_ENGINEERING_CLOSEOUT.md",
)
_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)
_REMOVED = (
    "FND-151", "FND-152", "FND-153", "FND-154", "FND-155", "FND-156",
    "FND-173", "FND-174", "FND-175", "FND-176",
    "FND-181", "FND-182", "FND-183", "FND-184",
)


class FndCriticalWaveFoundationCloseoutSmokeTests(unittest.TestCase):
    def test_closeouts_exist(self) -> None:
        for path in CLOSEOUTS:
            self.assertTrue(path.is_file(), path)
            self.assertIn("foundation", path.read_text(encoding="utf-8").lower())

    def test_active_rows_removed(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-151–156", text)
        rows = set(_ROW.findall(text))
        for fid in _REMOVED:
            self.assertNotIn(fid, rows, fid)


if __name__ == "__main__":
    unittest.main()