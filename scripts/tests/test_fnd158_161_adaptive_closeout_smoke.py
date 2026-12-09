#!/usr/bin/env python3
"""Smoke: FND-158..161 bounded engineering closeout."""

from __future__ import annotations

import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND158_FND161_ENGINEERING_CLOSEOUT.md"
SCHEDULER = ROOT / "ArchLucid.Application" / "InfraEvidence" / "SecureNowArchitect" / "EvidenceAcquisitionInvestigationScheduler.cs"
HONESTY = ROOT / "ArchLucid.Contracts" / "InfraEvidence" / "ExposureSeverityHonesty.cs"
ADEQUACY = ROOT / "ArchLucid.Contracts" / "InfraEvidence" / "AnalyticalRunAdequacy.cs"
BUDGET_ASSURANCE = ROOT / "scripts" / "assurance" / "fnd162-budget-reservation" / "BudgetReservationAssurance.csproj"
FND162_DOC = ROOT / "docs" / "assurance" / "FND162_ADAPTIVE_INVESTIGATION.md"


class Fnd158161AdaptiveCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_artifacts_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(SCHEDULER.is_file())
        self.assertTrue(HONESTY.is_file())
        self.assertTrue(ADEQUACY.is_file())
        self.assertTrue(BUDGET_ASSURANCE.is_file())
        self.assertTrue(FND162_DOC.is_file())

    def test_fnd162_evaluate_unittest_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "-m", "unittest", "discover", "-s", "scripts/ci/tests", "-p", "test_evaluate_adaptive_investigation.py", "-v"],
            cwd=str(ROOT),
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(0, result.returncode, msg=result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()