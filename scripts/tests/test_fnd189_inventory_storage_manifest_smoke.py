#!/usr/bin/env python3
"""Smoke: inventory FND-189 storage-family manifest + fixture paths."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FAMILY_DIR = ROOT / "tests" / "assurance" / "inventory-floor"


class Fnd189InventoryStorageManifestSmokeTests(unittest.TestCase):
    def test_manifest_fixture_pairs_and_registry_exist(self) -> None:
        manifests = sorted(FAMILY_DIR.glob("fnd189-*-flattened-key-manifest.json"))
        self.assertGreaterEqual(len(manifests), 2)

        families = set()
        for manifest_path in manifests:
            prefix = manifest_path.name.replace("-flattened-key-manifest.json", "")
            fixture_path = FAMILY_DIR / f"{prefix}-fixture-arm-resource.json"
            self.assertTrue(fixture_path.is_file(), f"missing fixture for {manifest_path.name}")

            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
            families.add(manifest.get("family"))
            self.assertEqual(manifest.get("schemaVersion"), 1)
            self.assertGreaterEqual(len(manifest.get("entries", [])), 1)

            fixture = json.loads(fixture_path.read_text(encoding="utf-8"))
            self.assertIn("properties", fixture)

        self.assertIn("storage", families)
        self.assertIn("privateEndpoints", families)
        self.assertIn("sqlCosmos", families)
        self.assertIn("networkControl", families)
        self.assertIn("messaging", families)
        self.assertIn("aks", families)
        self.assertIn("subnetPlacement", families)
        self.assertIn("firewallFloor", families)
        self.assertGreaterEqual(len(manifests), 11)

        registry_path = FAMILY_DIR / "fnd189-registered-property-reads.json"
        self.assertTrue(registry_path.is_file())
        registry = json.loads(registry_path.read_text(encoding="utf-8"))
        self.assertGreaterEqual(len(registry.get("reads", [])), 10)


if __name__ == "__main__":
    unittest.main()