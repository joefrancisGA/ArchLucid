#!/usr/bin/env python3
"""Smoke: print_fnd116_harness_evidence.py matches conflict-gate-cases.json length."""

import json
import subprocess
import unittest
from pathlib import Path


class PrintFnd116HarnessEvidenceTests(unittest.TestCase):
    def test_printed_case_count_matches_json_oracle(self) -> None:
        cases_path = Path("tests/assurance/fnd116/conflict-gate-cases.json")
        document = json.loads(cases_path.read_text(encoding="utf-8"))
        expected_count = len(document["cases"])

        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/print_fnd116_harness_evidence.py",
                "--cases",
                str(cases_path),
                "--workflow-sha",
                "test-sha",
            ],
            check=True,
            capture_output=True,
            text=True,
        )
        output = completed.stdout

        self.assertIn(f"Case count: {expected_count}", output)
        for case_row in document["cases"]:
            self.assertIn(case_row["id"], output)

    def test_missing_cases_file_exits_nonzero(self) -> None:
        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/print_fnd116_harness_evidence.py",
                "--cases",
                "tests/assurance/fnd116/does-not-exist.json",
            ],
            capture_output=True,
            text=True,
        )

        self.assertNotEqual(completed.returncode, 0)


if __name__ == "__main__":
    unittest.main()