"""Ratchet: master/main FND script workflows must declare pull_request path filters."""

from __future__ import annotations

import importlib.util
import sys
import unittest
from pathlib import Path

_REPO = Path(__file__).resolve().parents[2]
_CI = _REPO / "scripts" / "ci"


def _load_paths_module():
    script = _CI / "script_workflow_pr_paths.py"
    spec = importlib.util.spec_from_file_location("script_workflow_pr_paths", script)

    if spec is None or spec.loader is None:
        raise RuntimeError("Cannot load script_workflow_pr_paths.py")

    sys.path.insert(0, str(_CI))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)

    return mod


PATHS = _load_paths_module()


class ScriptWorkflowPullRequestPathsRatchet(unittest.TestCase):
    def test_no_eligible_master_main_script_workflows_without_paths(self) -> None:
        pending = PATHS.eligible_workflows()

        self.assertEqual(
            pending,
            {},
            "Add pull_request.paths (see scripts/ci/script_workflow_pr_paths.py --write): "
            + ", ".join(sorted(pending.keys())),
        )


if __name__ == "__main__":
    unittest.main()