#!/usr/bin/env python3
"""Smoke: FND-240 AI account list-keys control-to-data closeout and backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND236_FND240_ENGINEERING_CLOSEOUT.md"
PLAN = ROOT / "docs" / "architecture" / "AI_SECURITY_MARKET_RESPONSE_FND_PLAN.md"
CI_WORKFLOW = ROOT / ".github" / "workflows" / "ci.yml"
PATH_LANES = ROOT / "scripts" / "ci" / "detect_ci_path_lanes.py"
RESOLVER = ROOT / "ArchLucid.Core" / "InfraEvidence" / "AzureInventoryControlToDataConversionResolver.cs"
RESULT_TYPE = ROOT / "ArchLucid.Core" / "InfraEvidence" / "AzureInventoryControlToDataConversionResult.cs"

_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd240AiAccountKeyConversionSmokeTests(unittest.TestCase):
    def test_closeout_and_plan_anchor_present(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("FND-240", text)
        self.assertIn("list-keys control-to-data", text)
        plan = PLAN.read_text(encoding="utf-8")
        self.assertIn("## FND-240 — AI account list-keys control-to-data paths", plan)

    def test_resolver_handles_cognitive_and_search(self) -> None:
        resolver = RESOLVER.read_text(encoding="utf-8")
        self.assertIn("Microsoft.CognitiveServices/accounts", resolver)
        self.assertIn("Microsoft.Search/searchServices", resolver)

    def test_active_backlog_no_open_fnd236_237_239_240_table_rows(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        section = re.search(
            r"#### Release readiness \(\d+\).*?(?=\n#### )",
            backlog,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(section, "Release readiness section missing")
        table = section.group(0)
        for fnd_id in ("FND-236", "FND-237", "FND-239", "FND-240"):
            self.assertNotIn(f"| {fnd_id} |", table)
        self.assertIn("FND236_FND240_ENGINEERING_CLOSEOUT.md", backlog)

    def test_ci_path_lane_wiring(self) -> None:
        closeout = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("fnd240-platform-ai-hardening", closeout)
        ci = CI_WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("fnd240-platform-ai-hardening:", ci)
        self.assertIn("run_fnd240_platform_ai_hardening", ci)
        lanes = PATH_LANES.read_text(encoding="utf-8")
        self.assertIn("run_fnd240_platform_ai_hardening", lanes)
        self.assertIn("path_matches_fnd240_platform_ai_hardening", lanes)

    def test_conversion_result_is_single_class_file(self) -> None:
        self.assertTrue(RESULT_TYPE.is_file())
        resolver = RESOLVER.read_text(encoding="utf-8")
        self.assertNotIn("struct AzureInventoryControlToDataConversionResult", resolver)


if __name__ == "__main__":
    unittest.main()