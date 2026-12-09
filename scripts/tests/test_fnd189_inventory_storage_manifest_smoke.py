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
        self.assertGreaterEqual(len(registry.get("reads", [])), 16)

        index_path = FAMILY_DIR / "fnd189-promised-key-index.json"
        self.assertTrue(index_path.is_file())
        promised_index = json.loads(index_path.read_text(encoding="utf-8"))
        self.assertEqual(promised_index.get("schemaVersion"), 1)
        index_by_type = promised_index.get("index", {})
        self.assertGreaterEqual(len(index_by_type), 12)

        core_index_path = (
            ROOT
            / "ArchLucid.Core"
            / "AzureExtractor"
            / "InventoryFloor"
            / "fnd189-promised-key-index.json"
        )
        self.assertTrue(core_index_path.is_file())
        self.assertEqual(
            json.loads(core_index_path.read_text(encoding="utf-8")),
            promised_index,
        )

        built_index: dict[str, list[str]] = {}
        for manifest_path in manifests:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
            for entry in manifest.get("entries", []):
                resource_type = entry.get("resourceType")
                keys = entry.get("promisedKeys", [])
                if resource_type:
                    built_index[resource_type] = sorted(set(keys))

        self.assertEqual(
            {resource_type: sorted(keys) for resource_type, keys in index_by_type.items()},
            built_index,
        )

        oracle_path = FAMILY_DIR / "fnd189-engine-read-guard-oracle.json"
        self.assertTrue(oracle_path.is_file())
        oracle = json.loads(oracle_path.read_text(encoding="utf-8"))
        self.assertEqual(oracle.get("schemaVersion"), 1)
        consumers = oracle.get("consumers", {})
        self.assertGreaterEqual(len(consumers), 5)
        for consumer_name, entry in consumers.items():
            self.assertIsInstance(consumer_name, str)
            self.assertIsInstance(entry, dict)
            paths = entry.get("sourceRelativePaths", [])
            self.assertGreaterEqual(len(paths), 1)
            for relative_path in paths:
                full_path = ROOT / relative_path
                self.assertTrue(
                    full_path.is_file(),
                    f"missing engine source for {consumer_name}: {relative_path}",
                )


if __name__ == "__main__":
    unittest.main()