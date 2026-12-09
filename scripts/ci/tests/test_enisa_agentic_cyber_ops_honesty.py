"""Guard ENISA agentic cyber ops pin and honesty (rank #6 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path
from re import Match

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/enisa-agentic-cyber-ops-seven-phase-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA(?:'s)?{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
NEGATED_BEFORE_ENISA_CLAIM_RE = re.compile(r"\bnot\b\s*$", re.IGNORECASE)
EXPECTED_PHASE_IDS = ("01", "02", "03", "04", "05", "06", "07")
SCOPE_NOT_ENISA_CONFORMITY_ASSESSMENT = "not an enisa conformity assessment"
PIN_SCOPE_NOT_ENISA_ENDORSEMENT = "not enisa endorsement"


def _join_honesty_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def _first_non_negated_false_enisa_claim(text: str) -> Match[str] | None:
    for match in FALSE_ENISA_CLAIM_RE.finditer(text):
        prefix = text[max(0, match.start() - 120) : match.start()]
        if NEGATED_BEFORE_ENISA_CLAIM_RE.search(prefix):
            continue

        return match

    return None


class EnisaAgenticCyberOpsHonestyTests(unittest.TestCase):
    def test_phase_pin_lists_seven_enisa_roadmap_steps(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        phases = document.get("phases")
        self.assertIsInstance(phases, list)
        self.assertEqual(len(phases), 7)
        phase_ids: list[str] = []
        for index, item in enumerate(phases):
            self.assertIsInstance(item, dict, f"phases[{index}] must be an object")
            phase_id = item.get("id")
            self.assertIsInstance(phase_id, str, f"phases[{index}] must include id string")
            self.assertTrue(phase_id, f"phases[{index}].id must be non-empty")
            phase_ids.append(phase_id)

        self.assertEqual(tuple(phase_ids), EXPECTED_PHASE_IDS)
        scope = document.get("scope", "")
        self.assertIsInstance(scope, str)
        self.assertIn(PIN_SCOPE_NOT_ENISA_ENDORSEMENT, scope.lower())

    def test_response_and_crosswalk_exist_without_false_enisa_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PIN.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = _join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(_first_non_negated_false_enisa_claim(combined))
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY_ASSESSMENT, response_text.lower())
        self.assertIn("FND-185", crosswalk_text)


if __name__ == "__main__":
    unittest.main()