#!/usr/bin/env python3
"""FND-086: assurance doc pins reference on-disk fixtures and FND-116 pairing."""

import json
import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
FND086_DOC = REPO / "docs/assurance/FND086_INCREMENTAL_EQUIVALENCE.md"
CONFLICT_CASES = REPO / "tests/assurance/fnd116/conflict-gate-cases.json"
PAIRING = REPO / "tests/assurance/fnd116/SQL_PAIRING.md"
RESTART_WORKFLOW = REPO / ".github/workflows/pr-securenow-restart-rehearsal.yml"
VERIFY_SCRIPT = REPO / "scripts/assurance/verify_incremental_equivalence.py"
NEW_PATH_CASE = REPO / "scripts/assurance/regression-evidence/fnd086-new-path.json"
CONTROL_CHANGE_CASE = REPO / "scripts/assurance/regression-evidence/fnd086-control-change-recompute.json"

PILOT_ORACLE_IDS = frozenset({
    "storage-resource-coverage-conflict",
    "sealed-historical-replay-conflict",
    "commit-output-integrity-conflict-gate",
})


class Fnd086AssuranceDocSmokeTests(unittest.TestCase):
    def test_doc_references_existing_artifacts(self) -> None:
        text = FND086_DOC.read_text(encoding="utf-8")

        self.assertTrue(CONFLICT_CASES.is_file())
        self.assertTrue(PAIRING.is_file())
        self.assertTrue(RESTART_WORKFLOW.is_file())
        self.assertTrue(VERIFY_SCRIPT.is_file())
        self.assertTrue(NEW_PATH_CASE.is_file())
        self.assertTrue(CONTROL_CHANGE_CASE.is_file())

        self.assertIn("conflict-gate-cases.json", text)
        self.assertIn("SQL_PAIRING.md", text)
        self.assertIn("pr-securenow-restart-rehearsal", text)
        self.assertIn("verify_incremental_equivalence.py", text)
        self.assertIn("fnd086-new-path.json", text)

    def test_pilot_section_oracle_ids_exist_in_json(self) -> None:
        document = json.loads(CONFLICT_CASES.read_text(encoding="utf-8"))
        case_ids = {row["id"] for row in document["cases"]}

        missing = PILOT_ORACLE_IDS - case_ids
        self.assertFalse(missing, msg=f"FND-086 pilot ids missing from JSON: {sorted(missing)}")

    def test_pairing_doc_commit_row_references_application_harness(self) -> None:
        text = PAIRING.read_text(encoding="utf-8")
        self.assertIn("commit-output-integrity-conflict-gate", text)
        self.assertIn("Fnd116CommitConflictGateTests", text)

        harness_path = REPO / "ArchLucid.Application.Tests/Runs/Orchestration/Fnd116CommitConflictGateTests.cs"
        self.assertTrue(harness_path.is_file())

    def test_fnd086_doc_lists_gops18_evidence_fields(self) -> None:
        text = FND086_DOC.read_text(encoding="utf-8")
        for token in (
            "EnableDependencyAwareAnalysisReuse",
            "G-OPS-18",
            "rolloutAuthorized",
            "Fnd116CrossProductConflictGateHarnessTests",
        ):
            self.assertIn(token, text)

        block = re.search(r"G-OPS-18 / FND-086 1d pilot evidence", text)
        self.assertIsNotNone(block)


if __name__ == "__main__":
    unittest.main()