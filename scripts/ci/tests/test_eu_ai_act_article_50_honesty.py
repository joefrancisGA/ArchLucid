"""Guard EU AI Act Article 50 transparency pin and honesty (rank #22 slice)."""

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

PIN = REPO_ROOT / "docs/library/eu-ai-act-article-50-transparency-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EU_AI_ACT_ARTICLE_50_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\-]+"
FALSE_EU_AI_ACT_CLAIM_RE = re.compile(
    rf"\b(?:EU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act|Article{_FALSE_CLAIM_SEPARATOR}50)"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_EU_AI_ACT_COMPLIANCE_NOUN_RE = re.compile(
    rf"\b(?:EU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act|Article{_FALSE_CLAIM_SEPARATOR}50)"
    rf"{_FALSE_CLAIM_SEPARATOR}compliance\b",
    re.IGNORECASE,
)
_FALSE_VERB_FIRST_VERB = (
    r"certifies|certified|claims?|claimed|implements|implemented|ensures?|ensured|validated|endorsed?"
)
FALSE_VERB_FIRST_EU_AI_ACT_COMPLIANCE_RE = re.compile(
    rf"\b(?:{_FALSE_VERB_FIRST_VERB})\s+"
    rf"(?:EU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act|Article{_FALSE_CLAIM_SEPARATOR}50)"
    rf"{_FALSE_CLAIM_SEPARATOR}compliance\b",
    re.IGNORECASE,
)
FALSE_ARTICLE_50_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:implements|automates|certifies)\s+Article\s+50\b",
    re.IGNORECASE,
)
FALSE_EU_AI_ACT_PATTERNS = (
    FALSE_EU_AI_ACT_CLAIM_RE,
    FALSE_EU_AI_ACT_COMPLIANCE_NOUN_RE,
    FALSE_VERB_FIRST_EU_AI_ACT_COMPLIANCE_RE,
)
EXPECTED_THEME_IDS = (
    "deployer-vs-provider-duties",
    "generated-review-prose",
    "deepfake-and-public-interest-labels",
    "evidence-not-labelling-engine",
    "separate-from-rank-21-com-577",
)
PLAN_SCOPE_CONFORMITY_RE = re.compile(
    r"not\s+an?\s+eu\s+article\s+50\s+conformity\s+assessment",
    re.IGNORECASE,
)
PIN_SCOPE_NOT_EXPORT_SATISFACTION = "do not satisfy article 50 transparency duties"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


def _first_false_eu_ai_act_claim(text: str) -> re.Match[str] | None:
    for pattern in FALSE_EU_AI_ACT_PATTERNS:
        match = first_non_negated_pattern_match(text, pattern)

        if match is not None:
            return match

    return None


class EuAiActArticle50HonestyTests(unittest.TestCase):
    def test_false_eu_ai_act_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not Article 50 compliant for this tenant.",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: Article 50 compliant without counsel review.",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ArchLucid certifies EU AI Act compliance.",
                FALSE_VERB_FIRST_EU_AI_ACT_COMPLIANCE_RE,
            )
        )

    def test_false_article_50_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements Article 50 marking for exports.",
                FALSE_ARTICLE_50_ENGINE_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "EU AI Act certified transparency program",
                FALSE_EU_AI_ACT_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Vendor certifies EU AI Act compliance for procurement reviewers.",
                FALSE_VERB_FIRST_EU_AI_ACT_COMPLIANCE_RE,
            )
        )
        self.assertIsNotNone(_first_false_eu_ai_act_claim("claimed EU AI Act compliance last quarter"))
        self.assertIsNotNone(
            _first_false_eu_ai_act_claim("This release ensures EU AI Act compliance for EU tenants.")
        )

    def test_theme_pin_lists_five_article_50_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 22)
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

        # Pin theme order is part of the slice contract (pin JSON, crosswalk table, path ranking).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_EXPORT_SATISFACTION, scope.lower())

    def test_docs_exist_without_false_article_50_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(_first_false_eu_ai_act_claim(combined))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ARTICLE_50_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIsNotNone(PLAN_SCOPE_CONFORMITY_RE.search(plan_plain))
        self.assertIn("article 50", plan_plain)
        self.assertIn("conformity assessment", plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_eu_ai_act_article_50_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eu-ai-act-article-50-transparency-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()