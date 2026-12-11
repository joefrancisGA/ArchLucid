"""Guard NIST SP 800-82 Rev. 4 OT draft pin and honesty (rank #40 slice)."""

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

PIN = REPO_ROOT / "docs/library/nist-sp-800-82-rev4-ot-draft-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_SP_800_82_REV4_OT_DRAFT_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_SP_800_82_REV4_OT_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_SP_800_82_CLAIM_RE = re.compile(
    rf"\b(?:NIST{_FALSE_CLAIM_SEPARATOR})?SP{_FALSE_CLAIM_SEPARATOR}800[\s\u2011\u2013\u2014\-/]82"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|compliance|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_OT_DISCOVERY_RE = re.compile(
    r"\bSecureNow\s+(?:discovers?|maps?|scans?)\s+(?:ICS|OT|operational\s+technology)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "draft-ipd-not-final-baseline",
    "cloud-path-to-ot-dependency",
    "healthcare-industrial-medicaid-context",
    "separate-from-sp-800-18-rank-18",
    "findings-require-cited-path",
)
PLAN_SCOPE_NOT_NIST_OT_CONFORMITY = "not an sp 800 82 or nist ot conformity assessment"
PIN_SCOPE_NOT_ICS_DISCOVERY = "not ics or ot protocol discovery"
PIN_DOCUMENT_STATUS_DRAFT = "draft"
EXPECTED_SOURCE = "https://csrc.nist.gov/pubs/sp/800/82/r4/ipd"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NistSp80082Rev4OtDraftHonestyTests(unittest.TestCase):
    def test_false_sp_800_82_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** imply NIST SP 800-82 compliant SecureNow deployment.",
                FALSE_SP_800_82_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing lists SP 800-82 certified OT coverage.",
                FALSE_SP_800_82_CLAIM_RE,
            )
        )

    def test_false_ot_discovery_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "SecureNow does not scan OT networks on plant floors.",
                FALSE_OT_DISCOVERY_RE,
            )
        )

    def test_theme_pin_lists_five_ot_draft_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 40)
        self.assertEqual(document.get("sourceLandingPage"), EXPECTED_SOURCE)
        self.assertEqual(document.get("documentStatus"), PIN_DOCUMENT_STATUS_DRAFT)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_ICS_DISCOVERY, pin_scope_plain)

    def test_docs_exist_without_false_sp_800_82_or_ot_discovery_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SP_800_82_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_OT_DISCOVERY_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_NIST_OT_CONFORMITY, plan_plain)
        self.assertIn("rank #18", plan_plain)
        crosswalk_plain = _markdown_plain(CROSSWALK.read_text(encoding="utf-8"))
        self.assertIn("contributor reference", crosswalk_plain)

    def test_h2_index_links_sp_800_82_ot_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NIST_SP_800_82_REV4_OT_DRAFT_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-sp-800-82-rev4-ot-draft-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 40\b")


if __name__ == "__main__":
    unittest.main()