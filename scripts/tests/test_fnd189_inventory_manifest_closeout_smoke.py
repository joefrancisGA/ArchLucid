#!/usr/bin/env python3
"""Smoke: inventory FND-189 strict manifest engineering closeout (not AI FND-189)."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND189_INVENTORY_MANIFEST_ENGINEERING_CLOSEOUT.md"
PROGRESS = ROOT / "docs" / "assurance" / "FND189_INVENTORY_MANIFEST_ENGINEERING_PROGRESS.md"
INDEX = ROOT / "ArchLucid.Core" / "AzureExtractor" / "InventoryFloor" / "fnd189-promised-key-index.json"
CHOKE = ROOT / "ArchLucid.Core" / "AzureExtractor" / "AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex.cs"


class Fnd189InventoryManifestCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_declares_engineering_closed_and_runtime_choke(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering **closed**", text)
        self.assertIn("promised-key-index", text)
        self.assertIn("ai egress fnd-189", text)

        self.assertTrue(INDEX.is_file())
        self.assertTrue(CHOKE.is_file())

    def test_progress_doc_still_links_closeout_anchor(self) -> None:
        self.assertTrue(PROGRESS.is_file())
        progress = PROGRESS.read_text(encoding="utf-8")
        self.assertIn("Runtime choke-point", progress)

    def test_active_backlog_lists_closed_inventory_bullet(self) -> None:
        lower = BACKLOG.read_text(encoding="utf-8").lower()
        self.assertIn("closed inventory fnd-189", lower)
        self.assertIn("fnd189_inventory_manifest_engineering_closeout.md", lower)


if __name__ == "__main__":
    unittest.main()