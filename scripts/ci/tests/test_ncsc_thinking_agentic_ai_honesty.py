"""Guard NCSC thinking-before-agentic pin and honesty (rank #29 slice)."""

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

PIN = REPO_ROOT / "docs/library/ncsc-thinking-agentic-ai-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NCSC_THINKING_AGENTIC_AI_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
NCSC_RANK_17_PLAN = REPO_ROOT / "docs/library/NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_NCSC_CERT_RE = re.compile(
    rf"\b(?:UK\s+)?NCSC{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_NCSC_READINESS_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:certifies|implements|automates)\s+NCSC(?:'s)?\s+"
    r"(?:agentic\s+)?(?:adoption|readiness)\s+(?:checklist|requirements)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "named-human-owner-before-production",
    "least-privilege-agent-access",
    "short-lived-credentials",
    "incident-plan-before-real-systems",
    "etsi-en-304-223-reference-not-cert",
)
PLAN_SCOPE_NOT_NCSC_ATTESTATION = "not uk government or ncsc attestation"
PIN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
EXPECTED_SOURCE_PDF = (
    "https://www.ncsc.gov.uk/sites/default/files/2026-06/Thinking-carefully-before-adopting-agentic-AI.pdf"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class NcscThinkingAgenticAiHonestyTests(unittest.TestCase):
    def test_false_ncsc_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim NCSC compliant without assessor evidence.",
                FALSE_NCSC_CERT_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim UK NCSC certified for agentic adoption.",
                FALSE_NCSC_CERT_RE,
            )
        )

    def test_false_ncsc_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Product datasheet lists NCSC certified agentic AI.",
                FALSE_NCSC_CERT_RE,
            )
        )

    def test_false_ncsc_readiness_engine_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid implements NCSC adoption checklist for every tenant.",
                FALSE_NCSC_READINESS_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_checklist_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"NCSC thinking agentic pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 29)
        self.assertEqual(document.get("sourcePdf"), EXPECTED_SOURCE_PDF)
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

        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_NCSC_CONFORMITY, pin_scope_plain)

    def test_docs_exist_without_false_ncsc_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_NCSC_CERT_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_NCSC_READINESS_ENGINE_RE)
        )
        plan_plain = _markdown_plain(response_text)
        self.assertIn(PLAN_SCOPE_NOT_NCSC_ATTESTATION, plan_plain)
        self.assertIn("NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md", response_text)

    def test_h2_index_links_ncsc_thinking_agentic_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ncsc-thinking-agentic-ai-2026-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 29\b")

    def test_rank_17_plan_cross_links_rank_29_without_false_ncsc_claim(self) -> None:
        self.assertTrue(NCSC_RANK_17_PLAN.is_file(), "NCSC rank #17 plan missing")
        rank_17_text = NCSC_RANK_17_PLAN.read_text(encoding="utf-8")
        self.assertIn("rank **#29**", rank_17_text.lower())
        self.assertIsNone(
            first_non_negated_pattern_match(join_honesty_corpus(rank_17_text), FALSE_NCSC_CERT_RE)
        )


if __name__ == "__main__":
    unittest.main()