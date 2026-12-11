#!/usr/bin/env python3
"""Smoke: FND-208–211 engineering closeout, artifact paths, and backlog removal."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND208_211_ENGINEERING_CLOSEOUT.md"

ARTIFACTS = (
    ROOT / "docs" / "assessments" / "forty-seven-quality-cap-ledger.v1.json",
    ROOT / "docs" / "assessments" / "scored-ai-substrate-packet.v1.json",
    ROOT / "docs" / "assessments" / "owner-proof-receipt-slots.v1.json",
)


class Fnd208211EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_artifacts_exist(self) -> None:
        for path in ARTIFACTS:
            self.assertTrue(path.is_file(), f"missing {path.relative_to(ROOT)}")

    def test_closeout_and_backlog_removal(self) -> None:
        closeout = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering **closed**", closeout)
        self.assertIn("all-advanced-off", closeout)

        backlog = BACKLOG.read_text(encoding="utf-8")
        lower = backlog.lower()
        self.assertIn("closed fnd-208", lower)
        self.assertIn("fnd208_211_engineering_closeout.md", lower)

        for fnd_id in ("FND-208", "FND-209", "FND-210", "FND-211"):
            row = re.search(rf"\|\s*{re.escape(fnd_id)}\s*\|", backlog, flags=re.IGNORECASE)
            self.assertIsNone(row, f"{fnd_id} Medium row should be removed after closeout")


if __name__ == "__main__":
    unittest.main()