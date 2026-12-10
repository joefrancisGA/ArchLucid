#!/usr/bin/env python3
"""Contract tests for FND-171 oracle registry ↔ Test Aspects ledger reconciliation."""

from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CI = ROOT / "scripts" / "ci"
SCRIPTS = ROOT / "scripts"
for entry in (str(CI), str(SCRIPTS)):
    if entry not in sys.path:
        sys.path.insert(0, entry)

import reconcile_oracle_traceability as sut  # noqa: E402


class OracleTraceabilityReconciliationTests(unittest.TestCase):
    def test_missing_ledger_path_reports_incomplete(self) -> None:
        manifest = {
            "schema_version": 1,
            "tests": [
                {
                    "product": "ArchLucid",
                    "path": "sample/OracleTests.cs",
                    "test": "Positive_case",
                    "classification": "independent",
                    "contract": "sample-contract",
                    "intent": "x",
                    "derivation": "y",
                    "cases": ["positive"],
                    "limitations": [],
                    "source": {
                        "kind": "worked-example",
                        "path": "docs/sample.md",
                        "sha256": "a" * 64,
                        "locator": "Example",
                    },
                }
            ],
        }
        ledger_rows = []
        with tempfile.TemporaryDirectory() as tmp:
            repo = Path(tmp)
            manifest_path = repo / "independent-oracles.json"
            ledger_path = repo / "ledger.jsonl"
            manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
            result = sut.verify(repo, "a" * 40, manifest_path, ledger_path)
        self.assertEqual("incomplete", result["status"])
        self.assertEqual(["sample/OracleTests.cs"], result["missing_ledger_paths"])

    def test_traceability_marker_satisfies_path(self) -> None:
        ledger = [
            {
                "path": "sample/OracleTests.cs",
                "verified": True,
                "review_track": "systematic",
                "review_notes": f"Prefix {sut.TRACEABILITY_MARKER} suffix",
            }
        ]
        self.assertTrue(sut.has_traceability_row(ledger, "sample/OracleTests.cs"))

    def test_build_review_notes_lists_contracts(self) -> None:
        notes = sut.build_review_notes(
            "p.cs",
            [{"test": "A", "contract": "c1", "classification": "independent"}],
        )
        self.assertIn(sut.TRACEABILITY_MARKER, notes)
        self.assertIn("independent-oracles.json", notes)
        self.assertIn("c1", notes)


if __name__ == "__main__":
    unittest.main()