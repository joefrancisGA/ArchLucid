#!/usr/bin/env python3
"""Smoke: FND-137 partial engineering closeout doc references blocking gates."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND137_ENGINEERING_CLOSEOUT.md"
PUBLISHER = (
    ROOT
    / "ArchLucid.Application"
    / "Governance"
    / "RiskExceptions"
    / "RiskExceptionConditionalApprovalRecordedPublisher.cs"
)
MIGRATION = ROOT / "ArchLucid.Persistence" / "Migrations" / "456_RiskExceptionConditionalRevalidationIndex.sql"


class Fnd137CloseoutDocSmokeTests(unittest.TestCase):
    def test_closeout_doc_partial_and_blocking_gates_documented(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("partial", lower)
        self.assertTrue("backlog row remains open" in lower or "backlog row" in lower)
        self.assertIn("fnd-136", lower)
        self.assertIn("fnd-140", lower)
        self.assertIn("FND140_STAGING_RECEIPT_CHECKLIST.md", text)
        self.assertIn("RiskExceptionConditionalApprovalRecordedPublisher", text)
        self.assertTrue(PUBLISHER.is_file())
        self.assertTrue(MIGRATION.is_file())


if __name__ == "__main__":
    unittest.main()