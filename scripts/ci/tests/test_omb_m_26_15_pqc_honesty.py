"""Guard OMB M-26-15 PQC pin and honesty (rank #12 ArchLucid slice)."""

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
PIN = REPO_ROOT / "docs/library/omb-m-26-15-pqc-migration-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/OMB_M_26_15_PQC_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/OMB_M_26_15_ARCHITECTURE_REVIEW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
_OMB_MEMO_ID = (
    rf"OMB(?:{_FALSE_CLAIM_SEPARATOR}M)?{_FALSE_CLAIM_SEPARATOR}26{_FALSE_CLAIM_SEPARATOR}15"
)
FALSE_OMB_PQC_CLAIM_RE = re.compile(
    rf"\b(?:{_OMB_MEMO_ID}|OMB){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certification|certified|compliance|compliant|validated)\b",
    re.IGNORECASE,
)
FALSE_PQC_COMPLIANCE_ENGINE_RE = re.compile(
    r"\b(?:certifies|implements|files)\s+(?:(?:OMB|federal)\s+)?"
    r"(?:PQC|post[\s-]quantum)(?:\s+(?:compliance|migration|plans?))?\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "hi-impact-hva-migration-plan",
    "cryptography-inventory-in-review",
    "algorithm-agility",
    "separate-from-platform-ir-8587",
    "nist-ir-8547-horizon",
)
SCOPE_NOT_OMB_CONFORMITY = "not an omb conformity assessment"
PIN_SCOPE_NOT_FULL_DISCOVERY = "not automated discovery"


def _markdown_plain(text: str) -> str:
    """Lowercase scope text with markdown decoration removed (not negation-prefix normalization)."""
    plain = text.replace("\n", " ")
    plain = plain.replace("*", "").replace("_", "").replace("`", "")
    plain = plain.replace(">", " ")

    return re.sub(r"\s+", " ", plain).lower()


class OmbM2615PqcHonestyTests(unittest.TestCase):
    def test_false_omb_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not OMB M-26-15 compliant for this tenant.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ArchLucid certifies OMB M-26-15 compliance.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim OMB M-26-15 compliant without inventory evidence.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim OMB M-26-15 compliant without inventory evidence.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: OMB M-26-15 compliant without cryptography inventory.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim—OMB M-26-15 aligned without assessor evidence.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )

    def test_false_omb_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "OMB M\u201126\u201115 compliant rollout",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "OMB M-26-15 validated for high-impact systems.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Procurement lists OMB M-26-15 compliance as a product feature.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "OMB M-26-15: compliant per vendor questionnaire.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Vendor claims OMB M-26-15 / compliant on the datasheet.",
                FALSE_OMB_PQC_CLAIM_RE,
            )
        )

    def test_false_pqc_compliance_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match("ArchLucid files federal PQC.", FALSE_PQC_COMPLIANCE_ENGINE_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Product implements OMB post-quantum migration.",
                FALSE_PQC_COMPLIANCE_ENGINE_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Vendor implements PQC migration for the tenant.",
                FALSE_PQC_COMPLIANCE_ENGINE_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid certifies federal PQC",
                FALSE_PQC_COMPLIANCE_ENGINE_RE,
            )
        )

    def test_pin_lists_five_pqc_migration_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 12)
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

        # Pin JSON order matches H2 narrative (inventory → IR 8587 / IR 8547 separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(SCOPE_NOT_OMB_CONFORMITY, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_FULL_DISCOVERY, scope.lower())

    def test_docs_avoid_false_omb_pqc_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_OMB_PQC_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PQC_COMPLIANCE_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_OMB_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_omb_m_26_15_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("OMB_M_26_15_PQC_RESPONSE_PLAN.md", h2_text)
        self.assertIn("omb-m-26-15-pqc-migration-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()