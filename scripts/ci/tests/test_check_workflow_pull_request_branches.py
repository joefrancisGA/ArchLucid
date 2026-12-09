"""Unit tests for check_workflow_pull_request_branches.py."""

from __future__ import annotations

import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

_CI_ROOT = Path(__file__).resolve().parents[1]
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

import check_workflow_pull_request_branches as sut

REPO_ROOT = Path(__file__).resolve().parents[3]


class TestCheckWorkflowPullRequestBranches(unittest.TestCase):
    def test_repo_workflows_pass(self) -> None:
        result = subprocess.run(
            [sys.executable, str(REPO_ROOT / "scripts/ci/check_workflow_pull_request_branches.py")],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(result.returncode, 0, msg=result.stdout + result.stderr)

    def test_flags_stale_architecture_branch(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            root = Path(temporary_directory)
            workflow = root / ".github/workflows/sample.yml"
            workflow.parent.mkdir(parents=True)
            workflow.write_text(
                "name: sample\non:\n  pull_request:\n    branches: [master, architecture/foo]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertTrue(any("architecture/foo" in error for error in errors))

    def test_requires_trunk_on_pull_request(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            root = Path(temporary_directory)
            workflow = root / ".github/workflows/sample.yml"
            workflow.parent.mkdir(parents=True)
            workflow.write_text(
                "name: sample\non:\n  pull_request:\n    branches: [RC49]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertTrue(any("must include main" in error for error in errors))
            self.assertTrue(any("RC49" in error for error in errors))

    def test_only_ci_yml_may_register_pull_request(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            root = Path(temporary_directory)
            workflow = root / ".github/workflows/sample.yml"
            workflow.parent.mkdir(parents=True)
            workflow.write_text(
                "name: sample\non:\n  pull_request:\n    branches: [master]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertTrue(any("belong only in .github/workflows/ci.yml" in error for error in errors))

    def test_ci_yml_keeps_pull_request_and_merge_group(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            workflow = Path(temporary_directory) / "ci.yml"
            workflow.write_text(
                "name: CI\non:\n  pull_request:\n    branches: [main, master]\n  merge_group:\n    branches: [main, master]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertEqual(errors, [])

    def test_unlisted_push_is_rejected(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            workflow = Path(temporary_directory) / "proof.yml"
            workflow.write_text(
                "name: proof\non:\n  push:\n    branches: [master]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertTrue(any("push belongs only" in error for error in errors))

    def test_push_corset_is_allowed(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            workflow = Path(temporary_directory) / "ui-typecheck-on-push.yml"
            workflow.write_text(
                "name: corset\non:\n  push:\n    branches: [master]\n",
                encoding="utf-8",
            )
            errors: list[str] = []
            sut.check_workflow_file(workflow, errors)
            self.assertEqual(errors, [])


if __name__ == "__main__":
    unittest.main()