#!/usr/bin/env python3
"""FND-122: operational-plan PR workflow paths cover assurance JSON artifacts."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/pr-operational-plan-review.yml"
OFFLINE_SLICE = REPO / "docs/assurance/FND122_OFFLINE_SLICE.md"
FND122_DIR = REPO / "tests/assurance/fnd122"


class Fnd122OperationalPlanWorkflowPathsRatchetTests(unittest.TestCase):
    def test_workflow_glob_covers_fnd122_json_oracles(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("tests/assurance/fnd122/**", workflow)

        json_files = sorted(FND122_DIR.glob("*.json"))
        self.assertGreater(len(json_files), 0)

        slice_doc = OFFLINE_SLICE.read_text(encoding="utf-8")
        for json_path in json_files:
            self.assertIn(json_path.name, slice_doc, msg=f"FND122_OFFLINE_SLICE.md missing {json_path.name}")


if __name__ == "__main__":
    unittest.main()