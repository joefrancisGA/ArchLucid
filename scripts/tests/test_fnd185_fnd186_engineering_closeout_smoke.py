#!/usr/bin/env python3
"""Smoke: FND-185/186 engineering closeout doc and backlog removal."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND185_FND186_ENGINEERING_CLOSEOUT.md"
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd185Fnd186EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_doc_lists_shipped_surfaces(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("ai-workload-identity-bindings", text)
        self.assertIn("engineering complete", text)

    def test_high_table_has_no_active_ai_exposure_rows(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        ai_section_start = backlog.find("#### 2.0 foundations — SecureNow AI agent exposure")
        self.assertGreater(ai_section_start, 0)
        end = backlog.find("### Medium", ai_section_start)
        self.assertGreater(end, ai_section_start)
        ai_section = backlog[ai_section_start:end]
        self.assertNotIn("| ID | Technical item |", ai_section)


if __name__ == "__main__":
    unittest.main()