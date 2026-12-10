"""Smoke checks for FND-199 closeout artifacts."""
from __future__ import annotations

import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND199_ENGINEERING_CLOSEOUT.md"
WORKFLOW = ROOT / ".github/workflows" / "fnd199-hosting-mode-terraform-leaves.yml"
CI_CHECK = ROOT / "scripts/ci/check_fnd199_hosting_mode_terraform_leaves.sh"
ACTIVE = ROOT / "docs/ACTIVE_TECHNICAL_BACKLOG.md"


class Fnd199EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_ci_artifacts_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(CI_CHECK.is_file())

    def test_active_backlog_has_no_fnd199_table_row(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertNotIn("| FND-199 |", text)


if __name__ == "__main__":
    unittest.main()