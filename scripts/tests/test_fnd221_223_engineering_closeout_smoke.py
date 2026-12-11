"""Smoke links for FND-221–223 engineering closeout."""
from __future__ import annotations

import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class Fnd221223EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_guard_script_passes(self) -> None:
        proc = subprocess.run(
            ["python3", "scripts/ci/check_fnd221_223_operator_decision_followups.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, proc.returncode, proc.stderr or proc.stdout)

    def test_closeout_lists_composer(self) -> None:
        text = (ROOT / "docs/assurance/FND221_223_ENGINEERING_CLOSEOUT.md").read_text(encoding="utf-8")
        self.assertIn("SecureNowOperatorDecisionFollowUpComposer", text)


if __name__ == "__main__":
    unittest.main()