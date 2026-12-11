"""Guard EU Commission transparency code opinion pin and honesty (rank #37 slice)."""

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

PIN = REPO_ROOT / "docs/library/eu-commission-code-practice-opinion-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EU_COMMISSION_CODE_OPINION_TRANSPARENCY_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EU_COMMISSION_CODE_OPINION_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
CODE_PRACTICE_PLAN = REPO_ROOT / "docs/library/EU_AI_CODE_PRACTICE_TRANSPARENCY_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\-]+"
FALSE_COMMISSION_CERT_RE = re.compile(
    rf"\b(?:European{_FALSE_CLAIM_SEPARATOR}Commission|Commission{_FALSE_CLAIM_SEPARATOR}opinion)"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:certified|certification|compliant|compliance|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_EU_AI_ACT_CLAIM_RE = re.compile(
    rf"\bEU{_FALSE_CLAIM_SEPARATOR}AI{_FALSE_CLAIM_SEPARATOR}Act"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_ADHERENCE_PROVES_RE = re.compile(
    r"\bcode{_FALSE_CLAIM_SEPARATOR}adherence{_FALSE_CLAIM_SEPARATOR}proves\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "code-adequate-demonstration-mechanism",
    "adherence-not-conclusive-compliance",
    "separate-from-rank-32-code-text",
    "deployer-export-not-opinion-certificate",
    "article-50-obligations-via-rank-22",
)
PLAN_SCOPE_NOT_EU_CONFORMITY = "not an eu ai act conformity assessment"
PIN_SCOPE_NOT_COMMISSION_ENDORSEMENT = "not european commission endorsement of archlucid"
EXPECTED_SOURCE = (
    "https://digital-strategy.ec.europa.eu/en/library/"
    "commission-opinion-assessment-code-practice-transparency-ai-generated-content"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EuCommissionCodeOpinionTransparencyHonestyTests(unittest.TestCase):
    def test_false_commission_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim European Commission certified exports.",
                FALSE_COMMISSION_CERT_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "One-pager says Commission opinion compliant platform.",
                FALSE_COMMISSION_CERT_RE,
            )
        )

    def test_false_adherence_proves_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Adherence is not conclusive proof of compliance for deployers.",
                FALSE_ADHERENCE_PROVES_RE,
            )
        )

    def test_theme_pin_lists_five_opinion_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 37)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_COMMISSION_ENDORSEMENT, pin_scope_plain)

    def test_docs_exist_without_false_commission_or_eu_act_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_COMMISSION_CERT_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EU_AI_ACT_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ADHERENCE_PROVES_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_EU_CONFORMITY, plan_plain)
        self.assertIn("rank #32", plan_plain)
        self.assertIn("EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_links_commission_opinion_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("EU_COMMISSION_CODE_OPINION_TRANSPARENCY_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eu-commission-code-practice-opinion-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 37\b")

    def test_rank_32_plan_cross_links_opinion_slice(self) -> None:
        self.assertTrue(CODE_PRACTICE_PLAN.is_file())
        practice_text = CODE_PRACTICE_PLAN.read_text(encoding="utf-8")
        self.assertIn("rank **#37**", practice_text)


if __name__ == "__main__":
    unittest.main()