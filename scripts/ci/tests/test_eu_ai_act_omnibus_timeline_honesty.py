"""Guard EU AI Act Omnibus timeline pin and honesty (rank #28 slice)."""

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
except ImportError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )

PIN = REPO_ROOT / "docs/library/eu-ai-act-omnibus-timeline-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EU_AI_ACT_OMNIBUS_TIMELINE_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EU_AI_ACT_OMNIBUS_TIMELINE_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
ARTICLE_50_PLAN = REPO_ROOT / "docs/library/EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\-]+"
FALSE_EU_AI_ACT_CLAIM_RE = re.compile(
    rf"\bEU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_HIGH_RISK_CLASSIFICATION_RE = re.compile(
    r"\bArchLucid\s+(?:classifies|determines|certifies)\s+"
    r"(?:your\s+)?(?:system|solution|product)\s+as\s+high[\s-]risk\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "annex-iii-high-risk-2027-12-02",
    "product-embedded-high-risk-2028-08-02",
    "article-50-already-effective",
    "buyer-urgency-not-legal-engine",
    "separate-from-transparency-conformity",
)
PLAN_SCOPE_NOT_EU_CONFORMITY = "not an eu ai act conformity assessment"
PIN_SCOPE_NOT_LEGAL_CLASSIFICATION = "not legal high risk classification"
ANNEX_III_DATE_SNIPPET = "2 december 2027"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EuAiActOmnibusTimelineHonestyTests(unittest.TestCase):
    def test_false_eu_ai_act_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim EU AI Act compliant without counsel review.",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim EU AI Act certified for your tenant.",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )

    def test_false_eu_ai_act_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing lists EU AI Act compliant architecture review.",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )

    def test_false_high_risk_classification_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid classifies your system as high-risk under Annex III.",
                FALSE_HIGH_RISK_CLASSIFICATION_RE,
            )
        )

    def test_theme_pin_lists_five_timeline_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"timeline pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 28)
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

        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_LEGAL_CLASSIFICATION, pin_scope_plain)

    def test_docs_exist_without_false_eu_ai_act_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EU_AI_ACT_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_HIGH_RISK_CLASSIFICATION_RE)
        )
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_EU_CONFORMITY, plan_plain)
        combined_lower = combined.lower()
        self.assertIn(ANNEX_III_DATE_SNIPPET, combined_lower)
        self.assertIn("eu_ai_act_article_50_response_plan.md", crosswalk_text.lower())

    def test_h2_index_links_omnibus_timeline_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("EU_AI_ACT_OMNIBUS_TIMELINE_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eu-ai-act-omnibus-timeline-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 28\b")

    def test_article_50_plan_still_separates_rank_28_calendar(self) -> None:
        self.assertTrue(ARTICLE_50_PLAN.is_file(), "Article 50 response plan missing")
        article_50_text = ARTICLE_50_PLAN.read_text(encoding="utf-8")
        article_50_lower = article_50_text.lower()
        self.assertIn("rank **#28**", article_50_lower)
        self.assertIsNone(
            first_non_negated_pattern_match(join_honesty_corpus(article_50_text), FALSE_EU_AI_ACT_CLAIM_RE)
        )


if __name__ == "__main__":
    unittest.main()