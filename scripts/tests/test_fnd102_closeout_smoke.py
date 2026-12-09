#!/usr/bin/env python3
"""Smoke: FND-102 engineering closeout docs and active backlog removal."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND102_ENGINEERING_CLOSEOUT.md"
RECON = ROOT / "docs" / "assurance" / "FND102_INVENTORY_RECONCILIATION.md"
CAPABILITY = ROOT / "ArchLucid.Application" / "Findings" / "AzureInventoryBaselineAnalyticalCapability.cs"


class Fnd102CloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_reconciliation_present(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering tracking **closed**", text)
        self.assertIn("fnd102_inventory_reconciliation.md", text)

        recon = RECON.read_text(encoding="utf-8")
        self.assertIn("Microsoft.MachineLearningServices/workspaces", recon)
        self.assertIn("outbound rule", recon.lower())

    def test_active_backlog_closed_bullet_and_no_medium_row(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("closed fnd-102", lower)
        self.assertIn("fnd102_engineering_closeout.md", lower)
        row = re.search(r"\|\s*fnd-102\s*\|", lower)
        self.assertIsNone(row, "FND-102 Medium row should be removed after engineering closeout")

    def test_capability_declares_ml_workspace_network_isolation(self) -> None:
        source = CAPABILITY.read_text(encoding="utf-8")
        self.assertIn("Microsoft.MachineLearningServices/workspaces", source)
        self.assertIn("machine-learning-workspace-network-isolation-observed", source)


if __name__ == "__main__":
    unittest.main()