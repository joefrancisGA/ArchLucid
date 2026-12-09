"""Guard NIST IR 8547 PQC transition pin and honesty (rank #23 slice)."""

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

PIN = REPO_ROOT / "docs/library/nist-ir-8547-pqc-transition-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_IR_8547_ARCHITECTURE_REVIEW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_NIST_IR_CLAIM_RE = re.compile(
    rf"\b(?:NIST{_FALSE_CLAIM_SEPARATOR}IR{_FALSE_CLAIM_SEPARATOR}8547|IR{_FALSE_CLAIM_SEPARATOR}8547)"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certification|certified|compliance|compliant|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_PQC_MIGRATION_ENGINE_RE = re.compile(
    rf"\bArchLucid\s+(?:executes|implements|certifies)\s+(?:PQC|post{_FALSE_CLAIM_SEPARATOR}quantum)\s+migration\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "deprecation-timeline-2030-2035",
    "cryptography-inventory-evidence",
    "omb-m-26-15-horizon-link",
    "separate-from-platform-ir-8587",
    "customer-owned-migration-plan",
)
SCOPE_NOT_NIST_CONFORMITY = "not a nist conformity assessment"
PIN_SCOPE_NOT_MIGRATION_EXEC = "not automated pqc migration execution"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NistIr8547PqcTransitionHonestyTests(unittest.TestCase):
    def test_false_nist_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not IR 8547 compliant for this tenant.",
                FALSE_NIST_IR_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim NIST IR 8547 validated without cryptography inventory.",
                FALSE_NIST_IR_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: IR 8547 compliant without inventory evidence.",
                FALSE_NIST_IR_CLAIM_RE,
            )
        )

    def test_false_nist_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing claims NIST IR 8547 compliant for federal tenants.",
                FALSE_NIST_IR_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Procurement lists IR 8547 compliance as a product feature.",
                FALSE_NIST_IR_CLAIM_RE,
            )
        )

    def test_false_pqc_migration_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid executes PQC migration for federal tenants.",
                FALSE_PQC_MIGRATION_ENGINE_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements post\u2011quantum migration on your schedule.",
                FALSE_PQC_MIGRATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_transition_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 23)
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

        # Pin theme order matches crosswalk narrative (timeline → IR 8587 separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(SCOPE_NOT_NIST_CONFORMITY, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_MIGRATION_EXEC, scope.lower())

    def test_docs_exist_without_false_nist_certification_wording(self) -> None:
        self.assertTrue(PIN.is_file(), "nist-ir-8547-pqc-transition-pin.json missing")
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NIST_IR_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PQC_MIGRATION_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_NIST_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_nist_ir_8547_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-ir-8547-pqc-transition-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 23\b")
        self.assertIn("**Rank 8 (NIST IR 8587", h2_text)


if __name__ == "__main__":
    unittest.main()