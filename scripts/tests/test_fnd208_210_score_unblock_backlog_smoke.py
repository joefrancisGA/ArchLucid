#!/usr/bin/env python3
"""Smoke: FND-208–211 score-movement plan, closeout, and backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
PLAN = ROOT / "docs" / "architecture" / "FORTY_SEVEN_QUALITY_SCORE_UNBLOCK_FND_PLAN.md"

_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd208210ScoreUnblockBacklogSmokeTests(unittest.TestCase):
    def test_score_movement_section_points_at_closeout(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        section = re.search(
            r"#### 2\.0 foundations — 47-quality score movement \(0\).*?(?=\n#### )",
            backlog,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(section, "47-quality score movement section missing")
        table = section.group(0)
        for fnd_id in ("FND-208", "FND-209", "FND-210", "FND-211"):
            self.assertNotIn(f"| {fnd_id} |", table)

        self.assertIn("FND208_211_ENGINEERING_CLOSEOUT.md", backlog)
        self.assertIn("| Medium | 15 | 2 | 3 | 20 |", backlog)
        self.assertIn("FORTY_SEVEN_QUALITY_SCORE_UNBLOCK_FND_PLAN.md", backlog)

    def test_low_foundations_table_does_not_reuse_these_ids(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        low_section = re.search(
            r"### Low\s*\n\n#### 2\.0 foundations \(\d+\)\s*\n\n\| ID \|.*?(?=\n## |\Z)",
            backlog,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(low_section, "Low 2.0 foundations table missing")
        low_ids = set(_ROW.findall(low_section.group(0)))
        for fnd_id in ("FND-208", "FND-209", "FND-210", "FND-211"):
            self.assertNotIn(fnd_id, low_ids)

    def test_plan_keeps_score_movement_inside_the_desk_caps(self) -> None:
        plan = PLAN.read_text(encoding="utf-8")
        self.assertIn("FRESH_DESK_2026_11_15_FULL_RESCORE.md", plan)
        self.assertIn("9199/120", plan)
        self.assertIn("9574/120", plan)
        self.assertIn("PathRankingEngine", plan)
        self.assertIn("commercial-b", plan)
        self.assertIn("owner-proof", plan)
        self.assertIn("substrate", plan)
        self.assertIn("G-REAL-05", plan)
        self.assertIn("G-ASSURANCE-02", plan)
        self.assertIn("does not authorize implementation", plan.lower())
        self.assertIn("FND-211", plan)
        self.assertIn("0.9792", plan)
        self.assertIn("do not change retrieval", plan.lower())


if __name__ == "__main__":
    unittest.main()
