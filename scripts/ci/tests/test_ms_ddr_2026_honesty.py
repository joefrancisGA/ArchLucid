"""Guard Microsoft DDR 2026 pin and honesty (rank #7 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/ms-ddr-2026-threat-theme-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/MS_DDR_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/MS_DDR_2026_ARCHITECTURE_EVIDENCE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

FALSE_MS_DDR_CLAIM_RE = re.compile(
    r"\b(?:Microsoft\s+)?(?:DDR|Digital\s+Defense\s+Report)[\s-]+(?:aligned|certified|certification|"
    r"validated|endorsed|approved)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "identity-control-plane",
    "trust-chain-abuse",
    "exposure-velocity-gap",
    "ai-attack-acceleration",
    "intelligence-to-action",
)
SCOPE_NOT_MS_ENDORSEMENT = "not a microsoft digital defense report endorsement"


class MsDdr2026HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_ddr_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        self.assertCountEqual([item["id"] for item in themes], EXPECTED_THEME_IDS)

    def test_docs_exist_without_false_microsoft_ddr_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        self.assertIsNone(FALSE_MS_DDR_CLAIM_RE.search(response_text))
        self.assertIsNone(FALSE_MS_DDR_CLAIM_RE.search(crosswalk_text))
        self.assertIn(SCOPE_NOT_MS_ENDORSEMENT, response_text.lower())
        self.assertIn("FND-186", crosswalk_text)

    def test_h2_index_links_ms_ddr_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file())
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("MS_DDR_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ms-ddr-2026-threat-theme-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()