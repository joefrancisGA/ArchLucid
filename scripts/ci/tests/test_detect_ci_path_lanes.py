"""Tests for CI path-lane classification."""

from __future__ import annotations

import importlib.util
import re
import sys
import tempfile
import unittest
from pathlib import Path

_REPO = Path(__file__).resolve().parents[3]
_CI = _REPO / "scripts" / "ci"


def _load(module_name: str, script_name: str):
    script = _CI / script_name
    spec = importlib.util.spec_from_file_location(module_name, script)

    if spec is None or spec.loader is None:
        raise RuntimeError(f"Cannot load {script_name}")

    sys.path.insert(0, str(_CI))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)

    return mod


DETECT = _load("detect_ci_path_lanes", "detect_ci_path_lanes.py")


class DetectCiPathLanesTests(unittest.TestCase):
    def test_docs_only_skips_all_expensive_lanes(self) -> None:
        lanes = DETECT.classify_paths(["docs/library/FOO.md", "README.md"])

        self.assertFalse(lanes["run_openapi"])
        self.assertFalse(lanes["run_dotnet"])
        self.assertFalse(lanes["run_terraform"])
        self.assertFalse(lanes["run_infra_diagrams_layout"])
        self.assertFalse(lanes["run_fnd167_reconciliation"])
        self.assertFalse(lanes["run_fnd195_registry"])
        self.assertFalse(lanes["run_fnd199_hosting_leaves"])
        self.assertFalse(lanes["force_all"])

    def test_ui_component_only_skips_dotnet_and_openapi(self) -> None:
        lanes = DETECT.classify_paths(
            ["archlucid-ui/src/components/operator-home/RunsDashboardRecentTab.tsx"]
        )

        self.assertFalse(lanes["run_openapi"])
        self.assertFalse(lanes["run_dotnet"])
        self.assertFalse(lanes["run_terraform"])
        self.assertFalse(lanes["run_infra_diagrams_layout"])

    def test_api_types_generated_triggers_openapi(self) -> None:
        lanes = DETECT.classify_paths(["archlucid-ui/src/lib/api-types.generated.ts"])

        self.assertTrue(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])

    def test_api_types_split_modules_trigger_openapi(self) -> None:
        lanes = DETECT.classify_paths(["archlucid-ui/src/lib/api-types/paths.generated.ts"])

        self.assertTrue(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])

    def test_core_change_triggers_openapi_and_dotnet(self) -> None:
        lanes = DETECT.classify_paths(["ArchLucid.Core/Configuration/Foo.cs"])

        self.assertTrue(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])
        self.assertFalse(lanes["run_terraform"])
        self.assertFalse(lanes["run_infra_diagrams_layout"])

    def test_cli_only_triggers_dotnet_not_openapi(self) -> None:
        lanes = DETECT.classify_paths(["ArchLucid.Cli/Program.cs"])

        self.assertFalse(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])
        self.assertFalse(lanes["run_terraform"])

    def test_infra_only_triggers_terraform(self) -> None:
        lanes = DETECT.classify_paths(["infra/terraform/main.tf"])

        self.assertFalse(lanes["run_openapi"])
        self.assertFalse(lanes["run_dotnet"])
        self.assertTrue(lanes["run_terraform"])

    def test_fnd167_reconcile_paths_trigger_lane(self) -> None:
        # Dedicated-lane exact files under scripts/ci/ must not widen force_all.
        lanes = DETECT.classify_paths(["scripts/ci/reconcile_test_scope.py"])

        self.assertTrue(lanes["run_fnd167_reconciliation"])
        self.assertFalse(lanes["run_fnd195_registry"])
        self.assertFalse(lanes["force_all"])

    def test_fnd195_registry_paths_trigger_lane(self) -> None:
        lanes = DETECT.classify_paths(
            ["docs/architecture/data/replaceable-unit-registry.v1.json"]
        )

        self.assertTrue(lanes["run_fnd195_registry"])
        self.assertFalse(lanes["run_fnd167_reconciliation"])

    def test_fnd199_hosting_leaves_paths_trigger_lane(self) -> None:
        lanes = DETECT.classify_paths(["ArchLucid.Core/Hosting/SecureNowHostingModes.cs"])

        self.assertTrue(lanes["run_fnd199_hosting_leaves"])

    def test_fnd240_platform_ai_paths_trigger_lane(self) -> None:
        lanes = DETECT.classify_paths(
            ["docs/security/PLATFORM_LLM_THREAT_SELF_ASSESSMENT.md"]
        )

        self.assertTrue(lanes["run_fnd240_platform_ai_hardening"])
        self.assertFalse(lanes["force_all"])

    def test_fnd240_smoke_under_scripts_ci_does_not_force_all(self) -> None:
        lanes = DETECT.classify_paths(
            ["scripts/tests/test_fnd238_platform_llm_threat_self_assessment_smoke.py"]
        )

        self.assertTrue(lanes["run_fnd240_platform_ai_hardening"])
        self.assertFalse(lanes["force_all"])

    def test_workflow_change_forces_all_lanes(self) -> None:
        lanes = DETECT.classify_paths([".github/workflows/ci.yml"])

        self.assertTrue(lanes["force_all"])
        self.assertTrue(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])
        self.assertTrue(lanes["run_terraform"])
        self.assertTrue(lanes["run_infra_diagrams_layout"])

    def test_full_ci_dispatch_only_and_branch_scoped_concurrency(self) -> None:
        """Only new PR revisions may cancel an active run of this workflow."""
        workflow = (_REPO / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
        events = workflow.split("\non:\n", 1)[1].split("\nconcurrency:\n", 1)[0]
        self.assertNotRegex(events, r"(?m)^  push:")
        self.assertIn("  pull_request:", events)
        self.assertIn("  merge_group:", events)
        self.assertIn("  workflow_dispatch:", events)
        concurrency = workflow.split("\nconcurrency:\n", 1)[1].split("\n\n", 1)[0]
        self.assertIn("github.event.pull_request.number || github.ref", concurrency)
        self.assertIn("startsWith(github.ref, 'refs/heads/RC')", concurrency)
        self.assertIn("rc-dispatch-", concurrency)
        self.assertIn("cancel-in-progress: ${{ github.event_name == 'pull_request' }}", concurrency)

    def test_full_ci_dispatch_rejects_non_numbered_rc_refs_before_build(self) -> None:
        workflow = (_REPO / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
        guard = workflow.split("\n  validate-full-ci-dispatch:\n", 1)[1].split("\n  gitleaks:\n", 1)[0]
        self.assertIn("if: github.event_name == 'workflow_dispatch'", guard)
        self.assertIn('if [[ ! "$GITHUB_REF" =~ ^refs/heads/(RC[0-9]+|master|main)$ ]]; then', guard)
        self.assertIn("exit 1", guard)
        for job in ("gitleaks", "ci-path-lanes", "dotnet-fast-core"):
            with self.subTest(job=job):
                block = workflow.split(f"\n  {job}:\n", 1)[1]
                block = re.split(r"\n  [a-z][a-z0-9-]*:\s*\n", block, maxsplit=1)[0]
                self.assertRegex(block, r"needs: validate-full-ci-dispatch|\n      - validate-full-ci-dispatch")
                self.assertIn("needs.validate-full-ci-dispatch.result == 'success'", block)

    def test_rc_dispatch_pre_corset_guards_are_blocking(self) -> None:
        workflow = (_REPO / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
        guard_section = workflow.split("\n  guards-pre-corset:\n", 1)[1].split("\n  dotnet-fast-core-build:\n", 1)[0]
        self.assertIn("!startsWith(github.ref, 'refs/heads/RC')", guard_section)

    def test_initial_rc_push_uses_first_parent_diff_for_guards(self) -> None:
        """An all-zero before SHA on the first branch push must never disable diff guards."""
        workflow = (_REPO / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
        self.assertIn('if [[ "$BEFORE_SHA" =~ ^0+$ ]]; then', workflow)
        self.assertIn('git rev-parse --verify "${AFTER_SHA}^1"', workflow)
        self.assertIn('BEFORE_SHA="$(git rev-parse "${AFTER_SHA}^1")"', workflow)

    def test_empty_diff_fail_open(self) -> None:
        lanes = DETECT.classify_paths([])

        self.assertTrue(lanes["run_openapi"])
        self.assertTrue(lanes["run_dotnet"])
        self.assertTrue(lanes["run_terraform"])
        self.assertTrue(lanes["run_infra_diagrams_layout"])
        self.assertEqual(lanes["reason"], "empty_or_unknown_diff_fail_open")

    def test_merge_group_forces_all_lanes(self) -> None:
        payload = DETECT.detect_ci_path_lanes(
            base_ref="origin/master",
            event_name="merge_group",
            root=_REPO,
        )

        self.assertTrue(payload["run_openapi"])
        self.assertTrue(payload["run_dotnet"])
        self.assertTrue(payload["run_terraform"])
        self.assertTrue(payload["run_infra_diagrams_layout"])
        self.assertEqual(payload["reason"], "merge_group_semantic_conflict_guard")

    def test_non_pull_request_forces_all_lanes(self) -> None:
        payload = DETECT.detect_ci_path_lanes(
            base_ref="origin/master",
            event_name="workflow_dispatch",
            root=_REPO,
        )

        self.assertTrue(payload["run_openapi"])
        self.assertTrue(payload["run_dotnet"])
        self.assertTrue(payload["run_terraform"])
        self.assertTrue(payload["run_infra_diagrams_layout"])
        self.assertEqual(payload["reason"], "non_pull_request_full_lanes")

    def test_write_github_output_flags(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "github_output"
            DETECT.write_github_output(
                {
                    "run_openapi": True,
                    "run_dotnet": False,
                    "run_terraform": True,
                    "run_infra_diagrams_layout": False,
                    "run_fnd240_platform_ai_hardening": True,
                    "force_all": False,
                    "reason": "path_lanes",
                },
                out,
            )
            text = out.read_text(encoding="utf-8")

        self.assertIn("run_openapi=true", text)
        self.assertIn("run_dotnet=false", text)
        self.assertIn("run_terraform=true", text)
        self.assertIn("run_infra_diagrams_layout=false", text)
        self.assertIn("run_fnd240_platform_ai_hardening=true", text)
        self.assertIn("reason=path_lanes", text)

    def test_viewer_or_packer_paths_trigger_infra_diagrams_layout_lane(self) -> None:
        lanes = DETECT.classify_paths(
            ["archlucid-ui/src/components/architecture/ArchitectureDiagramViewer.tsx"]
        )

        self.assertTrue(lanes["run_infra_diagrams_layout"])
        self.assertFalse(lanes["run_dotnet"])

    def test_layout_spec_triggers_infra_diagrams_layout_lane(self) -> None:
        lanes = DETECT.classify_paths(["archlucid-ui/e2e/infra-diagrams-layout.mock.spec.ts"])

        self.assertTrue(lanes["run_infra_diagrams_layout"])
        self.assertFalse(lanes["run_dotnet"])

    def test_normalize_git_path_uses_forward_slashes(self) -> None:
        self.assertEqual(
            DETECT.normalize_git_path("ArchLucid.Core\\Foo.cs"),
            "ArchLucid.Core/Foo.cs",
        )


if __name__ == "__main__":
    unittest.main()
