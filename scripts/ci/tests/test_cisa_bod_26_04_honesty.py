"""Guard CISA BOD 26-04 implementation guidance pin and honesty (rank #9 slice)."""

from __future__ import annotations

import json
import re
import unittest
from re import Match
from typing import Optional

try:
    from .ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )
except ModuleNotFoundError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )
PIN = REPO_ROOT / "docs/library/cisa-bod-26-04-verify-triage-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"
REMEDIATION = REPO_ROOT / "docs/library/REMEDIATION_PRIORITIZATION_AND_WAVES.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\/\-]+"
FALSE_BOD_COMPLIANCE_RE = re.compile(
    rf"\b(?:BOD[\s-]*26[\s-]*04|CISA){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certification|certified|compliance|compliant|validated|implements)\b",
    re.IGNORECASE,
)
FALSE_BOD_CLAIM_FIRST_RE = re.compile(
    rf"\b(?:compliant|certified|certification|aligned|validated)\s+with\s+(?:CISA\s+)?BOD[\s-]*26[\s-]*04\b",
    re.IGNORECASE,
)
FALSE_BOD_IMPLEMENTS_DIRECTIVE_RE = re.compile(
    rf"\b(?:fully\s+)?implements\s+(?:federal\s+)?BOD[\s-]*26[\s-]*04\b",
    re.IGNORECASE,
)
FALSE_BOD_IMPLEMENTED_STATE_RE = re.compile(
    rf"\bBOD[\s-]*26[\s-]*04{_FALSE_CLAIM_SEPARATOR}(?:is\s+)?(?:implemented|enforced|automated)\b",
    re.IGNORECASE,
)
FALSE_BOD_ENGINE_RE = re.compile(
    r"\b(?:implements|automates|runs)\s+(?:federal\s+)?(?:patch\s+)?order\s+per\s+(?:CISA|BOD)\b",
    re.IGNORECASE,
)
FALSE_BOD_PATTERNS = (
    FALSE_BOD_COMPLIANCE_RE,
    FALSE_BOD_CLAIM_FIRST_RE,
    FALSE_BOD_IMPLEMENTS_DIRECTIVE_RE,
    FALSE_BOD_IMPLEMENTED_STATE_RE,
    FALSE_BOD_ENGINE_RE,
)
EXPECTED_THEME_IDS = (
    "forensic-triage-before-patch",
    "patch-does-not-evict-intruder",
    "verify-on-later-snapshot",
    "monitoring-and-recurrence",
    "separate-from-directive-rank-2",
)
SCOPE_NOT_BOD_CONFORMITY = "bod 26 04 conformity assessment"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


def _first_false_bod_claim(text: str) -> Optional[Match[str]]:
    for pattern in FALSE_BOD_PATTERNS:
        match = first_non_negated_pattern_match(text, pattern)

        if match is not None:
            return match

    return None


class CisaBod2604HonestyTests(unittest.TestCase):
    def test_false_bod_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            _first_false_bod_claim("We are not BOD 26-04 compliant for this tenant."),
        )
        self.assertIsNone(_first_false_bod_claim("Not certified with CISA BOD 26-04"))
        self.assertIsNone(
            _first_false_bod_claim("Do not claim: BOD 26-04 compliant without a customer attestation."),
        )
        self.assertIsNone(
            _first_false_bod_claim(
                "**Do not** claim BOD 26-04 compliant without a customer attestation.",
            ),
        )

    def test_false_bod_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(_first_false_bod_claim("Fully implements BOD 26-04 federal patch order"))
        self.assertIsNotNone(_first_false_bod_claim("Certified with CISA BOD 26-04"))
        self.assertIsNotNone(_first_false_bod_claim("CISA / certified for BOD 26-04 triage"))
        self.assertIsNotNone(
            _first_false_bod_claim(
                "Known exploitation | — | Unmapped at path rank | later BOD 26-04 compliant rollout.",
            ),
        )
        self.assertIsNotNone(
            _first_false_bod_claim("Path rank | Unmapped: BOD 26-04 compliant rollout."),
        )

    def test_verify_triage_pin_lists_five_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 9)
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

        # Pin theme order matches verify-triage narrative (forensic triage → rank #2 directive separation).
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(SCOPE_NOT_BOD_CONFORMITY, pin_scope_plain)

    def test_new_docs_avoid_false_bod_compliance_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(_first_false_bod_claim(combined))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_BOD_CONFORMITY, plan_plain)
        self.assertIn("not a bod 26 04 conformity assessment", plan_plain)
        self.assertIn("verify on next snapshot", crosswalk_text.lower())

    def test_h2_index_links_cisa_bod_implementation_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertNotIn("=======", h2_text)
        self.assertNotIn(">>>>>>>", h2_text)
        self.assertIn("CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md", h2_text)
        self.assertIn("cisa-bod-26-04-verify-triage-pin.json", h2_text)

    def test_existing_securenow_bod_sections_still_disclaim_compliance_engine(self) -> None:
        self.assertTrue(PATH_RANKING.is_file(), "SECURENOW_PATH_RANKING.md missing")
        self.assertTrue(REMEDIATION.is_file(), "REMEDIATION_PRIORITIZATION_AND_WAVES.md missing")
        path_plain = _markdown_plain(PATH_RANKING.read_text(encoding="utf-8"))
        remediation_plain = _markdown_plain(REMEDIATION.read_text(encoding="utf-8"))
        self.assertIn("neither is a bod compliance engine", path_plain)
        self.assertIn("does not implement that directive", remediation_plain)


if __name__ == "__main__":
    unittest.main()