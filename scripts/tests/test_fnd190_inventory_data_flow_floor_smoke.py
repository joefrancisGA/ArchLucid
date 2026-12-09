#!/usr/bin/env python3
"""Smoke: inventory FND-190 data-flow floor oracle assurance cases."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FLOOR_DIR = ROOT / "tests" / "assurance" / "inventory-floor"
ALLOWED_GAP_KINDS = {"SourceCard", "MovementEdge", "StoreReachHop"}


class Fnd190InventoryDataFlowFloorSmokeTests(unittest.TestCase):
    def test_all_oracle_cases_are_well_formed(self) -> None:
        cases = sorted(FLOOR_DIR.glob("fnd190-data-flow-floor-oracle-*-case.json"))
        self.assertGreaterEqual(len(cases), 6)
        case_ids = {json.loads(p.read_text(encoding="utf-8")).get("caseId") for p in cases}
        self.assertIn("logic-app-movement-gap", case_ids)

        seen_kinds: set[str] = set()

        for case_path in cases:
            case = json.loads(case_path.read_text(encoding="utf-8"))
            self.assertEqual(case.get("schemaVersion"), 1)
            self.assertTrue(case.get("caseId"))
            self.assertIn("resources", case)
            self.assertIn("relationships", case)
            self.assertIn("expectedGapCount", case)
            self.assertIn("expectedGapKinds", case)

            kinds = case["expectedGapKinds"]
            self.assertIsInstance(kinds, list)
            for kind in kinds:
                self.assertIn(kind, ALLOWED_GAP_KINDS)
                seen_kinds.add(kind)

            self.assertEqual(case["expectedGapCount"], len(kinds))

        self.assertEqual(seen_kinds, ALLOWED_GAP_KINDS)

    def test_package_slice_expected_json_is_present(self) -> None:
        path = FLOOR_DIR / "fnd190-package-slice-expected.json"
        self.assertTrue(path.is_file(), "package-slice assurance stub must exist for FND-190 integration row")
        payload = json.loads(path.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        self.assertIn("expectDataFlowCaptionPrefix", payload)
        companions = payload.get("packageCompanions")
        self.assertIsInstance(companions, list)
        self.assertIn("adf-linked-services.json", companions)
        self.assertIn("adf-pipeline-flows.json", companions)

    def test_hosted_golden_zip_expected_json_is_present(self) -> None:
        path = FLOOR_DIR / "fnd190-hosted-golden-zip-expected.json"
        self.assertTrue(path.is_file())
        payload = json.loads(path.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        self.assertEqual(payload.get("zipBuilder"), "HostedAzureExtractorZipBuilder")
        entries = payload.get("expectZipEntries")
        self.assertIsInstance(entries, list, "expectZipEntries must be a list of expected zip entry names")
        self.assertIn("manifest.json", entries)
        self.assertIn("adf-linked-services.json", entries)

    def test_pe_storage_hosted_golden_zip_expected_json_is_present(self) -> None:
        path = FLOOR_DIR / "fnd190-hosted-golden-zip-pe-storage-expected.json"
        self.assertTrue(path.is_file())
        payload = json.loads(path.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        self.assertIn("network-associations.json", payload.get("expectZipEntries", []))
        self.assertTrue(payload.get("expectPrivateEndpointTargetEdge"))


if __name__ == "__main__":
    unittest.main()