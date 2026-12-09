"""Guard EO 14434 Super Intelligence pin and honesty (rank #24 slice)."""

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

PIN = REPO_ROOT / "docs/library/eo-14434-super-intelligence-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EO_14434_SUPER_INTELLIGENCE_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
SI_RMF_PLAN = REPO_ROOT / "docs/library/SI_RMF_2_0_DRAFT_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
# Optional parens/brackets between EO reference and claim keyword (e.g. "EO 14434 (compliant)").
_OPTIONAL_PUNCT_WRAPPER = r"[\(\)\[\]]*"
FALSE_EO_14434_CLAIM_RE = re.compile(
    rf"\b(?:EO{_FALSE_CLAIM_SEPARATOR}14434|Executive{_FALSE_CLAIM_SEPARATOR}Order{_FALSE_CLAIM_SEPARATOR}14434)"
    rf"(?:{_FALSE_CLAIM_SEPARATOR})?{_OPTIONAL_PUNCT_WRAPPER}"
    r"(?:aligned|certified|certification|compliance|compliant|validated|implements)\b",
    re.IGNORECASE,
)
FALSE_SUPER_INTELLIGENCE_CERTIFIED_RE = re.compile(
    rf"\bSuper{_FALSE_CLAIM_SEPARATOR}Intelligence{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated)\b",
    re.IGNORECASE,
)
FALSE_EO_MANDATED_RENAME_RE = re.compile(
    r"\b(?:renamed|rebranded)\s+(?:for|per|under)\s+(?:EO\s*14434|Executive\s+Order\s+14434)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "executive-branch-non-statutory-wording",
    "statutory-definition-15-usc-9401",
    "prior-documents-unchanged",
    "vendor-not-bound-by-eo",
    "separate-from-si-rmf-draft-hold",
)
PLAN_SCOPE_NOT_EO_CONFORMITY = "not an executive order conformity assessment"
PIN_SCOPE_NOT_PACK_RETITLE = "not a directive to retitle shipped policy pack framework strings"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class EO14434SuperIntelligenceHonestyTests(unittest.TestCase):
    def test_false_eo_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not EO 14434 compliant for this tenant.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: EO 14434 compliant without agency counsel review.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim EO 14434 compliant in federal procurement copy.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim Super Intelligence certified for the shipped pack.",
                FALSE_SUPER_INTELLIGENCE_CERTIFIED_RE,
            )
        )

    def test_false_eo_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid is EO 14434 compliant for federal sales.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Buyer sheet: EO 14434: compliant without counsel.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing claims EO 14434 (compliant) on the one-pager.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists EO 14434(compliant) without counsel review.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Federal sheet lists EO 14434 / compliant without counsel.",
                FALSE_EO_14434_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Product is Super Intelligence certified out of the box.",
                FALSE_SUPER_INTELLIGENCE_CERTIFIED_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "We rebranded for Executive Order 14434 last quarter.",
                FALSE_EO_MANDATED_RENAME_RE,
            )
        )

    def test_theme_pin_lists_five_super_intelligence_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"theme pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 24)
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

        # Pin JSON order matches H2 narrative (statutory hook → SI RMF draft hold).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_PACK_RETITLE, pin_scope_plain)

    def test_docs_exist_without_false_eo_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file(), f"theme pin missing: {PIN}")
        self.assertTrue(RESPONSE_PLAN.is_file(), f"response plan missing: {RESPONSE_PLAN}")
        self.assertTrue(CROSSWALK.is_file(), f"architecture crosswalk missing: {CROSSWALK}")
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EO_14434_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SUPER_INTELLIGENCE_CERTIFIED_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EO_MANDATED_RENAME_RE))
        plan_plain = _markdown_plain(response_text)
        response_lower = response_text.lower()
        self.assertIn(PLAN_SCOPE_NOT_EO_CONFORMITY, plan_plain)
        self.assertIn("nist ai rmf v1.0", response_lower)
        self.assertIn("SI_RMF_2_0_DRAFT_RESPONSE_PLAN.md", crosswalk_text)

    def test_h2_index_links_eo_14434_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eo-14434-super-intelligence-theme-pin.json", h2_text)

    def test_si_rmf_plan_still_disclaims_eo_mandated_pack_retitling(self) -> None:
        self.assertTrue(SI_RMF_PLAN.is_file(), "SI RMF 2.0 draft response plan missing")
        si_rmf_text = SI_RMF_PLAN.read_text(encoding="utf-8")
        si_rmf_lower = si_rmf_text.lower()
        self.assertIn("archlucid is not an executive agency", si_rmf_lower)
        self.assertIn("do not describe the pack as an si rmf 2.0", si_rmf_lower)
        self.assertIsNone(
            first_non_negated_pattern_match(
                join_honesty_corpus(si_rmf_text),
                FALSE_EO_14434_CLAIM_RE,
            )
        )


if __name__ == "__main__":
    unittest.main()