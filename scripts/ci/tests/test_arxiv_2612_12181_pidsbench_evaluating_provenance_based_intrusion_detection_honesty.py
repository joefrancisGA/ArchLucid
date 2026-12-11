"""Guard H2 rank #88 pin and honesty (generated contributor slice)."""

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

PIN = REPO_ROOT / "docs/library/arxiv-2612-12181-pidsbench-evaluating-provenance-based-intrusion-detecti-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ARXIV_2612_12181_PIDSBENCH_EVALUATING_PROVENANCE_BASED_INTRUSION_DETECTION_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ARXIV_2612_12181_PIDSBENCH_EVALUATING_PROVENANCE_BASED_INTRUSION_DETECTION_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

FALSE_OFFICIAL_BASELINE_RE = re.compile(
    r"\b(?:official\s+control\s+baseline|ARXIV(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
    r"(?:certified|endorsed|validated))\b",
    re.IGNORECASE,
)
FALSE_PRODUCT_IMPLEMENTS_RE = re.compile(
    r"\bArchLucid\s+implements\s+this\s+preprint\b",
    re.IGNORECASE,
)

EXPECTED_THEME_IDS = ('buyer-signal', 'evidence-in-review', 'honest-limits', 'separate-from-attestation', 'not-certification')
PLAN_SCOPE_SNIPPET = 'not an official control baseline and not a product conformity assessment'
EXPECTED_SOURCE = 'https://arxiv.org/abs/2612.12181'


class H2Rank88HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 88)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        theme_ids = tuple(item.get("id") for item in document.get("themes", []))
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)

    def test_docs_exist_without_false_endorsement_wording(self) -> None:
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_OFFICIAL_BASELINE_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_PRODUCT_IMPLEMENTS_RE))
        plan_plain = normalize_honesty_negation_prefix(
            RESPONSE_PLAN.read_text(encoding="utf-8").replace("\n", " ")
        ).lower()
        self.assertIn(PLAN_SCOPE_SNIPPET, plan_plain)

    def test_h2_index_links_response_plan(self) -> None:
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn('ARXIV_2612_12181_PIDSBENCH_EVALUATING_PROVENANCE_BASED_INTRUSION_DETECTION_RESPONSE_PLAN.md', h2_text)
        self.assertIn('arxiv-2612-12181-pidsbench-evaluating-provenance-based-intrusion-detecti-pin.json', h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 88\b")


if __name__ == "__main__":
    unittest.main()
