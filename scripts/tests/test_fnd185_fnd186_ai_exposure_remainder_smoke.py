#!/usr/bin/env python3
"""Smoke: FND-185/186 remainder doc and plan status after UI + hub exposure slice."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REMAINDER = ROOT / "docs" / "assurance" / "FND185_FND186_AI_EXPOSURE_REMAINDER.md"
PLAN = ROOT / "docs" / "architecture" / "SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md"
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd185Fnd186AiExposureRemainderSmokeTests(unittest.TestCase):
    def test_remainder_doc_and_plan_reference_hub_exposure(self) -> None:
        remainder = REMAINDER.read_text(encoding="utf-8").lower()
        self.assertIn("aiworkloadexposure", remainder.replace(" ", ""))
        self.assertIn("ai-workload-identity-bindings", remainder)
        plan = PLAN.read_text(encoding="utf-8").lower()
        self.assertIn("hubexposure", plan.replace(" ", ""))
        self.assertIn("bindings list api", plan)

    def test_backlog_ai_exposure_section_has_no_active_high_rows(self) -> None:
        text = BACKLOG.read_text(encoding="utf-8")
        start = text.find("#### 2.0 foundations — SecureNow AI agent exposure")
        self.assertGreater(start, 0)
        end = text.find("### Medium", start)
        self.assertGreater(end, start)
        section = text[start:end]
        self.assertIn("(0 active rows)", section)
        self.assertNotIn("| ID | Technical item |", section)


if __name__ == "__main__":
    unittest.main()