"""Guard EU transparency code of practice pin and honesty (rank #32 slice)."""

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

PIN = REPO_ROOT / "docs/library/eu-ai-code-practice-transparency-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EU_AI_CODE_PRACTICE_TRANSPARENCY_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EU_AI_CODE_PRACTICE_TRANSPARENCY_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
ARTICLE_50_PLAN = REPO_ROOT / "docs/library/EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\-]+"
FALSE_CODE_OF_PRACTICE_CLAIM_RE = re.compile(
    rf"\b(?:code{_FALSE_CLAIM_SEPARATOR}of{_FALSE_CLAIM_SEPARATOR}practice|transparency{_FALSE_CLAIM_SEPARATOR}code)"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed|signed)\b",
    re.IGNORECASE,
)
FALSE_EU_AI_ACT_CLAIM_RE = re.compile(
    rf"\bEU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_MARKING_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:implements|automates|certifies)\s+"
    r"(?:Article\s+50|AI[\s-]generated\s+content)\s+"
    r"(?:marking|labelling|labeling)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "voluntary-code-not-mandatory-signing",
    "demonstrating-article-50-marking",
    "legal-duty-without-signature",
    "deployer-export-not-code-adherence",
    "separate-from-commission-opinion-rank-37",
)
PLAN_SCOPE_NOT_EU_CONFORMITY = "not an eu ai act conformity assessment"
PIN_SCOPE_NOT_CODE_SIGNATORY = "not code signatory attestation"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EuAiCodePracticeTransparencyHonestyTests(unittest.TestCase):
    def test_false_code_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim transparency code compliant without counsel.",
                FALSE_CODE_OF_PRACTICE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim code of practice signed on your behalf.",
                FALSE_CODE_OF_PRACTICE_CLAIM_RE,
            )
        )

    def test_false_code_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists transparency code certified exports.",
                FALSE_CODE_OF_PRACTICE_CLAIM_RE,
            )
        )

    def test_false_marking_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements Article 50 marking for every PDF.",
                FALSE_MARKING_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_code_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 32)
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
        self.assertIn(PIN_SCOPE_NOT_CODE_SIGNATORY, pin_scope_plain)

    def test_docs_exist_without_false_code_or_eu_act_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_CODE_OF_PRACTICE_CLAIM_RE)
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EU_AI_ACT_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_MARKING_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_EU_CONFORMITY, plan_plain)
        self.assertIn("EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md", crosswalk_text)

    def test_h2_index_links_code_of_practice_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("EU_AI_CODE_PRACTICE_TRANSPARENCY_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eu-ai-code-practice-transparency-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 32\b")

    def test_article_50_plan_cross_links_rank_32(self) -> None:
        self.assertTrue(ARTICLE_50_PLAN.is_file(), "Article 50 plan missing")
        article_50_text = ARTICLE_50_PLAN.read_text(encoding="utf-8")
        self.assertIn("rank **#32**", article_50_text.lower())


if __name__ == "__main__":
    unittest.main()