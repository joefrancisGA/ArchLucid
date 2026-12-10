#!/usr/bin/env python3
"""Smoke: FND-195 replaceable-unit registry and ACTIVE backlog hygiene."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REGISTRY = ROOT / "docs" / "architecture" / "data" / "replaceable-unit-registry.v1.json"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND195_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd195EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_registry_schema_and_five_units(self) -> None:
        self.assertTrue(REGISTRY.is_file())
        payload = json.loads(REGISTRY.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        units = payload.get("units") or []
        self.assertEqual(len(units), 5)
        ids = {u["id"] for u in units}
        self.assertEqual(
            ids,
            {
                "chat-completion-provider",
                "secret-provider",
                "object-store",
                "catalog-engine",
                "product-line-host",
            },
        )
        self.assertEqual(payload["registrationDoor"]["invariantId"], "INV-006")
        self.assertTrue(payload.get("explicitlyOutOfScope"))

    def test_closeout_and_active_row_removed(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-195", active)
        self.assertNotIn("FND-195", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()