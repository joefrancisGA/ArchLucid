"""Guard ENISA frontier AI 2026 pin and honesty (rank #10 slice)."""

from __future__ import annotations

import json
import re
import unittest

try:
    from .ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
    )
except ModuleNotFoundError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
    )
PIN = REPO_ROOT / "docs/library/enisa-frontier-ai-2026-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_FRONTIER_AI_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_FRONTIER_AI_2026_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
_FALSE_ENISA_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA{_FALSE_ENISA_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certification|certified|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "risk-based-triage",
    "security-architecture-not-scanner-only",
    "machine-speed-defender-workflow",
    "european-buyer-framing",
    "separate-from-rank-6-agentic-soc",
)
SCOPE_NOT_ENISA_CONFORMITY = "not an enisa conformity assessment"
PIN_SCOPE_NOT_ENISA_ENDORSEMENT = "not enisa endorsement"


def _markdown_plain(text: str) -> str:
    """Lowercase scope text with markdown decoration removed (not negation-prefix normalization)."""
    plain = text.replace("\n", " ")
    plain = plain.replace("*", "").replace("_", "").replace("`", "")
    plain = plain.replace(">", " ")

    return re.sub(r"\s+", " ", plain).lower()


class EnisaFrontierAi2026HonestyTests(unittest.TestCase):
    def test_false_enisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "This is not ENISA certified for your tenant.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim **ENISA alignment** in procurement copy.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: ENISA compliant without assessor evidence.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ENISA compliant without assessor evidence.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

    def test_false_enisa_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA certified frontier program", FALSE_ENISA_CLAIM_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA alignment with national SOC guidance", FALSE_ENISA_CLAIM_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA: compliant with buyer questionnaire", FALSE_ENISA_CLAIM_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA / certified for national SOC buyers", FALSE_ENISA_CLAIM_RE)
        )

    def test_theme_pin_lists_five_frontier_ai_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 10)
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

        # Pin JSON order matches H2 narrative (risk triage → rank #6 agentic SOC separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_ENISA_ENDORSEMENT, scope.lower())
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, scope.lower())

    def test_docs_exist_without_false_enisa_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ENISA_CLAIM_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_false_enisa_claim_regex_matches_typographic_apostrophe(self) -> None:
        # Direct regex hit (not negation scan): typographic apostrophe must match like ASCII ENISA's.
        self.assertIsNotNone(FALSE_ENISA_CLAIM_RE.search("ENISA\u2019s certified posture"))

    def test_h2_index_links_enisa_frontier_ai_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("ENISA_FRONTIER_AI_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("enisa-frontier-ai-2026-theme-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()