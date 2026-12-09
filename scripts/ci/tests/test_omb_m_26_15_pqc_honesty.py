"""Guard OMB M-26-15 PQC pin and honesty (rank #12 ArchLucid slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path
from re import Match

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/omb-m-26-15-pqc-migration-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/OMB_M_26_15_PQC_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/OMB_M_26_15_ARCHITECTURE_REVIEW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_OMB_PQC_CLAIM_RE = re.compile(
    rf"\b(?:OMB[\s-]*M[\s-]*26[\s-]*15|OMB){_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated)\b",
    re.IGNORECASE,
)
FALSE_PQC_COMPLIANCE_ENGINE_RE = re.compile(
    r"\b(?:certifies|implements|files)\s+(?:OMB|federal)\s+(?:PQC|post[\s-]quantum)\s+",
    re.IGNORECASE,
)
NEGATED_BEFORE_CLAIM_RE = re.compile(r"\bnot\b\s*$", re.IGNORECASE)
EXPECTED_THEME_IDS = (
    "hi-impact-hva-migration-plan",
    "cryptography-inventory-in-review",
    "algorithm-agility",
    "separate-from-platform-ir-8587",
    "nist-ir-8547-horizon",
)
SCOPE_NOT_OMB_CONFORMITY = "not an omb conformity assessment"
PIN_SCOPE_NOT_FULL_DISCOVERY = "not automated discovery"


def _join_honesty_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def _first_non_negated_false_claim(text: str, pattern: re.Pattern[str]) -> Match[str] | None:
    for match in pattern.finditer(text):
        prefix = text[max(0, match.start() - 120) : match.start()]
        if NEGATED_BEFORE_CLAIM_RE.search(prefix):
            continue

        return match

    return None


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class OmbM2615PqcHonestyTests(unittest.TestCase):
    def test_pin_lists_five_pqc_migration_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 12)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        self.assertEqual(tuple(item["id"] for item in themes), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(SCOPE_NOT_OMB_CONFORMITY, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_FULL_DISCOVERY, scope.lower())

    def test_docs_avoid_false_omb_pqc_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = _join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(_first_non_negated_false_claim(combined, FALSE_OMB_PQC_CLAIM_RE))
        self.assertIsNone(_first_non_negated_false_claim(combined, FALSE_PQC_COMPLIANCE_ENGINE_RE))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(SCOPE_NOT_OMB_CONFORMITY, plan_plain)
        self.assertIn("REPEAT_REVIEW_LOOP.md", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_links_omb_m_26_15_response_plan(self) -> None:
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("OMB_M_26_15_PQC_RESPONSE_PLAN.md", h2_text)
        self.assertIn("omb-m-26-15-pqc-migration-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()