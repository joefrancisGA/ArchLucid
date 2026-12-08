#!/usr/bin/env python3
"""Smoke: inventory FND-189 storage-family manifest + fixture paths."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FAMILY_DIR = ROOT / "tests" / "assurance" / "inventory-floor"


class Fnd189InventoryStorageManifestSmokeTests(unittest.TestCase):
    def test_storage_manifest_and_fixture_exist(self) -> None:
        manifest_path = FAMILY_DIR / "fnd189-storage-flattened-key-manifest.json"
        fixture_path = FAMILY_DIR / "fnd189-storage-fixture-arm-resource.json"
        self.assertTrue(manifest_path.is_file())
        self.assertTrue(fixture_path.is_file())

        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        self.assertEqual(manifest.get("family"), "storage")
        self.assertGreaterEqual(len(manifest.get("entries", [])), 1)

        fixture = json.loads(fixture_path.read_text(encoding="utf-8"))
        self.assertIn("properties", fixture)


if __name__ == "__main__":
    unittest.main()