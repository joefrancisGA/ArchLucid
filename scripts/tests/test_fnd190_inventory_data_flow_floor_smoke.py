#!/usr/bin/env python3
"""Smoke: inventory FND-190 data-flow floor oracle mini case exists."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CASE_PATH = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd190-data-flow-floor-oracle-mini-case.json"


class Fnd190InventoryDataFlowFloorSmokeTests(unittest.TestCase):
    def test_mini_oracle_case_is_well_formed(self) -> None:
        self.assertTrue(CASE_PATH.is_file())
        case = json.loads(CASE_PATH.read_text(encoding="utf-8"))
        self.assertEqual(case.get("schemaVersion"), 1)
        self.assertGreaterEqual(len(case.get("resources", [])), 1)
        self.assertGreaterEqual(len(case.get("relationships", [])), 1)


if __name__ == "__main__":
    unittest.main()