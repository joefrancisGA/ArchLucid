"""Guard CISA BOD 26-04 implementation guidance pin and honesty (rank #9 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/cisa-bod-26-04-verify-triage-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"
REMEDIATION = REPO_ROOT / "docs/library/REMEDIATION_PRIORITIZATION_AND_WAVES.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_BOD_COMPLIANCE_RE = re.compile(
    rf"\b(?:BOD[\s-]*26[\s-]*04|CISA){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|implements)\b",
    re.IGNORECASE,
)
FALSE_BOD_ENGINE_RE = re.compile(
    r"\b(?:implements|automates|runs)\s+(?:federal\s+)?(?:patch\s+)?order\s+per\s+(?:CISA|BOD)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "forensic-triage-before-patch",
    "patch-does-not-evict-intruder",
    "verify-on-later-snapshot",
    "monitoring-and-recurrence",
    "separate-from-directive-rank-2",
)
SCOPE_NOT_BOD_CONFORMITY = "bod 26-04 conformity assessment"


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class CisaBod2604HonestyTests(unittest.TestCase):
    def test_verify_triage_pin_lists_five_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 9)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        self.assertEqual(tuple(item["id"] for item in themes), EXPECTED_THEME_IDS)
        self.assertIn(SCOPE_NOT_BOD_CONFORMITY, document.get("scope", "").lower())

    def test_new_docs_avoid_false_bod_compliance_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = (
            RESPONSE_PLAN.read_text(encoding="utf-8")
            + CROSSWALK.read_text(encoding="utf-8")
            + PIN.read_text(encoding="utf-8")
        )
        self.assertIsNone(FALSE_BOD_COMPLIANCE_RE.search(combined))
        self.assertIsNone(FALSE_BOD_ENGINE_RE.search(combined))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(SCOPE_NOT_BOD_CONFORMITY, plan_plain)
        self.assertIn("not a bod 26-04 conformity assessment", plan_plain)
        self.assertIn("verify on next snapshot", CROSSWALK.read_text(encoding="utf-8").lower())

    def test_h2_index_links_cisa_bod_implementation_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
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