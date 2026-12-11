"""Guard NCSC familiar weaknesses faster pin and honesty (rank #41 slice)."""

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

PIN = REPO_ROOT / "docs/library/ncsc-familiar-weaknesses-faster-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NCSC_FAMILIAR_WEAKNESSES_FASTER_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_NCSC_CERT_RE = re.compile(
    rf"\b(?:UK\s+)?NCSC{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliant|compliance|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_AGENTIC_SCANNER_RE = re.compile(
    r"\b(?:new\s+)?agentic[\s-]attack\s+scanner\b",
    re.IGNORECASE,
)
FALSE_AGENTIC_BLOCK_RE = re.compile(
    r"\bSecureNow\s+(?:detects|blocks|prevents)\s+agentic\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "weaknesses-stay-familiar",
    "speed-not-new-taxonomy",
    "no-agentic-attack-scanner",
    "read-with-intrusion-and-step-change",
    "read-with-cisa-agentic-frameworks",
)
PLAN_SCOPE_NOT_NCSC_ATTESTATION = "not uk government or ncsc attestation"
PIN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
EXPECTED_SOURCE = (
    "https://www.ncsc.gov.uk/blogs/familiar-weaknesses-exploited-faster-defending-against-agentic-cyber-attacks"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NcscFamiliarWeaknessesFasterHonestyTests(unittest.TestCase):
    def test_false_ncsc_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** imply NCSC compliant SecureNow deployment.",
                FALSE_NCSC_CERT_RE,
            )
        )

    def test_false_agentic_block_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "SecureNow does not detect agentic attacks at runtime.",
                FALSE_AGENTIC_BLOCK_RE,
            )
        )

    def test_theme_pin_lists_five_blog_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 41)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_NCSC_CONFORMITY, pin_scope_plain)

    def test_docs_exist_without_false_ncsc_or_agentic_product_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NCSC_CERT_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_AGENTIC_BLOCK_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_AGENTIC_SCANNER_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_NCSC_ATTESTATION, plan_plain)
        self.assertIn("rank #33", plan_plain)

    def test_h2_index_links_familiar_weaknesses_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ncsc-familiar-weaknesses-faster-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 41\b")


if __name__ == "__main__":
    unittest.main()