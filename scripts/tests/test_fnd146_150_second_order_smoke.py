#!/usr/bin/env python3
"""Smoke: FND-146..150 operational second-order closeout and candidate receipt."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND146_FND150_ENGINEERING_CLOSEOUT.md"
RECEIPT = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd146-149-engineering-receipt.json"
MOUNTED_PLAN = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd146-150-mounted-review-plan.json"
MOUNTED_RECEIPT = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd146-150-mounted-review-receipt.json"
GATE = ROOT / "ArchLucid.Application" / "InfraEvidence" / "OperationalImpact" / "SecondOrderRemediationSafetyGate.cs"
DELTA = ROOT / "ArchLucid.Application" / "InfraEvidence" / "OperationalImpact" / "CounterfactualOperationalDelta.cs"


class Fnd146150SecondOrderSmokeTests(unittest.TestCase):
    def test_closeout_and_receipt_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        text = CLOSEOUT.read_text(encoding="utf-8")
        self.assertIn("FND-146", text)
        self.assertIn("SecondOrderRemediationSafetyGate", text)
        self.assertTrue(RECEIPT.is_file())
        payload = json.loads(RECEIPT.read_text(encoding="utf-8"))
        self.assertEqual("verified", payload.get("status"))
        self.assertGreaterEqual(len(payload.get("checks", [])), 4)
        self.assertTrue(MOUNTED_PLAN.is_file())
        plan = json.loads(MOUNTED_PLAN.read_text(encoding="utf-8"))
        self.assertGreaterEqual(len(plan.get("consumers", [])), 2)
        self.assertTrue(MOUNTED_RECEIPT.is_file())
        receipt = json.loads(MOUNTED_RECEIPT.read_text(encoding="utf-8"))
        self.assertEqual("verified", receipt.get("status"))
        self.assertEqual(plan.get("revision"), receipt.get("revision"))

    def test_mounted_trx_reconciles_against_committed_plan(self) -> None:
        import subprocess
        import sys

        result = subprocess.run(
            [
                sys.executable,
                "-m",
                "unittest",
                "test_fnd146_150_mounted_receipt_reconcile.Fnd146150MountedReceiptReconcileTests.test_committed_trx_reconciles_to_verified_receipt",
            ],
            cwd=str(ROOT / "scripts" / "assurance"),
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(0, result.returncode, msg=result.stdout + result.stderr)

    def test_public_gate_and_delta_sources_exist(self) -> None:
        self.assertTrue(GATE.is_file())
        self.assertIn("public static class SecondOrderRemediationSafetyGate", GATE.read_text(encoding="utf-8"))
        self.assertTrue(DELTA.is_file())
        self.assertIn("public static class CounterfactualOperationalDelta", DELTA.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()