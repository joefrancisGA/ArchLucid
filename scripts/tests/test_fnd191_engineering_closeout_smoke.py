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

        # Parse once and reuse to avoid repetition and make extending assertions easier.
        rules_doc = json.loads(RULES.read_text(encoding="utf-8"))
        pack = rules_doc["pack"]
        self.assertEqual(pack["version"], "1.1.2")

        rule_ids = [r["id"] for r in rules_doc["rules"]]
        self.assertEqual(len(rule_ids), 33)

        # Drift guard: policy-pack JSONs embed pack.curatedRules.v1 as a JSON string.
        # Parse those embedded blobs (when present) and ensure they match canonical (version + IDs).
        canonical_signature = (pack["version"], sorted(rule_ids))
        samples_dir = RULES.parent

        for candidate in sorted(samples_dir.glob("*.json")):
            if candidate.resolve() == RULES.resolve():
                continue

            candidate_doc = json.loads(candidate.read_text(encoding="utf-8"))
            candidate_pack = candidate_doc.get("pack") or {}
            curated_blob = candidate_pack.get("curatedRules") or {}
            curated_v1 = curated_blob.get("v1")

            # Only assert when the artifact actually contains the embedded blob.
            if not isinstance(curated_v1, str):
                continue

            embedded_rules_doc = json.loads(curated_v1)
            embedded_pack = embedded_rules_doc["pack"]
            embedded_rule_ids = [r["id"] for r in embedded_rules_doc["rules"]]
            embedded_signature = (embedded_pack["version"], sorted(embedded_rule_ids))

            self.assertEqual(
                embedded_signature,
                canonical_signature,
                msg=f"Embedded pack.curatedRules.v1 drift detected in {candidate}",
            )


if __name__ == "__main__":
    unittest.main()