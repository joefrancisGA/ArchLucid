#!/usr/bin/env python3
"""Smoke: FND-018 topology reconciliation ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0123-fnd-018-topology-reconciliation.md"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
SCHEMA = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "1.0.0.schema.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND018_TOPOLOGY_RECONCILIATION_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd018TopologyReconciliationCloseoutSmokeTests(unittest.TestCase):
    def test_adr_schema_and_catalog(self) -> None:
        self.assertTrue(ADR.is_file())
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(SCHEMA.is_file())
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        matches = [row for row in catalog["records"] if row["kind"] == "architecture.topology-reconciliation"]
        self.assertEqual(1, len(matches))
        path = ROOT / "schemas" / "architecture" / matches[0]["directory"] / matches[0]["schemaFile"]
        self.assertTrue(path.is_file())

    def test_active_changelog_and_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-018 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-018", table_ids)
        self.assertIn("FND-023", table_ids)


if __name__ == "__main__":
    unittest.main()