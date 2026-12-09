"""Guard ENISA agentic cyber ops pin and honesty (rank #6 slice)."""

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
PIN = REPO_ROOT / "docs/library/enisa-agentic-cyber-ops-seven-phase-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
_FALSE_ENISA_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA{_FALSE_ENISA_POSSESSIVE}{_FALSE_CLAIM_GLUE}"
    r"(?:aligned|certified|certification|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
EXPECTED_PHASE_IDS = ("01", "02", "03", "04", "05", "06", "07")
SCOPE_NOT_ENISA_CONFORMITY_ASSESSMENT = "not an enisa conformity assessment"
PIN_SCOPE_NOT_ENISA_ENDORSEMENT = "not enisa endorsement"


class EnisaAgenticCyberOpsHonestyTests(unittest.TestCase):
    def test_false_enisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match("This is not an ENISA certification program.", FALSE_ENISA_CLAIM_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA certified deployment", FALSE_ENISA_CLAIM_RE)
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match("ENISA\u2019s certified posture", FALSE_ENISA_CLAIM_RE)
        )

    def test_false_enisa_claim_scan_skips_do_not_claim_guidance(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim ENISA aligned operations without evidence.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim, imply, or assert ENISA certified operations without evidence.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Don't say you're ENISA certified without a conformity assessment on file.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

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
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ENISA_CLAIM_RE))
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY_ASSESSMENT, response_text.lower())
        self.assertIn("FND-185", crosswalk_text)

    def test_h2_index_links_enisa_agentic_cyber_ops_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md", h2_text)
        self.assertIn("enisa-agentic-cyber-ops-seven-phase-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()