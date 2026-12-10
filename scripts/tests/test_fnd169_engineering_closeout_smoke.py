#!/usr/bin/env python3
"""Smoke: FND-169 engineering closeout and ACTIVE backlog hygiene."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND169_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
MUTATION_DOC = ROOT / "docs/library/MUTATION_TESTING_STRYKER.md"
STRYKER_PR = ROOT / ".github/workflows/stryker-pr.yml"


class Fnd169EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_mutation_doc_ten_targets(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        closeout = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering complete", closeout)
        self.assertIn("tg-aud-07", closeout)

        mutation = MUTATION_DOC.read_text(encoding="utf-8")
        self.assertIn("ApplicationGraphMergeProperties", mutation)
        self.assertRegex(mutation, r"all \*\*ten\*\* matrix targets")
        self.assertNotRegex(mutation, r"all \*\*nine\*\* matrix targets")

    def test_stryker_pr_manual_input_contract(self) -> None:
        workflow = STRYKER_PR.read_text(encoding="utf-8")

        # Contract: workflow is manually triggered and accepts two SHAs as inputs,
        # and the workflow consumes those inputs via github.event.inputs.*.
        self.assertRegex(workflow, r"(?m)^\s*on:\s*$")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n(?:\s+.+\n)*?\s*base_sha:\s*\n")
        self.assertRegex(workflow, r"(?ms)^\s*on:\s*\n\s*workflow_dispatch:\s*\n(?:\s+.+\n)*?\s*inputs:\s*\n(?:\s+.+\n)*?\s*head_sha:\s*\n")

        self.assertRegex(workflow, r"\$\{\{\s*github\.event\.inputs\.base_sha\s*\}\}")
        self.assertRegex(workflow, r"\$\{\{\s*github\.event\.inputs\.head_sha\s*\}\}")

    def test_active_backlog_has_no_fnd169_table_row(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-169 for delivered engineering scope", text)
        row = re.search(r"^\s*\|\|\s*FND-169\s*\|", text, re.MULTILINE)
        self.assertIsNone(row, msg="FND-169 must not remain in the ACTIVE table after closeout")


if __name__ == "__main__":
    unittest.main()