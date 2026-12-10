#!/usr/bin/env python3
"""Reconcile pinned FND-170 / FND-148 component TRX evidence."""

from __future__ import annotations

import json
import unittest
from pathlib import Path

from reconcile_verification_receipt import reconcile, read_checked_artifact

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd170-fnd148-evidence"
PLAN = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd170-fnd148-review-plan.json"
ARTIFACTS = EVIDENCE / "artifacts.json"
RECEIPT = ROOT / "scripts" / "assurance" / "regression-evidence" / "fnd170-fnd148-review-receipt.json"


class Fnd170Fnd148ReceiptReconcileTests(unittest.TestCase):
    def test_committed_trx_reconciles_to_verified_receipt(self) -> None:
        plan = json.loads(PLAN.read_text(encoding="utf-8"))
        artifacts = json.loads(ARTIFACTS.read_text(encoding="utf-8"))
        committed = json.loads(RECEIPT.read_text(encoding="utf-8"))

        def load(relative_path: str, digest: str) -> bytes:
            return read_checked_artifact((EVIDENCE / relative_path).resolve(), digest)

        receipt = reconcile(plan, artifacts, load)
        self.assertEqual("verified", receipt["status"])
        self.assertEqual(committed["revision"], receipt["revision"])


if __name__ == "__main__":
    unittest.main()