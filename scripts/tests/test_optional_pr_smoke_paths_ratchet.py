#!/usr/bin/env python3
"""pr-optional-agent-slices-smoke.yml paths must cover every Python test invoked by PR smoke runner."""

import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PR_SMOKE = REPO / "scripts/ci/run_optional_agent_slices_pr_smoke.sh"
WORKFLOW = REPO / ".github/workflows/pr-optional-agent-slices-smoke.yml"


def script_path_covered(script_path: str, workflow_text: str) -> bool:
    if script_path in workflow_text:
        return True

    if script_path.startswith("scripts/tests/test_") and "scripts/tests/test_*.py" in workflow_text:
        return True

    return False


class OptionalPrSmokePathsRatchetTests(unittest.TestCase):
    def test_each_pr_smoke_python_test_has_workflow_path_trigger(self) -> None:
        smoke = PR_SMOKE.read_text(encoding="utf-8")
        workflow = WORKFLOW.read_text(encoding="utf-8")

        scripts = re.findall(r"python3 ((?:scripts/tests|scripts/ci/tests)/\S+\.py)", smoke)
        self.assertGreater(len(scripts), 0)

        missing = sorted(
            {path for path in scripts if not script_path_covered(path, workflow)},
        )
        self.assertEqual(missing, [], msg=f"Add workflow paths for: {missing}")


if __name__ == "__main__":
    unittest.main()