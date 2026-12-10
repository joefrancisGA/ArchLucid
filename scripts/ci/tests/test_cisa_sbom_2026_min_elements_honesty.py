"""Guard CISA 2026 SBOM minimum elements pin and honesty (rank #31 slice)."""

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

PIN = REPO_ROOT / "docs/library/cisa-sbom-2026-min-elements-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CISA_SBOM_2026_MIN_ELEMENTS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/CISA_SBOM_2026_EVIDENCE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_CISA_SBOM_CLAIM_RE = re.compile(
    rf"\b(?:CISA|SBOM){_FALSE_CLAIM_SEPARATOR}"
    r"(?:minimum[\s-]elements[\s-])?"
    r"(?:aligned|certification|certified|compliance|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_SBOM_GENERATION_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:generates|produces|emits)\s+"
    r"(?:CISA[\s-]compliant\s+)?(?:SPDX|CycloneDX|SBOM)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "minimum-elements-refresh-2026",
    "ingredient-rows-in-sealed-package",
    "customer-declared-not-scanner-sbom",
    "securenow-inventory-as-ingredient-context",
    "not-cisa-sbom-conformity-assessment",
)
PLAN_SCOPE_NOT_CISA_SBOM_CONFORMITY = "not a cisa sbom conformity assessment"
PIN_SCOPE_NOT_AUTOMATED_SBOM = "not automated spdx or cyclonedx generation"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class CisaSbom2026MinElementsHonestyTests(unittest.TestCase):
    def test_false_cisa_sbom_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim CISA SBOM compliant without assessor evidence.",
                FALSE_CISA_SBOM_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim SBOM minimum-elements certified for this tenant.",
                FALSE_CISA_SBOM_CLAIM_RE,
            )
        )

    def test_false_cisa_sbom_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists CISA SBOM compliant exports.",
                FALSE_CISA_SBOM_CLAIM_RE,
            )
        )

    def test_false_sbom_generation_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid generates CISA-compliant SPDX SBOM for every review.",
                FALSE_SBOM_GENERATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_sbom_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 31)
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
        self.assertIn(PIN_SCOPE_NOT_AUTOMATED_SBOM, pin_scope_plain)

    def test_docs_exist_without_false_cisa_sbom_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_CISA_SBOM_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_SBOM_GENERATION_ENGINE_RE)
        )
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_CISA_SBOM_CONFORMITY, plan_plain)
        self.assertIn("SECURENOW_ARCHITECT_PLANE.md", crosswalk_text)

    def test_h2_index_links_cisa_sbom_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("CISA_SBOM_2026_MIN_ELEMENTS_RESPONSE_PLAN.md", h2_text)
        self.assertIn("cisa-sbom-2026-min-elements-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 31\b")


if __name__ == "__main__":
    unittest.main()