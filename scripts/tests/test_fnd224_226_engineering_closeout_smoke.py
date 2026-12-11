"""Smoke links for FND-224–FND-226 engineering closeout."""
from __future__ import annotations

import re
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
_ACTIVE = ROOT / "docs/ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\| (FND-\d+) \|", re.MULTILINE)


class Fnd224226EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_guard_script_passes(self) -> None:
        proc = subprocess.run(
            ["python3", "scripts/ci/check_fnd224_226_decision_workflows.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, proc.returncode, proc.stderr or proc.stdout)

    def test_closeout_lists_composer(self) -> None:
        text = (ROOT / "docs/assurance/FND224_226_ENGINEERING_CLOSEOUT.md").read_text(encoding="utf-8")
        self.assertIn("SecureNowOperatorDecisionFollowUpComposer", text)

    def test_active_backlog_has_no_fnd_224_through_226_rows(self) -> None:
        active = _ACTIVE.read_text(encoding="utf-8")
        table_ids = set(_ROW.findall(active))
        for row_id in ("FND-224", "FND-225", "FND-226"):
            self.assertNotIn(row_id, table_ids)


if __name__ == "__main__":
    unittest.main()