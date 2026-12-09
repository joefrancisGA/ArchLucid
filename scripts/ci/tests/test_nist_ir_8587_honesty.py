"""Guard NIST IR 8587 pin and honesty (rank #8 platform slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/nist-ir-8587-token-protection-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_IR_8587_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_IR_8587_PLATFORM_AUTH_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

FALSE_IR_8587_CLAIM_RE = re.compile(
    r"\b(?:NIST\s+)?IR[\s-]?8587[\s-]+(?:aligned|certified|certification|compliant|validated)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "forgery-and-misuse",
    "theft-and-exfiltration",
    "pqc-signature-size",
    "binding-and-replay",
    "crypto-agility",
)
SCOPE_NOT_IR_CONFORMITY = "not an ir 8587 conformity assessment"
PIN_SCOPE_NOT_FULL_IMPLEMENTATION = "not a claim that archlucid implements every ir 8587 recommendation"


class NistIr8587HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_ir_token_protection_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        self.assertEqual(tuple(item["id"] for item in themes), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_FULL_IMPLEMENTATION, scope.lower())

    def test_docs_exist_without_false_ir_8587_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = response_text + crosswalk_text + pin_text
        self.assertIsNone(FALSE_IR_8587_CLAIM_RE.search(combined))
        self.assertIn(SCOPE_NOT_IR_CONFORMITY, response_text.lower())
        self.assertIn("TRIAL_AUTH.md", crosswalk_text)

    def test_h2_index_links_nist_ir_8587_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("NIST_IR_8587_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-ir-8587-token-protection-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()