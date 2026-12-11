"""Guard NIST SP 800-239 AI datacenter draft pin and honesty (rank #42 slice)."""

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

PIN = REPO_ROOT / "docs/library/nist-sp-800-239-ai-datacenter-draft-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_SP_800_239_AI_DATACENTER_DRAFT_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_SP_800_239_AI_DATACENTER_ARCHITECTURE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_SP_800_239_CLAIM_RE = re.compile(
    rf"\b(?:NIST{_FALSE_CLAIM_SEPARATOR})?SP{_FALSE_CLAIM_SEPARATOR}800[\s\u2011\u2013\u2014\-/]239"
    rf"{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|compliance|validated|endorsed)\b",
    re.IGNORECASE,
)
FALSE_DATACENTER_CERT_RE = re.compile(
    r"\bNIST\s+AI\s+data[\s-]center\s+certified\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "draft-ipd-not-final-baseline",
    "training-serving-estate-in-scope",
    "hpc-threat-posture-context",
    "separate-from-archlucid-hosted-saas",
    "evidence-not-nist-datacenter-cert",
)
PLAN_SCOPE_NOT_NIST_CONFORMITY = "not an sp 800 239 conformity assessment"
PIN_SCOPE_NOT_DATACENTER_CERT = "not proof that archlucid secures customer ai data centers"
EXPECTED_SOURCE = "https://csrc.nist.gov/pubs/sp/800/239/ipd"


class NistSp800239AiDatacenterDraftHonestyTests(unittest.TestCase):
    def test_false_sp_800_239_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim SP 800-239 compliant without assessor evidence.",
                FALSE_SP_800_239_CLAIM_RE,
            )
        )

    def test_theme_pin_lists_five_datacenter_draft_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 42)
        self.assertEqual(document.get("sourceLandingPage"), EXPECTED_SOURCE)
        self.assertEqual(document.get("documentStatus"), "draft")
        theme_ids = tuple(item.get("id") for item in document.get("themes", []))
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(PIN_SCOPE_NOT_DATACENTER_CERT, pin_scope_plain)

    def test_docs_exist_without_false_sp_800_239_wording(self) -> None:
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SP_800_239_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_DATACENTER_CERT_RE))
        plan_plain = normalize_honesty_negation_prefix(
            RESPONSE_PLAN.read_text(encoding="utf-8").replace("\n", " ")
        ).lower()
        self.assertIn(PLAN_SCOPE_NOT_NIST_CONFORMITY, plan_plain)

    def test_h2_index_links_sp_800_239_plan(self) -> None:
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("NIST_SP_800_239_AI_DATACENTER_DRAFT_RESPONSE_PLAN.md", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 42\b")


if __name__ == "__main__":
    unittest.main()