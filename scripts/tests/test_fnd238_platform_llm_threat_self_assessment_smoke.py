#!/usr/bin/env python3
"""Smoke: FND-238 platform LLM threat self-assessment and backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND238_ENGINEERING_CLOSEOUT.md"
ASSESSMENT = ROOT / "docs" / "security" / "PLATFORM_LLM_THREAT_SELF_ASSESSMENT.md"
PLAN = ROOT / "docs" / "architecture" / "AI_SECURITY_MARKET_RESPONSE_FND_PLAN.md"


class Fnd238PlatformLlmThreatSelfAssessmentSmokeTests(unittest.TestCase):
    def test_assessment_and_closeout_present(self) -> None:
        self.assertTrue(ASSESSMENT.is_file())
        text = ASSESSMENT.read_text(encoding="utf-8")
        self.assertTrue(text.startswith("> **Scope:**"))
        self.assertIn("no executable evidence", text.lower())
        self.assertIn("PromptInjectionExecutableRegressionTests", text)
        self.assertIn("separate identities for platform agents", text.lower())
        self.assertTrue(CLOSEOUT.is_file())
        self.assertIn("PLATFORM_LLM_THREAT_SELF_ASSESSMENT.md", CLOSEOUT.read_text(encoding="utf-8"))

    def test_plan_anchor_exists(self) -> None:
        plan = PLAN.read_text(encoding="utf-8")
        self.assertIn("## FND-238 — Threat self-assessment of the platform's own LLM use", plan)

    def test_active_backlog_records_closure(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        section = re.search(
            r"#### Release readiness \(\d+\).*?(?=\n#### )",
            backlog,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(section, "Release readiness section missing")
        table = section.group(0)
        self.assertNotIn("| FND-238 |", table)
        self.assertIn("FND238_ENGINEERING_CLOSEOUT.md", backlog)
        self.assertIn("Closed FND-238", backlog)


if __name__ == "__main__":
    unittest.main()