#!/usr/bin/env python3
"""FND-115: --list-tags output matches PR Playwright matrix greps."""

import re
import subprocess
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/pr-fnd115-architecture-hub-contradiction.yml"
SCRIPT = REPO / "scripts/ci/run_fnd115_workbench_contradiction_e2e.sh"


class Fnd115ListTagsRatchetTests(unittest.TestCase):
    def test_list_tags_matches_workflow_matrix(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        matrix_tags = set(re.findall(r'grep: "(@fnd115-[^"]+)"', workflow))

        completed = subprocess.run(
            ["bash", str(SCRIPT), "--list-tags"],
            cwd=REPO,
            check=True,
            capture_output=True,
            text=True,
        )
        listed = {line.strip() for line in completed.stdout.splitlines() if line.strip().startswith("@fnd115-")}

        self.assertEqual(sorted(matrix_tags), sorted(listed))


if __name__ == "__main__":
    unittest.main()