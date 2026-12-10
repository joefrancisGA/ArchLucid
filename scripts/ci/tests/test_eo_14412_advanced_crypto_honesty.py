"""Guard EO 14412 advanced crypto policy pin and honesty (rank #26 slice)."""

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

PIN = REPO_ROOT / "docs/library/eo-14412-advanced-crypto-policy-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/EO_14412_ARCHITECTURE_REVIEW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
OMB_PLAN = REPO_ROOT / "docs/library/OMB_M_26_15_PQC_RESPONSE_PLAN.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
_OPTIONAL_PUNCT_WRAPPER = r"[\(\)\[\]]*"
FALSE_EO_14412_CLAIM_RE = re.compile(
    rf"\b(?:EO{_FALSE_CLAIM_SEPARATOR}14412|Executive{_FALSE_CLAIM_SEPARATOR}Order{_FALSE_CLAIM_SEPARATOR}14412)"
    rf"(?:{_FALSE_CLAIM_SEPARATOR})?{_OPTIONAL_PUNCT_WRAPPER}"
    r"(?:aligned|certified|certification|compliance|compliant|validated|implements)\b",
    re.IGNORECASE,
)
FALSE_PQC_MIGRATION_ENGINE_RE = re.compile(
    rf"\bArchLucid\s+(?:executes|implements|files)\s+"
    rf"(?:EO\s*14412|Executive\s+Order\s+14412|federal\s+PQC|post{_FALSE_CLAIM_SEPARATOR}quantum)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "national-pqc-policy-framework",
    "key-establishment-signature-inventory",
    "omb-m-26-15-implementation-link",
    "nist-ir-8547-disallowance-horizon",
    "customer-owned-evidence-not-eo-filing",
)
PLAN_SCOPE_NOT_EO_CONFORMITY = "not an executive order conformity assessment"
PIN_SCOPE_NOT_MIGRATION_EXEC = "not automated pqc migration execution"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class Eo14412AdvancedCryptoHonestyTests(unittest.TestCase):
    def test_false_eo_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not EO 14412 compliant for this tenant.",
                FALSE_EO_14412_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim EO 14412 compliant without counsel review.",
                FALSE_EO_14412_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: EO 14412 validated for federal tenants.",
                FALSE_EO_14412_CLAIM_RE,
            )
        )

    def test_false_eo_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing lists EO 14412 compliant on the datasheet.",
                FALSE_EO_14412_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Executive Order 14412 certified for agencies.",
                FALSE_EO_14412_CLAIM_RE,
            )
        )

    def test_false_pqc_migration_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements EO 14412 for federal customers.",
                FALSE_PQC_MIGRATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_policy_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"theme pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 26)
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
        self.assertIn(PIN_SCOPE_NOT_MIGRATION_EXEC, pin_scope_plain)

    def test_docs_exist_without_false_eo_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file(), "eo-14412-advanced-crypto-policy-pin.json missing")
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_EO_14412_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PQC_MIGRATION_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_EO_CONFORMITY, plan_plain)
        self.assertIn("OMB_M_26_15_PQC_RESPONSE_PLAN.md", response_text)
        self.assertIn("NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md", response_text)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_eo_14412_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md", h2_text)
        self.assertIn("eo-14412-advanced-crypto-policy-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 26\b")

    def test_omb_plan_disclaims_eo_compliance_without_false_eo_claim(self) -> None:
        self.assertTrue(OMB_PLAN.is_file(), "OMB M-26-15 response plan missing")
        omb_text = OMB_PLAN.read_text(encoding="utf-8")
        omb_plain = _markdown_plain(omb_text)
        self.assertIn("not an omb conformity assessment", omb_plain)
        self.assertIsNone(
            first_non_negated_pattern_match(join_honesty_corpus(omb_text), FALSE_EO_14412_CLAIM_RE)
        )


if __name__ == "__main__":
    unittest.main()