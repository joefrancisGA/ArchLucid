#!/usr/bin/env python3
"""FND-162 ArchLucid product receipt producer (C# scheduler + admission)."""

from __future__ import annotations

import json
import os
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_adaptive_investigation as suite
import verify_incremental_equivalence as rules

SUITE = ROOT / "tests/assurance/fnd162/investigation-worlds.json"
PIN = "de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9"
PROJECT = ROOT / "scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj"


def revision() -> str:
    return subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()


def build_project() -> None:
    subprocess.run(
        ["dotnet", "build", str(PROJECT), "-c", "Release", "-v", "q"],
        cwd=ROOT,
        check=True,
    )


def produce_receipt(product: str, rev: str) -> dict:
    build_project()
    env = {**os.environ, "FND162_SUITE": str(SUITE)}
    request = subprocess.check_output(
        [
            sys.executable,
            str(ROOT / "scripts/assurance/evaluate_adaptive_investigation.py"),
            "--suite",
            str(SUITE),
            "--suite-sha256",
            PIN,
            "--release-sha",
            rev,
            "request",
            "--product",
            product,
        ],
        cwd=ROOT,
        text=True,
    )
    completed = subprocess.run(
        ["dotnet", "run", "-c", "Release", "--no-build", "--project", str(PROJECT), "--", "--product-receipt", product],
        cwd=ROOT,
        env=env,
        input=request,
        capture_output=True,
        text=True,
        check=True,
    )
    return json.loads(completed.stdout)


class Fnd162CsharpProductReceiptTests(unittest.TestCase):
    def test_archlucid_and_securenow_receipts_match_reviewed_oracle(self) -> None:
        rev = revision()
        receipts = [(produce_receipt(product, rev), product) for product in sorted(suite.wire.PRODUCTS)]
        digest_pairs = [(doc, rules.digest(doc)) for doc, _ in receipts]
        result = suite.compare(suite.wire.read(SUITE), PIN, rev, digest_pairs)
        self.assertEqual("pass", result["status"])
        for product_worlds in result["products"].values():
            for row in product_worlds.values():
                self.assertTrue(row["match"])


if __name__ == "__main__":
    unittest.main()