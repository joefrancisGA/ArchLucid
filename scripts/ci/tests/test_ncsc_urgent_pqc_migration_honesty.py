"""Guard NCSC urgent PQC migration pin and honesty (rank #39 slice)."""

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

PIN = REPO_ROOT / "docs/library/ncsc-urgent-pqc-migration-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NCSC_URGENT_PQC_MIGRATION_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NCSC_URGENT_PQC_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_NCSC_CERT_RE = re.compile(
    rf"\b(?:UK\s+)?NCSC{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliant|compliance|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_PQC_MIGRATION_ENGINE_RE = re.compile(
    rf"\bArchLucid\s+(?:executes|implements|certifies)\s+"
    rf"(?:PQC|post{_FALSE_CLAIM_GLUE}quantum)\s+migration\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "urgent-uk-pqc-migration-signal",
    "public-key-inventory-in-review",
    "uk-companion-to-us-pqc-slices",
    "separate-from-platform-ir-8587",
    "customer-owned-plan-not-ncsc-filing",
)
PLAN_SCOPE_NOT_NCSC_ATTESTATION = "not uk government or ncsc attestation"
PIN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
EXPECTED_SOURCE = (
    "https://www.ncsc.gov.uk/news/ncsc-advises-urgent-action-on-migration-to-post-quantum-cryptography"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NcscUrgentPqcMigrationHonestyTests(unittest.TestCase):
    def test_false_ncsc_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** imply NCSC compliant PQC migration.",
                FALSE_NCSC_CERT_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists NCSC certified post-quantum readiness.",
                FALSE_NCSC_CERT_RE,
            )
        )

    def test_false_pqc_migration_engine_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "ArchLucid does not execute PQC migration on your estate.",
                FALSE_PQC_MIGRATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_pqc_notice_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 39)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_NCSC_CONFORMITY, pin_scope_plain)

    def test_docs_exist_without_false_ncsc_or_migration_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NCSC_CERT_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PQC_MIGRATION_ENGINE_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_NCSC_ATTESTATION, plan_plain)
        self.assertIn("rank #23", plan_plain)

    def test_h2_index_links_ncsc_pqc_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NCSC_URGENT_PQC_MIGRATION_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ncsc-urgent-pqc-migration-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 39\b")


if __name__ == "__main__":
    unittest.main()