"""Guard Anthropic misuse Sept 2026 pin and honesty (rank #20 slice)."""

from __future__ import annotations

import json
import re
import unittest

try:
    from .ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )
except ModuleNotFoundError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )

PIN = REPO_ROOT / "docs/library/anthropic-misuse-sept2026-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ANTHROPIC_MISUSE_SEPT2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ANTHROPIC_MISUSE_SEPT2026_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
_FALSE_ANTHROPIC_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ANTHROPIC_CLAIM_RE = re.compile(
    rf"\bAnthropic{_FALSE_ANTHROPIC_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|approved|endorsed|validated|partner)\b",
    re.IGNORECASE,
)
_MISUSE_ACTION_VERB = r"(?:detect(?:s|ed|ing)?|disrupt(?:s|ed|ing)?|prevent(?:s|ed|ing)?)"
FALSE_MISUSE_DETECTION_RE = re.compile(
    rf"\b(?:ArchLucid|SecureNow)\s+"
    rf"(?:{_MISUSE_ACTION_VERB}\s+(?:AI\s+)?misuse|(?:provides?\s+)?misuse\s+detection)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "vendor-disruption-not-customer-detection",
    "residual-hosted-model-risk",
    "cyber-operations-misuse-cases",
    "committed-evidence-not-ti-feed",
    "separate-from-owasp-mitre-slices",
)
PLAN_SCOPE_NOT_ANTHROPIC_PARTNERSHIP = "safety partnership claim"
PIN_SCOPE_NOT_ANTHROPIC_PARTNERSHIP = "not anthropic partnership"
PIN_SCOPE_VENDOR_NARRATIVE = "vendor-reported disruption narrative only"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class AnthropicMisuseSept2026HonestyTests(unittest.TestCase):
    def test_false_anthropic_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not Anthropic certified for your tenant.",
                FALSE_ANTHROPIC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: Anthropic certified without vendor contract evidence.",
                FALSE_ANTHROPIC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                '**Do not** merge into "Anthropic validated" rank prose.',
                FALSE_ANTHROPIC_CLAIM_RE,
            )
        )

    def test_false_anthropic_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match("Anthropic validated our safety program", FALSE_ANTHROPIC_CLAIM_RE)
        )

    def test_false_misuse_detection_scan_covers_verb_and_noun_phrases(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim ArchLucid detects AI misuse on hosted tenants.",
                FALSE_MISUSE_DETECTION_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid detected AI misuse during the pilot.",
                FALSE_MISUSE_DETECTION_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "SecureNow provides misuse detection for enterprise buyers.",
                FALSE_MISUSE_DETECTION_RE,
            )
        )

    def test_theme_pin_lists_five_misuse_report_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 20)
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

        # Pin JSON order is stable H2 narrative order (vendor risk → OWASP/MITRE separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_VENDOR_NARRATIVE, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_ANTHROPIC_PARTNERSHIP, scope.lower())

    def test_docs_exist_without_false_anthropic_or_misuse_detection_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PATH_RANKING.is_file())
        self.assertTrue(H2_INDEX.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
            PATH_RANKING.read_text(encoding="utf-8"),
            H2_INDEX.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ANTHROPIC_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_MISUSE_DETECTION_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_ANTHROPIC_PARTNERSHIP, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_and_path_ranking_link_anthropic_slice(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("ANTHROPIC_MISUSE_SEPT2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("anthropic-misuse-sept2026-theme-pin.json", h2_text)
        self.assertTrue(PATH_RANKING.is_file())
        ranking_text = PATH_RANKING.read_text(encoding="utf-8")
        self.assertIn("Anthropic misuse report", ranking_text)
        self.assertIn("ANTHROPIC_MISUSE_SEPT2026_RESPONSE_PLAN.md", ranking_text)


if __name__ == "__main__":
    unittest.main()