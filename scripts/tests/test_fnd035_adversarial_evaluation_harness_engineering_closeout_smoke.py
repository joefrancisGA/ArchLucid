#!/usr/bin/env python3
"""Smoke: FND-035 adversarial evaluation harness ADR and ACTIVE backlog hygiene."""
from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0140-fnd-035-adversarial-evaluation-harness.md"
SCHEMA = ROOT / "schemas" / "architecture" / "adversarial-evaluation-harness" / "1.0.0.schema.json"
CATALOG = ROOT / "schemas" / "architecture" / "catalog.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND035_ADVERSARIAL_EVALUATION_HARNESS_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd035AdversarialEvaluationHarnessCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_catalog(self) -> None:
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
        kinds = [row["kind"] for row in catalog["records"]]
        self.assertIn("architecture.adversarial-evaluation-harness", kinds)
        self.assertTrue(SCHEMA.is_file())
        self.assertTrue(CLOSEOUT.is_file())

    def test_fnd035_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-035 for delivered", active)
        table_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-035", table_ids)
        self.assertNotIn("FND-060", table_ids)
        self.assertNotIn("FND-057", table_ids)


if __name__ == "__main__":
    unittest.main()