#!/usr/bin/env python3
"""Smoke: FND-004 experimental gate ADR and ACTIVE backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0110-fnd-004-experimental-capability-isolation.md"
GATE = ROOT / "ArchLucid.Core" / "Configuration" / "ExperimentalCapabilityGate.cs"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND004_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)


class Fnd004EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_adr_and_gate_source(self) -> None:
        self.assertTrue(ADR.is_file())
        self.assertIn("**Status:** Accepted", ADR.read_text(encoding="utf-8"))
        self.assertTrue(CLOSEOUT.is_file())
        gate = GATE.read_text(encoding="utf-8")
        self.assertIn("ExperimentalCapabilityGate", gate)
        self.assertIn("ExtensionDiscoveryV2", gate)

    def test_active_changelog_and_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-004", active)
        self.assertNotIn("FND-004", set(_ROW.findall(active)))


if __name__ == "__main__":
    unittest.main()