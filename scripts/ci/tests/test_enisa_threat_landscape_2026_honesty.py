"""Guard ENISA Threat Landscape 2026 pin and honesty (rank #13 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

try:
    from .ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus
except ImportError:
    from ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/enisa-threat-landscape-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_THREAT_LANDSCAPE_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_THREAT_LANDSCAPE_2026_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
_FALSE_ENISA_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA{_FALSE_ENISA_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "supplier-cloud-dependency-impact",
    "third-party-blast-radius",
    "ai-expanded-kill-chain",
    "incident-trend-context",
    "separate-from-other-enisa-h2-slices",
)
SCOPE_NOT_ENISA_CONFORMITY = "not an enisa conformity assessment"
PIN_SCOPE_NOT_ENISA_ENDORSEMENT = "not enisa endorsement"
EXPECTED_SOURCE_URL = "https://www.enisa.europa.eu/publications/enisa-threat-landscape-2026"


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class EnisaThreatLandscape2026HonestyTests(unittest.TestCase):
    def test_false_enisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "This is not an ENISA conformity assessment.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA certified threat landscape", FALSE_ENISA_CLAIM_RE)
        )

    def test_false_enisa_claim_regex_matches_typographic_apostrophe(self) -> None:
        self.assertIsNotNone(FALSE_ENISA_CLAIM_RE.search("ENISA\u2019s certified posture"))

    def test_theme_pin_lists_five_threat_landscape_themes(self) -> None:
        self.assertTrue(PIN.is_file(), "Expected theme pin JSON to exist")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 13)
        self.assertEqual(document.get("sourceLandingPage"), EXPECTED_SOURCE_URL)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)

        for idx, item in enumerate(themes):
            self.assertIsInstance(item, dict, f"Theme entry at index {idx} must be an object")
            self.assertIn("id", item, f"Theme entry at index {idx} missing required 'id' key")

        theme_ids = tuple(item.get("id") for item in themes)
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)

        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_ENISA_ENDORSEMENT, scope.lower())
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, scope.lower())
        incident_note = document.get("incidentSampleNote", "")
        self.assertIn("8257", incident_note.replace(",", ""))

    def test_docs_exist_without_false_enisa_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PIN.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ENISA_CLAIM_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, plan_plain)
        self.assertIn("SECURENOW_ARCHITECT_PLANE.md", crosswalk_text)
        self.assertIn("REPEAT_REVIEW_LOOP.md", crosswalk_text)

    def test_h2_index_links_enisa_threat_landscape_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("ENISA_THREAT_LANDSCAPE_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("enisa-threat-landscape-2026-pin.json", h2_text)
        self.assertIn("ENISA_THREAT_LANDSCAPE_2026_CROSSWALK.md", h2_text)


if __name__ == "__main__":
    unittest.main()