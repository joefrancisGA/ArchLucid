"""Guard NIST SP 800-18 Rev. 2 pin and honesty (rank #18 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/nist-sp-800-18-rev2-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_SP_800_18_REV2_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_SP_800_18_REV2_REVIEW_PACKAGE_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212\-]+)"
FALSE_SP800_18_SSP_RE = re.compile(
    rf"\b(?:NIST\s+)?(?:SP\s*)?800[\s.-]*18{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliant|compliance)\b",
    re.IGNORECASE,
)
FALSE_GENERATES_SSP_RE = re.compile(
    r"\bgenerates\s+(?:your\s+)?(?:system\s+security\s+plan|SSP)\b",
    re.IGNORECASE,
)
FALSE_ATO_CLAIM_RE = re.compile(
    r"\b(?:grants?|provides?)\s+authorization\s+to\s+operate\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "rmf-aligned-system-plan-content",
    "machine-readable-plan-artifacts",
    "sealed-package-boundary",
    "supply-chain-and-privacy-chapters",
    "evidence-not-ato",
)
PIN_SCOPE_NOT_NIST_ENDORSEMENT = "not nist endorsement"
PIN_SCOPE_NOT_ATO_OR_SSP = "not an authorization-to-operate or ssp conformity assessment"


def _join_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def _first_false_sp800_18_claim(text: str) -> re.Match[str] | None:
    for pattern in (FALSE_SP800_18_SSP_RE, FALSE_GENERATES_SSP_RE, FALSE_ATO_CLAIM_RE):
        match = pattern.search(text)

        if match is not None:
            return match

    return None


class NistSp80018Rev2HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_sp800_18_themes(self) -> None:
        self.assertTrue(PIN.is_file(), "SP 800-18 Rev. 2 pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 18)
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
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_NIST_ENDORSEMENT, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_ATO_OR_SSP, scope.lower())

    def test_docs_exist_without_false_ssp_or_ato_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file(), "SP 800-18 response plan missing")
        self.assertTrue(CROSSWALK.is_file(), "SP 800-18 crosswalk missing")
        response_plan_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        combined = _join_corpus(
            response_plan_text,
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(_first_false_sp800_18_claim(combined))
        self.assertIn("REVIEW_RECORD_INTEGRITY.md", response_plan_text)

    def test_h2_index_links_nist_sp_800_18_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("NIST_SP_800_18_REV2_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-sp-800-18-rev2-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()