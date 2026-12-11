"""Guard NCSC cryptographic agility PQC pin and honesty (rank #43 slice)."""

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

PIN = REPO_ROOT / "docs/library/ncsc-crypto-agility-pqc-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NCSC_CRYPTO_AGILITY_PQC_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NCSC_CRYPTO_AGILITY_PQC_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_NCSC_CERT_RE = re.compile(
    rf"\b(?:UK\s+)?NCSC{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliant|compliance|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_AGILITY_ENGINE_RE = re.compile(
    rf"\bArchLucid\s+(?:enforces|implements|certifies)\s+"
    rf"(?:cryptographic\s+)?agility\b",
    re.IGNORECASE,
)
FALSE_PQC_MIGRATION_ENGINE_RE = re.compile(
    rf"\bArchLucid\s+(?:executes|implements|certifies)\s+"
    rf"(?:PQC|post{_FALSE_CLAIM_GLUE}quantum)\s+migration\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "agility-beside-algorithm-swap",
    "inventory-protocol-agility-in-review",
    "link-uk-pqc-sibling-slices",
    "separate-from-platform-ir-8587",
    "customer-owned-agility-not-ncsc-cert",
)
PLAN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
PIN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
EXPECTED_SOURCE = (
    "https://www.ncsc.gov.uk/blogs/cryptographic-agility-part-of-your-pqc-migration"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NcscCryptoAgilityPqcHonestyTests(unittest.TestCase):
    def test_false_ncsc_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** imply NCSC compliant cryptographic agility.",
                FALSE_NCSC_CERT_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Buyer deck claims NCSC endorsed agility for ArchLucid.",
                FALSE_NCSC_CERT_RE,
            )
        )

    def test_false_agility_and_migration_engine_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "ArchLucid does not implement cryptographic agility in your estate.",
                FALSE_AGILITY_ENGINE_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "ArchLucid does not execute PQC migration on your estate.",
                FALSE_PQC_MIGRATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_agility_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 43)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_NCSC_CONFORMITY, pin_scope_plain)

    def test_docs_exist_without_false_ncsc_or_engine_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NCSC_CERT_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_AGILITY_ENGINE_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PQC_MIGRATION_ENGINE_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_NCSC_CONFORMITY, plan_plain)
        self.assertIn("rank #39", plan_plain)

    def test_h2_index_links_ncsc_agility_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NCSC_CRYPTO_AGILITY_PQC_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ncsc-crypto-agility-pqc-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 43\b")


if __name__ == "__main__":
    unittest.main()