#!/usr/bin/env python3
"""FND-116: pr-focused-api-sql runs storage + commit-output disposable cases together."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/pr-focused-api-sql.yml"
FOCUSED = REPO / "scripts/ci/focused-api-sql-cases.txt"

STORAGE_CASE = (
    "ArchLucid.Api.Tests.Fnd116StorageConflictSqlIntegrationTests."
    "Storage_capture_conflict_is_not_adjudicated_by_finding_merge_and_fresh_control_can_seal"
)
COMMIT_CASE = (
    "ArchLucid.Api.Tests.Fnd116CommitOutputIntegritySqlIntegrationTests."
    "Commit_blocking_merge_engine_failure_maps_evidence_conflict_on_finalize"
)


class Fnd116DisposableSqlPairingMetaSmokeTests(unittest.TestCase):
    def test_workflow_and_focused_cases_list_both_fnd116_sql_twins(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        focused = FOCUSED.read_text(encoding="utf-8")

        for case in (STORAGE_CASE, COMMIT_CASE):
            self.assertIn(case, workflow, msg=f"workflow missing disposable case {case}")
            self.assertIn(case, focused, msg=f"focused-api-sql-cases.txt missing {case}")

        self.assertIn("focused-api-sql-fnd116", workflow)


if __name__ == "__main__":
    unittest.main()