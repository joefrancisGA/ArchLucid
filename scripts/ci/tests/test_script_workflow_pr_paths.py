"""Unit tests for script_workflow_pr_paths inference."""

from __future__ import annotations

import importlib.util
import sys
import unittest
from pathlib import Path

_REPO = Path(__file__).resolve().parents[3]
_CI = _REPO / "scripts" / "ci"


def _load():
    script = _CI / "script_workflow_pr_paths.py"
    spec = importlib.util.spec_from_file_location("script_workflow_pr_paths", script)

    if spec is None or spec.loader is None:
        raise RuntimeError("Cannot load script_workflow_pr_paths.py")

    sys.path.insert(0, str(_CI))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)

    return mod


PATHS = _load()


class ScriptWorkflowPrPathsTests(unittest.TestCase):
    def test_fnd004_includes_guarded_cs_files(self) -> None:
        workflow = _REPO / ".github/workflows/fnd004-experimental-isolation.yml"
        inferred = PATHS.infer_pull_request_paths(workflow)

        self.assertIn("ArchLucid.Core/Configuration/ExperimentalCapabilityGate.cs", inferred)
        self.assertIn(
            "ArchLucid.Host.Core/Authority/FeatureManagementAuthorityPipelineModeResolver.cs",
            inferred,
        )

    def test_eligible_workflows_empty_after_path_filters_applied(self) -> None:
        pending = PATHS.eligible_workflows()

        self.assertEqual(
            pending,
            {},
            "fnd*.yml must not be pull_request workflows, so the path-filter writer stays idle: "
            + ", ".join(sorted(pending.keys())),
        )

    def test_workflow_has_pr_paths_detects_existing_block(self) -> None:
        text = "on:\n  pull_request:\n    paths:\n      - \"schemas/**\"\n"

        self.assertTrue(PATHS.workflow_has_pr_paths(text))
        self.assertFalse(PATHS.workflow_has_pr_paths("on:\n  workflow_dispatch:\n"))

    def test_ci_force_prefixes_present(self) -> None:
        workflow = _REPO / ".github/workflows/fnd002-contract-compatibility.yml"
        inferred = PATHS.infer_pull_request_paths(workflow)

        self.assertIn("scripts/ci/**", inferred)


if __name__ == "__main__":
    unittest.main()