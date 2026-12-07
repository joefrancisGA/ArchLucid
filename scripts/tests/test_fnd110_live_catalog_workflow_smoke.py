#!/usr/bin/env python3
"""FND-110: live supersession catalog workflow references template + proof doc."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/fnd110-live-supersession-catalog.yml"
TEMPLATE = "scripts/assurance/print_fnd110_live_supersession_proof_template.py"
PROOF_DOC = "docs/assurance/FND110_LIVE_SUPERSESSION_PROOF.md"
MANUAL_SLICE = "fnd-110-live-supersession-disposable-sql"


class Fnd110LiveCatalogWorkflowSmokeTests(unittest.TestCase):
    def test_workflow_dispatch_catalog_points_at_template_and_docs(self) -> None:
        text = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("workflow_dispatch", text)
        self.assertIn(TEMPLATE, text)
        self.assertIn(PROOF_DOC, text)
        self.assertIn(MANUAL_SLICE, text)
        self.assertTrue((REPO / TEMPLATE).is_file())
        self.assertTrue((REPO / PROOF_DOC).is_file())


if __name__ == "__main__":
    unittest.main()