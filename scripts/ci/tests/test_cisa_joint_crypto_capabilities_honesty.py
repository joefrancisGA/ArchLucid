"""Guard CISA joint crypto capabilities pin and honesty (rank #38 slice)."""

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

PIN = REPO_ROOT / "docs/library/cisa-joint-crypto-capabilities-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CISA_JOINT_CRYPTO_CAPABILITIES_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/CISA_JOINT_CRYPTO_CAPABILITIES_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_CISA_CLAIM_RE = re.compile(
    rf"\bCISA{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certified|certification|compliant|compliance|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_JOINT_STATEMENT_IMPLEMENT_RE = re.compile(
    r"\bArchLucid\s+(?:implements|deploys|replicates)\s+"
    r"(?:CISA\s+)?joint\s+statement\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "buyer-signal-not-control-baseline",
    "crypto-advances-with-cyber-posture",
    "read-with-uk-pqc-rank-39",
    "separate-from-pqc-execution-slices",
    "customer-evidence-not-capability-attestation",
)
PLAN_SCOPE_NOT_CISA_CONFORMITY = "not a cisa conformity assessment"
PIN_SCOPE_NOT_CLASSIFIED_REPLICATION = "not classified capability replication"
EXPECTED_SOURCE = (
    "https://www.cisa.gov/news-events/news/"
    "joint-statement-recent-advances-cryptographic-and-cybersecurity-capabilities"
)


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class CisaJointCryptoCapabilitiesHonestyTests(unittest.TestCase):
    def test_false_cisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim CISA compliant architecture review.",
                FALSE_CISA_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Slide deck says CISA certified PQC readiness.",
                FALSE_CISA_CLAIM_RE,
            )
        )

    def test_false_joint_statement_implement_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "ArchLucid does not implement CISA joint statement capabilities.",
                FALSE_JOINT_STATEMENT_IMPLEMENT_RE,
            )
        )

    def test_theme_pin_lists_five_joint_statement_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 38)
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_CLASSIFIED_REPLICATION, pin_scope_plain)

    def test_docs_exist_without_false_cisa_or_implement_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_CISA_CLAIM_RE))
        self.assertIsNone(
            first_non_negated_pattern_match(combined, FALSE_JOINT_STATEMENT_IMPLEMENT_RE)
        )
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_CISA_CONFORMITY, plan_plain)
        self.assertIn("rank #39", plan_plain)
        crosswalk_plain = _markdown_plain(CROSSWALK.read_text(encoding="utf-8"))
        self.assertIn("contributor reference", crosswalk_plain)

    def test_h2_index_links_joint_statement_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("CISA_JOINT_CRYPTO_CAPABILITIES_RESPONSE_PLAN.md", h2_text)
        self.assertIn("cisa-joint-crypto-capabilities-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 38\b")


if __name__ == "__main__":
    unittest.main()