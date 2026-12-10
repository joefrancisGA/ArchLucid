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
except (ImportError, ModuleNotFoundError):
    from ci_test_helpers import (
        HONESTY_FALSE_CLAIM_LOOKBACK_CHARS,
        first_non_negated_pattern_match,
        is_negated_false_claim_before_match,
    )

_BOD_FALSE_CLAIM_RE = re.compile(r"\bBOD[\s-]*26[\s-]*04\s+compliant\b", re.IGNORECASE)
_ENISA_FALSE_CLAIM_RE = re.compile(
    r"\bENISA(?:['\u2019]s)?[\s\u00A0\u2010-\u2015\u2212:,\/\-]+certified\b",
    re.IGNORECASE,
)
_OMB_FALSE_CLAIM_RE = re.compile(
    r"\bOMB(?:[\s\u00A0\u2010-\u2015\u2212:,\/\-]+M)?[\s\u00A0\u2010-\u2015\u2212:,\/\-]+26[\s\u00A0\u2010-\u2015\u2212:,\/\-]+15"
    r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+compliant\b",
    re.IGNORECASE,
)


class CiTestHelpersNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation_bod(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: BOD 26-04 compliant without evidence.",
                _BOD_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — BOD 26-04 compliant.",
                _BOD_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` BOD 26-04 compliant.",
                _BOD_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. BOD 26-04 compliant without assessor evidence.",
                _BOD_FALSE_CLAIM_RE,
            )
        )

    def test_negation_handles_markdown_and_punctuation_enisa(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: ENISA certified without evidence.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. ENISA certified without assessor evidence.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` ENISA certified.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — ENISA certified without evidence.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )

    def test_negation_handles_markdown_and_punctuation_omb(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: OMB M-26-15 compliant without evidence.",
                _OMB_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — OMB M-26-15 compliant.",
                _OMB_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` OMB M-26-15 compliant.",
                _OMB_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. OMB M-26-15 compliant without assessor evidence.",
                _OMB_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_enisa_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. Marketing says ENISA certified our program.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected_enisa(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim ENISA certified.   \n  Buyer copy says ENISA certified today.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_enisa_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim ENISA certified\n\nENISA certified without assessor evidence.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_omb_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. ArchLucid is OMB M-26-15 compliant.",
                _OMB_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected_omb(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim OMB M-26-15 compliant.   \n  Buyer copy says OMB M-26-15 compliant today.",
                _OMB_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_omb_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim OMB M-26-15 compliant\n\nOMB M-26-15 compliant without assessor evidence.",
                _OMB_FALSE_CLAIM_RE,
            )
        )

    def test_normalize_strips_markdown_before_negation_regex_omb(self) -> None:
        text = "**Do not** claim OMB M-26-15 compliant in procurement copy."
        match = _OMB_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        self.assertTrue(is_negated_false_claim_before_match(text, match.start()))

    def test_unmapped_does_not_suppress_bod_false_claim_matches(self) -> None:
        text = "Known exploitation | — | Unmapped at path rank | later BOD 26-04 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _BOD_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: BOD 26-04 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _BOD_FALSE_CLAIM_RE))

    def test_unmapped_does_not_suppress_enisa_false_claim_matches(self) -> None:
        text = "Labelling | — | Unmapped | later ENISA certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ENISA_FALSE_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | ENISA certified without evidence.",
                _ENISA_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_omb_false_claim_matches(self) -> None:
        text = "Honesty table | Unmapped | later OMB M-26-15 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _OMB_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies_bod(self) -> None:
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        text = f"Do not claim.{padding}BOD 26-04 compliant."
        match = _BOD_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _BOD_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies_enisa(self) -> None:
        disclaimer = "Do not claim."
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        claim_fragment = "ENISA certified"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _ENISA_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ENISA_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies_omb(self) -> None:
        disclaimer = "Do not claim."
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        claim_fragment = "OMB M-26-15 compliant"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _OMB_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _OMB_FALSE_CLAIM_RE))


_ANTHROPIC_FALSE_CLAIM_RE = re.compile(r"\bAnthropic[\s'-]*certified\b", re.IGNORECASE)


class CiTestHelpersAnthropicNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: Anthropic certified without evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. Anthropic certified without assessor evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                'Do not merge into "Anthropic certified" procurement copy.',
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Don't claim: Anthropic certified without vendor evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Don\u2019t claim: Anthropic certified without vendor evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — Anthropic certified without evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. Marketing says Anthropic certified our misuse program.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim Anthropic certified.   \n  Buyer copy says Anthropic certified today.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim Anthropic certified\n\nAnthropic certified without assessor evidence.",
                _ANTHROPIC_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Column | — | Unmapped | later Anthropic certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ANTHROPIC_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: Anthropic certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _ANTHROPIC_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies(self) -> None:
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        disclaimer = "Do not claim."
        claim_fragment = "Anthropic certified"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _ANTHROPIC_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ANTHROPIC_FALSE_CLAIM_RE))


_EU_COMMISSION_FALSE_CLAIM_RE = re.compile(
    r"\bEuropean\s+Commission\s+certified\b",
    re.IGNORECASE,
)


class CiTestHelpersEuCyberActionPlanNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: European Commission certified without evidence.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. European Commission certified without assessor evidence.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` European Commission certified.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — European Commission certified without evidence.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. Vendor lists European Commission certified on the RFP.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim European Commission certified.   \n  Buyer copy says European Commission certified today.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim European Commission certified\n\n"
                "European Commission certified without assessor evidence.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Column | — | Unmapped | later European Commission certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _EU_COMMISSION_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: European Commission certified rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _EU_COMMISSION_FALSE_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | European Commission certified without evidence.",
                _EU_COMMISSION_FALSE_CLAIM_RE,
            )
        )

    def test_negation_lookback_boundary_still_applies(self) -> None:
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        text = f"Do not claim.{padding}European Commission certified."
        match = _EU_COMMISSION_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _EU_COMMISSION_FALSE_CLAIM_RE))


_ARTICLE_50_FALSE_CLAIM_RE = re.compile(r"\bArticle[\s-]*50[\s-]*compliant\b", re.IGNORECASE)


class CiTestHelpersEuAiActArticle50NegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: Article 50 compliant without evidence.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — Article 50 compliant.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` Article 50 compliant.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. Article 50 compliant without assessor evidence.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. Vendor lists Article 50 compliant on the RFP.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim Article 50 compliant\n\nArticle 50 compliant without assessor evidence.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Labelling | — | Unmapped | later Article 50 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ARTICLE_50_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: Article 50 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _ARTICLE_50_FALSE_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | Article 50 compliant without evidence.",
                _ARTICLE_50_FALSE_CLAIM_RE,
            )
        )

    def test_negation_lookback_boundary_still_applies(self) -> None:
        disclaimer = "Do not claim."
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        claim_fragment = "Article 50 compliant"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _ARTICLE_50_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _ARTICLE_50_FALSE_CLAIM_RE))


_EO_14434_FALSE_CLAIM_RE = re.compile(r"\bEO[\s-]*14434[\s-]*compliant\b", re.IGNORECASE)


class CiTestHelpersEo14434SuperIntelligenceNegationTests(unittest.TestCase):
    def test_negation_handles_markdown_and_punctuation(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim: EO 14434 compliant without evidence.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "> Do not claim — EO 14434 compliant.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "_Do not_ `claim` EO 14434 compliant.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "No. EO 14434 compliant without assessor evidence.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim | EO 14434 compliant without evidence.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )

    def test_prior_sentence_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not expose secrets. ArchLucid is EO 14434 compliant for federal sales.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )

    def test_affirmative_claim_after_negated_sentence_still_detected(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim EO 14434 compliant.   \n  Buyer copy says EO 14434 compliant today.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )

    def test_prior_paragraph_disclaimer_does_not_suppress_claim(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Do not claim EO 14434 compliant\n\nEO 14434 compliant without assessor evidence.",
                _EO_14434_FALSE_CLAIM_RE,
            )
        )

    def test_unmapped_does_not_suppress_false_claim_matches(self) -> None:
        text = "Known exploitation | — | Unmapped at path rank | later EO 14434 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(text, _EO_14434_FALSE_CLAIM_RE))
        adjacent = "Honesty table | Unmapped: EO 14434 compliant rollout."
        self.assertIsNotNone(first_non_negated_pattern_match(adjacent, _EO_14434_FALSE_CLAIM_RE))

    def test_negation_lookback_boundary_still_applies(self) -> None:
        padding = " " + ("x" * (HONESTY_FALSE_CLAIM_LOOKBACK_CHARS + 24)) + " "
        disclaimer = "Do not claim."
        claim_fragment = "EO 14434 compliant"
        text = f"{disclaimer}{padding}{claim_fragment}"
        match = _EO_14434_FALSE_CLAIM_RE.search(text)
        self.assertIsNotNone(match)
        negation_end = text.index(disclaimer) + len(disclaimer)
        gap_to_match = match.start() - negation_end
        self.assertGreater(gap_to_match, HONESTY_FALSE_CLAIM_LOOKBACK_CHARS)
        self.assertFalse(is_negated_false_claim_before_match(text, match.start()))
        self.assertIsNotNone(first_non_negated_pattern_match(text, _EO_14434_FALSE_CLAIM_RE))


if __name__ == "__main__":
    unittest.main()