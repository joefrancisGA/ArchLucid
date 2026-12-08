#!/usr/bin/env python3
"""Smoke: FND-140 partial engineering closeout doc references blocking gates."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs/assurance/FND140_ENGINEERING_CLOSEOUT.md"
RECEIPT_PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"


class Fnd140CloseoutDocSmokeTests(unittest.TestCase):
    def test_closeout_doc_partial_and_blocking_gates_documented(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("partial", lower)
        self.assertIn("backlog row remains open", lower)
        self.assertIn("promotionAuthorized", text)
        self.assertIn("fnd-138", lower)
        self.assertIn("test_fnd140_product_receipt", text)
        self.assertIn("FND140_PREFLIGHT_GATES.md", text)
        self.assertIn("FND140_STAGING_RECEIPT_CHECKLIST.md", text)
        self.assertTrue(RECEIPT_PROJECT.is_file())


if __name__ == "__main__":
    unittest.main()