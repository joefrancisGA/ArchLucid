"""Guard H2 rank #46 pin and honesty (generated contributor slice)."""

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

PIN = REPO_ROOT / "docs/library/nist-sp-800-209-rev1-security-guidelines-for-storage-infrastructure-draf-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_SP_800_209_REV1_SECURITY_GUIDELINES_FOR_STORAGE_INFRASTRUCTURE_DRAFT_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_SP_800_209_REV1_SECURITY_GUIDELINES_FOR_STORAGE_INFRASTRUCTURE_DRAFT_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

FALSE_NIST_SP_RE = re.compile(
    r"\b(?:NIST\s+)?SP[\s\u2011\u2013\u2014\-/]*800[\s\u2011\u2013\u2014\-/]*209"
    r"[\s\u2010-\u2015\u2212:,\/\-]+"
    r"(?:aligned|certified|certification|compliant|compliance|validated)\b",
    re.IGNORECASE,
)

EXPECTED_THEME_IDS = ('buyer-signal', 'evidence-in-review', 'honest-limits', 'separate-from-attestation', 'not-certification')
PLAN_SCOPE_SNIPPET = 'not a nist conformity assessment'
EXPECTED_SOURCE = 'https://csrc.nist.gov/pubs/sp/800/209/r1/ipd'


class H2Rank46HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 46)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        theme_ids = tuple(item.get("id") for item in document.get("themes", []))
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)

    def test_docs_exist_without_false_endorsement_wording(self) -> None:
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NIST_SP_RE))
        plan_plain = normalize_honesty_negation_prefix(
            RESPONSE_PLAN.read_text(encoding="utf-8").replace("\n", " ")
        ).lower()
        self.assertIn(PLAN_SCOPE_SNIPPET, plan_plain)

    def test_h2_index_links_response_plan(self) -> None:
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn('NIST_SP_800_209_REV1_SECURITY_GUIDELINES_FOR_STORAGE_INFRASTRUCTURE_DRAFT_RESPONSE_PLAN.md', h2_text)
        self.assertIn('nist-sp-800-209-rev1-security-guidelines-for-storage-infrastructure-draf-pin.json', h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 46\b")


if __name__ == "__main__":
    unittest.main()
