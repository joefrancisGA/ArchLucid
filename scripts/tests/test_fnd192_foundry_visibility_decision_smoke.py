#!/usr/bin/env python3
"""Smoke: FND-192 Foundry agent/MCP visibility decision doc and plan links."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DECISION = ROOT / "docs" / "architecture" / "FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md"
PLAN = ROOT / "docs" / "architecture" / "SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md"
RUNBOOK = ROOT / "docs" / "assurance" / "FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md"


class Fnd192FoundryVisibilityDecisionSmokeTests(unittest.TestCase):
    def test_decision_closed_not_visible(self) -> None:
        text = DECISION.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("**decision**", lower)
        self.assertIn("**not visible**", lower)
        self.assertIn("microsoft.cognitiveservices/accounts/projects", lower)
        self.assertIn("azureaiworkloadclassifier", lower)
        # Code-review anchor (Resource Graph helper script)
        self.assertIn("archlucid.resourcegraph.helpers.ps1", lower)

    def test_plan_links_decision_and_status(self) -> None:
        text = PLAN.read_text(encoding="utf-8")
        self.assertIn("FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md", text)
        self.assertIn("FND-192", text)
        self.assertIn("not visible", text.lower())

    def test_lab_runbook_exists_and_points_to_decision(self) -> None:
        self.assertTrue(RUNBOOK.is_file())
        runbook = RUNBOOK.read_text(encoding="utf-8").lower()
        self.assertIn("fnd-192", runbook)
        self.assertIn("not visible", runbook)
        self.assertIn("analyze_fnd192_foundry_lab_package.py", runbook)
        self.assertIn("fnd-194", runbook)


if __name__ == "__main__":
    unittest.main()