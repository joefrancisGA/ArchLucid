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

_SAMPLE_FALSE_CLAIM_RE = re.compile(
    r"\bENISA(?:['\u2019]s)?[\s\u00A0\u2010-\u2015\u2212:,\/\-]+certified\b",
    re.IGNORECASE,
)


class CiTestHelpersNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: ENISA certified without evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. ENISA certified without assessor evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` ENISA certified.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — ENISA certified without evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. Marketing says ENISA certified our program.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim ENISA certified.   \n  Buyer copy says ENISA certified today.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim ENISA certified\n\nENISA certified without assessor evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Labelling | — | Unmapped | later ENISA certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _SAMPLE_FALSE_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | ENISA certified without evidence.",
                _SAMPLE_FALSE_CLAIM_RE,
            )
        )

    def test_negation_lookback_boundary_still_applies(self) -> None:
        disclaimer = "Do not claim."
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        claim_fragment = "ENISA certified"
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