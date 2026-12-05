"""Prewarm script must cover every terraform-validate-public-stacks matrix root (+ private)."""

from __future__ import annotations

import os
import re
import subprocess
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
WORKFLOW = REPO_ROOT / ".github/workflows/ci.yml"
WARM = REPO_ROOT / "scripts/ci/warm_terraform_provider_plugin_cache.sh"
PROTECTION = REPO_ROOT / ".github/BRANCH_PROTECTION.md"


class TestTerraformPrewarmRoots(unittest.TestCase):
    def _public_job(self) -> str:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        job = re.search(
            r"(?m)^  terraform-validate-public-stacks:\n([\s\S]*?)(?=^  [a-z0-9-]+:\n|\Z)",
            workflow,
        )
        self.assertIsNotNone(job, "could not find the public Terraform job")
        return job.group(1)

    def _full_matrix(self, job: str) -> list[str]:
        matrix = re.search(r"(?m)^      matrix:\n        directory:\n((?:^          - infra/terraform[^\n]*\n)+)", job)
        self.assertIsNotNone(matrix, "expected an explicit build-only Terraform root matrix")
        return re.findall(r"(?m)^          - (infra/terraform[^\s]*)$", matrix.group(1))

    def test_build_only_matrix_keeps_documented_check_names(self) -> None:
        job = self._public_job()
        full = self._full_matrix(job)
        name_match = re.search(r'(?m)^    name: "([^"]+)"$', job)
        self.assertIsNotNone(name_match, 'could not find expected public Terraform job name')
        contexts = re.findall(
            rf'\x60{re.escape(name_match.group(1))} \(([^)]+)\)\x60',
            PROTECTION.read_text(encoding="utf-8"),
        )
        self.assertCountEqual(["infra/terraform", "infra/terraform-edge", "infra/terraform-entra"], contexts)
        self.assertTrue(set(contexts) < set(full))
        self.assertIn("needs.terraform-prewarm-provider-cache.result == 'success'", job)
        self.assertIn("needs.terraform-validate-public-stacks.result == 'success'", WORKFLOW.read_text(encoding="utf-8"))

    def test_warm_script_covers_every_full_matrix_root(self) -> None:
        full = self._full_matrix(self._public_job())
        warm_text = WARM.read_text(encoding="utf-8")
        prewarm = re.findall(r"(?m)^\s+(infra/terraform[^\s]*)\s*$", warm_text)
        self.assertCountEqual(full + ["infra/terraform-private"], prewarm)
        self.assertEqual(18, len(full))

    def test_pull_requests_never_enter_the_terraform_validation_jobs(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        for job_id in ("terraform-prewarm-provider-cache", "terraform-validate-private", "terraform-validate-public-stacks"):
            with self.subTest(job=job_id):
                header = re.search(rf"(?m)^  {job_id}:\n(.*?)^    name:", workflow, re.DOTALL)
                self.assertIsNotNone(header)
                self.assertIn("&& github.event_name != 'pull_request'", header.group(1))
                self.assertIn("&& needs.ci-path-lanes.result == 'success'", header.group(1))

    def test_non_pr_build_fails_closed_when_the_terraform_lane_is_not_true(self) -> None:
        job = self._public_job()
        skip = re.search(
            r"(?m)^      - name: Path-skip Terraform public validate\n[\s\S]*?"
            r"^        run: \|\n((?:^          .*\n)+)",
            job,
        )
        self.assertIsNotNone(skip)
        script = "\n".join(line.strip() for line in skip.group(1).splitlines())
        for event in ("merge_group", "workflow_dispatch"):
            for decision in ("false", "", "unknown"):
                with self.subTest(event=event, decision=decision):
                    result = subprocess.run(
                        ["bash", "-c", script],
                        env={**os.environ, "GITHUB_EVENT_NAME": event, "RUN_TERRAFORM": decision},
                        capture_output=True,
                        text=True,
                        check=False,
                    )
                    self.assertEqual(1, result.returncode, result.stdout + result.stderr)
        self.assertIn(
            "      - name: terraform validate\n"
            "        if: needs.ci-path-lanes.outputs.run_terraform == 'true'",
            job,
        )

    def test_init_script_is_executable(self) -> None:
        init_script = REPO_ROOT / "scripts/ci/terraform_init_registry_resilient.sh"
        completed = subprocess.run(
            ["bash", "-n", str(init_script)],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, completed.returncode, completed.stderr)


if __name__ == "__main__":
    unittest.main()
