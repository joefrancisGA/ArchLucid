"""Regression tests for shared honesty negation helpers."""

from __future__ import annotations

import re
import unittest

try:
    from .ci_test_helpers import (
        HONESTY_FALSE_CLAIM_LOOKBACK_CHARS,
        first_non_negated_pattern_match,
        is_negated_false_claim_before_match,
    )
except ImportError:
    from ci_test_helpers import (
        HONESTY_FALSE_CLAIM_LOOKBACK_CHARS,
        first_non_negated_pattern_match,
        is_negated_false_claim_before_match,
    )

_SAMPLE_FALSE_CLAIM_RE = re.compile(r"\bEO[\s-]*14434[\s-]*compliant\b", re.IGNORECASE)


class CiTestHelpersNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: EO 14434 compliant without evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — EO 14434 compliant.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` EO 14434 compliant.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. EO 14434 compliant without assessor evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | EO 14434 compliant without evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. ArchLucid is EO 14434 compliant for federal sales.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim EO 14434 compliant.   \n  Buyer copy says EO 14434 compliant today.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim EO 14434 compliant\n\nEO 14434 compliant without assessor evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Known exploitation | — | Unmapped at path rank | later EO 14434 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _SAMPLE_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: EO 14434 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _SAMPLE_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies(self) -> None:
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        disclaimer = "Do not claim."
        claim_fragment = "EO 14434 compliant"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _SAMPLE_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _SAMPLE_FALSE_CLAIM_RE))


if __name__ == "__main__":
    unittest.main()