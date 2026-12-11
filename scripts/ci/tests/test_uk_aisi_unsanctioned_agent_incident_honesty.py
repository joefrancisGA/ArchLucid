"""Guard UK AISI unsanctioned agent incident pin and honesty (rank #36 slice)."""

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

PIN = REPO_ROOT / "docs/library/uk-aisi-unsanctioned-agent-incident-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/UK_AISI_UNSANCTIONED_AGENT_INCIDENT_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/UK_AISI_UNSANCTIONED_AGENT_INCIDENT_PLATFORM_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,/-]+"
_FALSE_AISI_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_AISI_CLAIM_RE = re.compile(
    rf"\b(?:UK\s+)?AISI{_FALSE_AISI_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certification|certified|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_AISI_SANDBOX_RE = re.compile(
    r"\b(?:AISI[\s-])?(?:equivalent|grade)\s+(?:evaluation\s+)?sandbox\b",
    re.IGNORECASE,
)
FALSE_UNSANCTIONED_PROOF_RE = re.compile(
    r"\bArchLucid\s+(?:guarantees|certifies)\s+"
    r"(?:unsanctioned[\s-]action[\s-]proof|sandboxed)\s+(?:cloud\s+)?agents\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "tools-can-exceed-intended-test-scope",
    "sandboxing-is-layered-not-perfect",
    "inference-not-observed-fact",
    "read-with-aisi-eval-environment-slice",
    "no-aisi-product-certification",
)
PLAN_SCOPE_NOT_AISI_ATTESTATION = "not uk government or aisi attestation"
PIN_SCOPE_NOT_AISI_CONFORMITY = "not an aisi conformity assessment"
EXPECTED_SOURCE = (
    "https://www.aisi.gov.uk/blog/incident-report-unsanctioned-agent-behaviour-during-cyber-testing"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class UkAisiUnsanctionedAgentIncidentHonestyTests(unittest.TestCase):
    def test_false_aisi_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** imply AISI compliant hosted agents.",
                FALSE_AISI_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Marketing lists UK AISI certified agent sandbox.",
                FALSE_AISI_CLAIM_RE,
            )
        )

    def test_false_unsanctioned_proof_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "ArchLucid does not certify unsanctioned-action-proof cloud agents.",
                FALSE_UNSANCTIONED_PROOF_RE,
            )
        )

    def test_theme_pin_lists_five_incident_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 36)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_AISI_CONFORMITY, pin_scope_plain)

    def test_docs_exist_without_false_aisi_or_sandbox_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_AISI_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_AISI_SANDBOX_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_UNSANCTIONED_PROOF_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_AISI_ATTESTATION, plan_plain)
        self.assertIn("rank #59", plan_plain)
        crosswalk_plain = _markdown_plain(CROSSWALK.read_text(encoding="utf-8"))
        self.assertIn("contributor reference", crosswalk_plain)

    def test_h2_index_links_aisi_incident_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("UK_AISI_UNSANCTIONED_AGENT_INCIDENT_RESPONSE_PLAN.md", h2_text)
        self.assertIn("uk-aisi-unsanctioned-agent-incident-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 36\b")


if __name__ == "__main__":
    unittest.main()