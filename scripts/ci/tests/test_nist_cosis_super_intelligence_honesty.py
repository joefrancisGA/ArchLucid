"""Guard NIST COSIS super-intelligence pin and honesty (rank #34 slice)."""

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

PIN = REPO_ROOT / "docs/library/nist-cosis-super-intelligence-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_COSIS_SUPER_INTELLIGENCE_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_COSIS_SUPER_INTELLIGENCE_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
EO_14434_PLAN = REPO_ROOT / "docs/library/EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_COSIS_CLAIM_RE = re.compile(
    rf"\b(?:COSIS|NIST{_FALSE_CLAIM_SEPARATOR}COSIS){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certified|certification|compliant|conformity|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_SP800_53_OVERLAY_CLAIM_RE = re.compile(
    rf"\b(?:SP[\s-]?800[\s-]?53|800[\s-]?53){_FALSE_CLAIM_SEPARATOR}"
    r"(?:overlay{_FALSE_CLAIM_SEPARATOR})?"
    r"(?:aligned|certified|certification|compliant|implemented|satisfied)\b",
    re.IGNORECASE,
)
FALSE_OVERLAY_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:implements|maps|satisfies)\s+"
    r"(?:COSIS|SP[\s-]?800[\s-]?53)\s+"
    r"(?:control\s+)?overlays?\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "cosis-project-renamed-oct-2026",
    "predictive-ai-overlay-outline-only",
    "no-sp800-53-overlay-baseline-yet",
    "separate-from-eo-14434-rank-24",
    "separate-from-si-rmf-draft-rank-1",
)
PLAN_SCOPE_NOT_COSIS_CONFORMITY = "not a nist cosis or sp 800 53 overlay conformity assessment"
PIN_SCOPE_NOT_ATO_BASELINE = "not in product cosis or ato control baselines"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NistCosisSuperIntelligenceHonestyTests(unittest.TestCase):
    def test_false_cosis_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim COSIS compliant without assessor evidence.",
                FALSE_COSIS_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim NIST COSIS certified for this tenant.",
                FALSE_COSIS_CLAIM_RE,
            )
        )

    def test_false_cosis_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists COSIS aligned exports.",
                FALSE_COSIS_CLAIM_RE,
            )
        )

    def test_false_overlay_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements COSIS control overlays for federal buyers.",
                FALSE_OVERLAY_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_cosis_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 34)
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
        self.assertIn(PIN_SCOPE_NOT_ATO_BASELINE, pin_scope_plain)

    def test_docs_exist_without_false_cosis_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(EO_14434_PLAN.is_file(), "rank #24 EO plan required for cross-links")
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_COSIS_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SP800_53_OVERLAY_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_OVERLAY_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_COSIS_CONFORMITY, plan_plain)
        self.assertIn("SECURENOW_PATH_RANKING.md", crosswalk_text)
        self.assertIn("EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md", response_text)

    def test_h2_index_links_nist_cosis_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NIST_COSIS_SUPER_INTELLIGENCE_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-cosis-super-intelligence-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 34\b")


if __name__ == "__main__":
    unittest.main()