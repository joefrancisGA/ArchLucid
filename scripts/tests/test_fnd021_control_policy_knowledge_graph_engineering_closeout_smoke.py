#!/usr/bin/env python3
"""Smoke: FND-021 control policy knowledge graph ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0126-fnd-021-control-policy-knowledge-graph.md"
SCHEMA = ROOT / "schemas" / "architecture" / "control-policy-knowledge-graph" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND021_CONTROL_POLICY_KNOWLEDGE_GRAPH_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd021ControlPolicyKnowledgeGraphCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.control-policy-knowledge-graph", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd021_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-021 for delivered", active)
        self.assertNotIn("FND-021", set(_ROW.findall(active)))
        self.assertIn("FND-022", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()