#!/usr/bin/env python3
"""Smoke: FND-138/139 engineering closeout docs reference slice doc and GTM remainders."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FND138 = ROOT / "docs/assurance/FND138_ENGINEERING_CLOSEOUT.md"
FND139 = ROOT / "docs/assurance/FND139_ENGINEERING_CLOSEOUT.md"
SLICE = ROOT / "docs/assurance/FND138_139_ENGINEERING_SLICE.md"
PANEL = ROOT / "archlucid-ui/src/components/governance/ConditionalRiskAcceptanceLifecyclePanel.tsx"


class Fnd138139CloseoutDocSmokeTests(unittest.TestCase):
    def test_closeout_docs_reference_slice_and_gtm_rows(self) -> None:
        self.assertTrue(SLICE.is_file())
        self.assertTrue(PANEL.is_file())

        text138 = FND138.read_text(encoding="utf-8")
        text139 = FND139.read_text(encoding="utf-8")

        for text in (text138, text139):
            lower = text.lower()
            self.assertIn("fnd138_139_engineering_slice.md", lower)
            self.assertIn("g-assurance-46", lower)
            self.assertIn("owner sign-off", lower)
            self.assertIn("disposition suppression", lower)

        self.assertIn("G-ASSURANCE-46", text138)
        self.assertIn("458", text138)
        self.assertIn("G-ASSURANCE-31", text139)
        self.assertIn("ConditionalRiskAcceptanceLifecyclePanel", text139)


if __name__ == "__main__":
    unittest.main()