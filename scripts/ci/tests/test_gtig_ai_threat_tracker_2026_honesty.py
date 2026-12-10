"""Guard GTIG AI Threat Tracker pin and honesty (rank #11 SecureNow slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/gtig-ai-threat-tracker-2026-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/GTIG_AI_THREAT_TRACKER_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/GTIG_AI_THREAT_TRACKER_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_GTIG_GOOGLE_CLAIM_RE = re.compile(
    rf"\b(?:GTIG|Google[\s-]+Threat[\s-]+Intelligence|Mandiant){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed|partner)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "prompt-to-autonomy",
    "cloud-then-agent-chain",
    "credential-harvest-narrative",
    "tool-and-mcp-boundary",
    "distinct-from-owasp-llm-rank-3",
)
SCOPE_NOT_GTIG_CONFORMITY = "not a gtig or google conformity assessment"
PIN_SCOPE_NOT_GTIG_ENDORSEMENT = "not a gtig or google endorsement"


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class GtigAiThreatTracker2026HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_gtig_evolution_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 11)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        self.assertEqual(tuple(item["id"] for item in themes), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_GTIG_ENDORSEMENT, scope.lower())

    def test_docs_exist_without_false_gtig_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = (
            RESPONSE_PLAN.read_text(encoding="utf-8")
            + CROSSWALK.read_text(encoding="utf-8")
            + PIN.read_text(encoding="utf-8")
        )
        self.assertIsNone(FALSE_GTIG_GOOGLE_CLAIM_RE.search(combined))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(SCOPE_NOT_GTIG_CONFORMITY, plan_plain)
        self.assertIn("SECURENOW_HONESTY_COPY.md", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_links_gtig_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("GTIG_AI_THREAT_TRACKER_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("gtig-ai-threat-tracker-2026-theme-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()