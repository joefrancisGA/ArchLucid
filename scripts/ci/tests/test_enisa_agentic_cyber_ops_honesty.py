"""Guard ENISA agentic cyber ops pin and honesty (rank #6 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/enisa-agentic-cyber-ops-seven-phase-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md"

FALSE_ENISA_CLAIM_RE = re.compile(
    r"\bENISA[\s-]+(?:aligned|certified|certification|compliant|conform)\b",
    re.IGNORECASE,
)
EXPECTED_PHASE_IDS = ("01", "02", "03", "04", "05", "06", "07")


class EnisaAgenticCyberOpsHonestyTests(unittest.TestCase):
    def test_phase_pin_lists_seven_enisa_roadmap_steps(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        phases = document.get("phases")
        self.assertIsInstance(phases, list)
        self.assertEqual(len(phases), 7)
        self.assertEqual(tuple(item["id"] for item in phases), EXPECTED_PHASE_IDS)

    def test_response_and_crosswalk_exist_without_false_enisa_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        combined = RESPONSE_PLAN.read_text(encoding="utf-8") + CROSSWALK.read_text(encoding="utf-8")
        self.assertIsNone(FALSE_ENISA_CLAIM_RE.search(combined))
        self.assertIn("FND-185", CROSSWALK.read_text(encoding="utf-8"))
        self.assertIn("does not", RESPONSE_PLAN.read_text(encoding="utf-8").lower())


if __name__ == "__main__":
    unittest.main()