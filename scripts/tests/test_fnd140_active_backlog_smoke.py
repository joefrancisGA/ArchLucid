#!/usr/bin/env python3
"""Smoke: ACTIVE_TECHNICAL_BACKLOG FND-140 row references shipped engineering artifacts."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs/ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd140ActiveBacklogSmokeTests(unittest.TestCase):
    def test_fnd140_row_references_engineering_evidence(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        section_start = text.find("| FND-140 |")
        if section_start == -1:
            self.fail("Expected to find backlog row marker '| FND-140 |' in ACTIVE_TECHNICAL_BACKLOG.md")
        section = text[section_start : section_start + 1200]
        self.assertIn("FND140_CONDITIONAL_RISK_ACCEPTANCE.md", section)
        self.assertIn("FND140_ENGINEERING_CLOSEOUT.md", section)
        self.assertIn("FND140_PREFLIGHT_GATES.md", section)
        self.assertIn("LATEST", section)
        self.assertIn("Engineering slice shipped", section)


if __name__ == "__main__":
    unittest.main()