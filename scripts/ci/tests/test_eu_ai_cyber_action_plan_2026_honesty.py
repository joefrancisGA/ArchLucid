"""Guard EU AI cyber action plan 2026 pin and honesty (rank #21 slice)."""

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

PIN = REPO_ROOT / "docs/library/eu-ai-cyber-action-plan-2026-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EU_AI_CYBER_ACTION_PLAN_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EU_AI_CYBER_ACTION_PLAN_2026_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
_COM_IDENTIFIER = (
    r"COM(?:"
    rf"\s*\(\s*2026\s*\)(?:{_FALSE_CLAIM_SEPARATOR})?577"
    rf"|{_FALSE_CLAIM_SEPARATOR}2026(?:{_FALSE_CLAIM_SEPARATOR}|/\s*)577"
    r")"
)
FALSE_EU_COMMISSION_CLAIM_RE = re.compile(
    rf"\b(?:European{_FALSE_CLAIM_SEPARATOR}Commission|EU{_FALSE_CLAIM_SEPARATOR}Action{_FALSE_CLAIM_SEPARATOR}Plan|{_COM_IDENTIFIER})"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_NIS2_CONFORMITY_RE = re.compile(
    r"\bArchLucid\s+(?:certifies|files|implements)\s+(?:NIS2|CRA)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "nis2-cra-ai-policy-triangle",
    "safe-advanced-ai-deployment",
    "european-model-evaluation-context",
    "architecture-review-as-policy-input",
    "separate-from-rank-22-ai-act-50",
)
PLAN_SCOPE_NOT_EU_CONFORMITY = "not a european commission or eu conformity assessment"
PIN_SCOPE_NOT_ENDORSEMENT = "not european commission endorsement"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EuAiCyberActionPlan2026HonestyTests(unittest.TestCase):
    def test_false_eu_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not European Commission compliant for this tenant.",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: EU Action Plan compliant without counsel evidence.",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim—European Commission endorsed without filing evidence.",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )

    def test_false_eu_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "European Commission validated our architecture program",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "COM(2026) 577 compliant procurement narrative",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "COM(2026)577 compliant without counsel review.",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "COM 2026/577 compliant in the RFP.",
                FALSE_EU_COMMISSION_CLAIM_RE,
            )
        )

    def test_com_identifier_requires_577_in_com_variants(self) -> None:
        self.assertIsNone(FALSE_EU_COMMISSION_CLAIM_RE.search("COM(2026) compliant procurement narrative"))
        self.assertIsNone(FALSE_EU_COMMISSION_CLAIM_RE.search("COM 2026 compliant without dossier number"))
        self.assertIsNone(
            FALSE_EU_COMMISSION_CLAIM_RE.search("Calendar year 2026 577 compliant rollout narrative.")
        )

    def test_theme_pin_lists_five_action_plan_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 21)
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

        # Pin JSON order follows H2 narrative (NIS2/CRA → Article 50 separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_ENDORSEMENT, scope.lower())
        self.assertIn("not eu legal conformity assessment", scope.lower())

    def test_docs_exist_without_false_eu_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EU_COMMISSION_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NIS2_CONFORMITY_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_EU_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_and_path_ranking_link_eu_action_plan_slice(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("EU_AI_CYBER_ACTION_PLAN_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eu-ai-cyber-action-plan-2026-theme-pin.json", h2_text)
        self.assertTrue(PATH_RANKING.is_file())
        ranking_text = PATH_RANKING.read_text(encoding="utf-8")
        self.assertIn("EU AI cyber action plan", ranking_text)
        self.assertIn("EU_AI_CYBER_ACTION_PLAN_2026_RESPONSE_PLAN.md", ranking_text)


if __name__ == "__main__":
    unittest.main()