#!/usr/bin/env python3
"""Smoke: FND-140 promotion preflight doc lists required gates."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PREFLIGHT = ROOT / "docs/assurance/FND140_PREFLIGHT_GATES.md"
STAGING_CHECKLIST = ROOT / "docs/assurance/FND140_STAGING_RECEIPT_CHECKLIST.md"
REGRESSION = ROOT / "scripts/assurance/fnd140_regression.sh"


class Fnd140PreflightGatesSmokeTests(unittest.TestCase):
    def test_preflight_doc_lists_regression_and_workflows(self) -> None:
        text = PREFLIGHT.read_text(encoding="utf-8")
        self.assertIn("fnd140_regression.sh", text)
        self.assertIn("fnd140-conditional-risk-acceptance.yml", text)
        self.assertIn("fnd140-sql-pipeline.yml", text)
        self.assertIn("LATEST", text)
        self.assertIn("promotionAuthorized", text)
        self.assertTrue(REGRESSION.is_file())
        self.assertTrue(STAGING_CHECKLIST.is_file())
        checklist = STAGING_CHECKLIST.read_text(encoding="utf-8")
        self.assertIn("promotionAuthorized", checklist)


if __name__ == "__main__":
    unittest.main()