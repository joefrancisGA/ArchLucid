#!/usr/bin/env python3
"""FND-116: SQL_PAIRING.md rows must reference existing harness types and tests."""

import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PAIRING = REPO / "tests/assurance/fnd116/SQL_PAIRING.md"
FOCUSED_SQL_CASES = REPO / "scripts/ci/focused-api-sql-cases.txt"
FND086_DOC = REPO / "docs/assurance/FND086_INCREMENTAL_EQUIVALENCE.md"


class Fnd116SqlPairingDocTests(unittest.TestCase):
    def test_pairing_doc_references_existing_sql_and_json_harnesses(self) -> None:
        text = PAIRING.read_text(encoding="utf-8")

        for harness in re.findall(r"`(Fnd116[A-Za-z0-9]+)`", text):
            matches = list(REPO.rglob(f"{harness}.cs"))
            self.assertTrue(matches, msg=f"Missing harness source for {harness}")

        for test_name in re.findall(r"`(Fnd116[A-Za-z0-9]+Tests\.[A-Za-z0-9_]+)`", text):
            class_name = test_name.split(".", 1)[0]
            matches = list(REPO.rglob(f"{class_name}.cs"))
            self.assertTrue(matches, msg=f"Missing SQL test class {class_name}")

        self.assertTrue(FOCUSED_SQL_CASES.is_file())
        focused = FOCUSED_SQL_CASES.read_text(encoding="utf-8")
        self.assertIn("Fnd116StorageConflictSqlIntegrationTests", focused)
        self.assertIn(
            "PreSealFindingConflictSqlIntegrationTests.Approved_run_reuses_original_sql_queue_input_and_seals_only_without_other_blockers",
            focused,
        )

    def test_fnd086_pilot_doc_crosslinks_pairing_and_focused_sql(self) -> None:
        text = FND086_DOC.read_text(encoding="utf-8")
        self.assertIn("tests/assurance/fnd116/SQL_PAIRING.md", text)
        self.assertIn("pr-focused-api-sql", text)

    def test_commit_output_row_names_application_harness_method(self) -> None:
        text = PAIRING.read_text(encoding="utf-8")
        focused = FOCUSED_SQL_CASES.read_text(encoding="utf-8")
        self.assertIn("commit-output-integrity-conflict-gate", text)
        self.assertIn("Direct_commit_cannot_skip_the_conflict_hold_with_optional_quality_gate_disabled", text)
        self.assertIn("PreSealFindingConflictSqlIntegrationTests", text)
        self.assertIn("Fnd116CommitOutputIntegritySqlIntegrationTests", text)
        self.assertIn("Fnd116CommitOutputIntegritySqlIntegrationTests", focused)
        self.assertIn(
            "Fnd116CommitOutputIntegritySqlIntegrationTests.Commit_blocking_merge_engine_failure_maps_evidence_conflict_on_finalize",
            focused,
        )


if __name__ == "__main__":
    unittest.main()