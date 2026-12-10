"""Guard ENISA frontier code review advisory pin and honesty (rank #30 slice)."""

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

PIN = REPO_ROOT / "docs/library/enisa-frontier-code-review-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_FRONTIER_CODE_REVIEW_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_FRONTIER_CODE_REVIEW_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,/-]+"
_FALSE_ENISA_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA{_FALSE_ENISA_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certification|certified|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_MODEL_CODE_REVIEW_REPLACEMENT_RE = re.compile(
    r"\bArchLucid\s+(?:replaces|automates)\s+(?:human\s+)?(?:code\s+review|SAST)\b",
    re.IGNORECASE,
)
FALSE_MODEL_FINDING_CLOSURE_RE = re.compile(
    r"\bmodel\s+(?:findings?|output)\s+(?:closes?|resolves?)\s+governance\s+findings?\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "frontier-model-review-experiment",
    "model-output-as-lead",
    "committed-manifest-authority",
    "separate-from-securenow-sast",
    "separate-from-rank-27-ai-assisted-sd",
)
SCOPE_NOT_ENISA_CONFORMITY = "not an enisa conformity assessment"
PIN_SCOPE_NOT_REPO_CODE_REVIEW = "not automated frontier model code review on customer repositories"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EnisaFrontierCodeReviewHonestyTests(unittest.TestCase):
    def test_false_enisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ENISA alignment for code review.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

    def test_false_enisa_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Procurement lists ENISA certified AI code review.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

    def test_false_model_replacement_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid replaces human code review for Azure estates.",
                FALSE_MODEL_CODE_REVIEW_REPLACEMENT_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Model findings close governance findings without citations.",
                FALSE_MODEL_FINDING_CLOSURE_RE,
            )
        )

    def test_theme_pin_lists_five_advisory_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 30)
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
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, pin_scope_plain)
        self.assertIn(PIN_SCOPE_NOT_REPO_CODE_REVIEW, pin_scope_plain)

    def test_docs_exist_without_false_enisa_or_replacement_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ENISA_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_MODEL_CODE_REVIEW_REPLACEMENT_RE)
        )
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_MODEL_FINDING_CLOSURE_RE)
        )
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_enisa_frontier_code_review_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("ENISA_FRONTIER_CODE_REVIEW_RESPONSE_PLAN.md", h2_text)
        self.assertIn("enisa-frontier-code-review-2026-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 30\b")


if __name__ == "__main__":
    unittest.main()