#!/usr/bin/env python3
"""Smoke: FND-140 engineering closeout doc references promotion gates and suppression."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs/assurance/FND140_ENGINEERING_CLOSEOUT.md"
RECEIPT_PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"


class Fnd140CloseoutDocSmokeTests(unittest.TestCase):
    def test_closeout_doc_closed_and_gtm_remainders_documented(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed", lower)
        self.assertIn("owner sign-off", lower)
        self.assertIn("disposition suppression", lower)
        self.assertIn("promotionauthorized", lower)
        self.assertIn("g-assurance-46", lower)
        self.assertIn("FND140_PREFLIGHT_GATES.md", text)
        self.assertIn("FND140_STAGING_RECEIPT_CHECKLIST.md", text)
        self.assertTrue(RECEIPT_PROJECT.is_file())


if __name__ == "__main__":
    unittest.main()