"""Guard Mandiant AI risk resilience 2026 pin and honesty (rank #14 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

try:
    from .ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus
except ImportError:
    from ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/mandiant-ai-risk-resilience-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/MANDIANT_AI_RISK_RESILIENCE_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/MANDIANT_AI_RISK_RESILIENCE_2026_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
_FALSE_PUBLISHER_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_MANDIANT_GOOGLE_CLAIM_RE = re.compile(
    rf"\b(?:Mandiant|Google[\s-]+Cloud){_FALSE_PUBLISHER_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed|partner)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "indirect-prompt-injection",
    "architecture-intake-attack-surface",
    "resilience-through-evidence",
    "separate-from-owasp-llm-rank-3",
    "no-mandiant-feed-ingest",
)
SCOPE_NOT_MANDIANT_CONFORMITY = "not a mandiant or google cloud conformity assessment"
PIN_SCOPE_NOT_MANDIANT_ENDORSEMENT = "not mandiant endorsement"
EXPECTED_SOURCE_URL = "https://cloud.google.com/security/resources/ai-risk-and-resilience-2026"


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class MandiantAiRiskResilience2026HonestyTests(unittest.TestCase):
    def test_false_mandiant_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "This is not a Mandiant or Google Cloud conformity assessment.",
                FALSE_MANDIANT_GOOGLE_CLAIM_RE,
            )
        )

    def test_theme_pin_lists_five_mandiant_resilience_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 14)
        self.assertEqual(document.get("sourceLandingPage"), EXPECTED_SOURCE_URL)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids: list[str] = []
        for index, item in enumerate(themes):
            self.assertIsInstance(item, dict, f"themes[{index}] must be an object")
            theme_id = item.get("id")
            self.assertIsInstance(theme_id, str, f"themes[{index}] must include id string")
            self.assertTrue(theme_id, f"themes[{index}].id must be non-empty")
            theme_ids.append(theme_id)

        # Order of themes in the JSON is not semantically meaningful; assert membership instead of ordering.
        self.assertCountEqual(theme_ids, EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_MANDIANT_ENDORSEMENT, scope.lower())
        self.assertIn(SCOPE_NOT_MANDIANT_CONFORMITY, scope.lower())

    def test_docs_exist_without_false_mandiant_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PIN.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_MANDIANT_GOOGLE_CLAIM_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_MANDIANT_CONFORMITY, plan_plain)
        self.assertIn("PUBLIC_CLAIM_BOUNDARY_GUIDE.md", response_text)
        self.assertIn("OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md", crosswalk_text)

    def test_h2_index_links_mandiant_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("MANDIANT_AI_RISK_RESILIENCE_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("mandiant-ai-risk-resilience-2026-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()