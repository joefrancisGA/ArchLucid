#!/usr/bin/env python3
"""FND-115: PR Playwright matrix greps appear in the manual assurance catalog."""

import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/pr-fnd115-architecture-hub-contradiction.yml"
CATALOG = REPO / ".github/workflows/fnd-assurance-manual-slice-catalog.yml"


class Fnd115PlaywrightMatrixCatalogRatchetTests(unittest.TestCase):
    def test_every_pr_matrix_tag_is_documented_in_manual_catalog(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        catalog = CATALOG.read_text(encoding="utf-8")

        matrix_tags = set(re.findall(r'grep: "(@fnd115-[^"]+)"', workflow))
        catalog_tags = set(
            re.findall(
                r"run_fnd115_workbench_contradiction_e2e\.sh '(@fnd115-[^']+)'",
                catalog,
            ),
        )

        self.assertGreater(len(matrix_tags), 0)
        missing = sorted(matrix_tags - catalog_tags)
        self.assertEqual(missing, [], msg=f"Manual catalog missing Playwright tags: {missing}")


if __name__ == "__main__":
    unittest.main()