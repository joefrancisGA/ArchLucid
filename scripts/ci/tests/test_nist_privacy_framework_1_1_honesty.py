"""Guard NIST Privacy Framework 1.1 pin and honesty (rank #16 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/nist-privacy-framework-1-1-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NIST_PRIVACY_FRAMEWORK_1_1_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NIST_PRIVACY_FRAMEWORK_1_1_PACK_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_PRIVACY_FRAMEWORK_CERT_RE = re.compile(
    rf"\b(?:NIST\s+)?Privacy\s+Framework(?:\s+1\.1)?{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliance|compliant)\b",
    re.IGNORECASE,
)
FALSE_PF_11_ALIGNED_MARKETING_RE = re.compile(
    r"\bPrivacy\s+Framework\s+1\.1\s+aligned\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "csf-2-outcome-alignment",
    "identity-subcategory-moves",
    "corpus-1-0-vocabulary-drift",
    "gdpr-and-ai-governance-are-separate",
    "evidence-not-privacy-program-certification",
)
PLAN_SCOPE_NOT_PF_CONFORMITY = "nist privacy framework conformity assessment"
PIN_SCOPE_NOT_PF_CONFORMITY = "not a privacy framework conformity assessment"
PIN_SCOPE_NOT_NIST_ENDORSEMENT = "not nist endorsement"
EXPECTED_SOURCE_PDF = (
    "https://www.nist.gov/system/files/documents/2026/12/08/NIST%20Privacy%20Framework%201.1%20Core.pdf"
)


def _join_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def _first_false_privacy_claim(text: str) -> re.Match[str] | None:
    for pattern in (FALSE_PRIVACY_FRAMEWORK_CERT_RE, FALSE_PF_11_ALIGNED_MARKETING_RE):
        match = pattern.search(text)

        if match is not None:
            return match

    return None


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class NistPrivacyFramework11HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_pf_themes(self) -> None:
        self.assertTrue(PIN.is_file(), "PF 1.1 theme pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 16)
        self.assertEqual(document.get("sourceCorePdf"), EXPECTED_SOURCE_PDF)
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
        self.assertIn(PIN_SCOPE_NOT_PF_CONFORMITY, scope.lower())

    def test_docs_exist_without_false_privacy_framework_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file(), "PF 1.1 response plan missing")
        self.assertTrue(CROSSWALK.is_file(), "PF 1.1 pack crosswalk missing")
        combined = _join_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(_first_false_privacy_claim(combined))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_PF_CONFORMITY, plan_plain)
        self.assertIn("does not certify", plan_plain)
        self.assertIn("nist-csf-2-architecture", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_links_nist_privacy_framework_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("NIST_PRIVACY_FRAMEWORK_1_1_RESPONSE_PLAN.md", h2_text)
        self.assertIn("nist-privacy-framework-1-1-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()