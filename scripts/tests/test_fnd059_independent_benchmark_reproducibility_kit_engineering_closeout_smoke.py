#!/usr/bin/env python3
"""Smoke: FND-059 benchmark kit ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = (
    ROOT
    / "docs"
    / "architecture"
    / "adrs"
    / "0164-fnd-059-independent-benchmark-reproducibility-kit.md"
)
SCHEMA = (
    ROOT / "schemas" / "architecture" / "independent-benchmark-reproducibility-kit" / "1.0.0.schema.json"
)
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = (
    ROOT / "docs" / "assurance" / "FND059_INDEPENDENT_BENCHMARK_REPRODUCIBILITY_KIT_ENGINEERING_CLOSEOUT.md"
)
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd059BenchmarkKitCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.independent-benchmark-reproducibility-kit", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd059_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-059 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-059", table_ids)
        self.assertNotIn("FND-060", table_ids)
        self.assertNotIn("FND-057", table_ids)


if __name__ == "__main__":
    unittest.main()