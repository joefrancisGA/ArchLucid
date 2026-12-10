#!/usr/bin/env python3
"""Smoke: FND-157/168/170/172 bounded engineering closeout."""

from __future__ import annotations

import json
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND157_168_170_172_ENGINEERING_CLOSEOUT.md"
FND148_PLAN = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd170-fnd148-review-plan.json"
FND148_RECEIPT = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd170-fnd148-review-receipt.json"
GOLDEN_REVIEW = ROOT / "scripts" / "ci" / "review_golden_cohort_baseline_change.py"
TOPOLOGY_TESTS = (
    ROOT
    / "ArchLucid.Decisioning.Tests"
    / "Topology"
    / "TopologyAnalyzerMergeMetamorphicTests.cs"
)
FND157_PLANNER = (
    ROOT
    / "ArchLucid.Application"
    / "InfraEvidence"
    / "SecureNowArchitect"
    / "EvidenceAcquisitionCandidatePlanner.cs"
)


class Fnd157168170172GovernanceCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_artifacts_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("FND-157", text)
        self.assertIn("FND-170", text)
        self.assertTrue(GOLDEN_REVIEW.is_file())
        self.assertTrue(TOPOLOGY_TESTS.is_file())
        self.assertIn("compute-without-network-anchor", TOPOLOGY_TESTS.read_text(encoding="utf-8"))
        self.assertTrue(FND157_PLANNER.is_file())
        self.assertTrue(FND148_PLAN.is_file())
        self.assertTrue(FND148_RECEIPT.is_file())
        receipt = json.loads(FND148_RECEIPT.read_text(encoding="utf-8"))
        plan = json.loads(FND148_PLAN.read_text(encoding="utf-8"))
        self.assertEqual("verified", receipt.get("status"))
        self.assertEqual(plan.get("revision"), receipt.get("revision"))

    def test_fnd170_fnd148_reconcile_unittest_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "-m", "unittest", "test_fnd170_fnd148_verification_receipt_reconcile", "-v"],
            cwd=str(ROOT / "scripts" / "assurance"),
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(0, result.returncode, msg=result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()