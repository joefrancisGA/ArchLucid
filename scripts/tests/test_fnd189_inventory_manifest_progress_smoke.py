#!/usr/bin/env python3
"""Smoke: inventory FND-189 manifest engineering progress doc exists."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PROGRESS = ROOT / "docs" / "assurance" / "FND189_INVENTORY_MANIFEST_ENGINEERING_PROGRESS.md"


class Fnd189InventoryManifestProgressSmokeTests(unittest.TestCase):
    def test_progress_doc_exists_and_distinguishes_ai_exposure(self) -> None:
        self.assertTrue(PROGRESS.is_file())
        text = PROGRESS.read_text(encoding="utf-8")
        self.assertIn("Engine read guards", text)
        self.assertIn("FND189_ENGINEERING_CLOSEOUT.md", text)


if __name__ == "__main__":
    unittest.main()