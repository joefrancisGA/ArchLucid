#!/usr/bin/env python3
"""Smoke: High FND-191 (AI-06 agentic pack) engineering closeout and plan cross-links."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND191_ENGINEERING_CLOSEOUT.md"
PLAN = ROOT / "docs" / "architecture" / "SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md"
RULES = ROOT / "docs" / "samples" / "policy-packs" / "agentic-ai-mcp-rules-v1.json"


class Fnd191EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_documents_v15_corpus_and_full_detail(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8")
        lower = text.lower()
        self.assertIn("v1.15", lower)
        self.assertIn("1.1.2", text)
        self.assertIn("agenticlexeme", lower)
        self.assertIn("full", lower)
        self.assertIn("detail", lower)
        self.assertNotIn("five-line", lower)

    def test_plan_links_closeout_and_lists_shipped_seams(self) -> None:
        text = PLAN.read_text(encoding="utf-8")
        self.assertIn("FND191_ENGINEERING_CLOSEOUT.md", text)
        self.assertIn("agentic-ai-mcp", text)
        self.assertIn("secureNowPathEvidence", text)

    def test_curated_rules_version_matches_closeout(self) -> None:
        import json

        pack = json.loads(RULES.read_text(encoding="utf-8"))["pack"]
        self.assertEqual(pack["version"], "1.1.2")
        rule_ids = [r["id"] for r in json.loads(RULES.read_text(encoding="utf-8"))["rules"]]
        self.assertEqual(len(rule_ids), 33)


if __name__ == "__main__":
    unittest.main()