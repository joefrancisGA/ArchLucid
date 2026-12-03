"""Prewarm script must cover every terraform-validate-public-stacks matrix root (+ private)."""

from __future__ import annotations

import json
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

    def _matrix_lists(self, job: str) -> tuple[list[str], list[str]]:
        matrix = re.search(
            r"\$\{\{\s*fromJSON\(\(github\.event_name == 'pull_request'\s*"
            r"&& needs\.ci-path-lanes\.outputs\.run_terraform == 'false'\)\s*"
            r"&& '(\[[^\n]+\])'\s*\|\| '(\[[^\n]+\])'\)\s*\}\}",
            job,
        )
        self.assertIsNotNone(matrix, "expected a reduced matrix only for explicitly unrelated PRs")
        return json.loads(matrix.group(1)), json.loads(matrix.group(2))

    def test_reduced_matrix_keeps_exact_documented_required_names(self) -> None:
        job = self._public_job()
        reduced, full = self._matrix_lists(job)
        name_match = re.search(r'(?m)^    name: "([^"]+)"$', job)
        self.assertIsNotNone(name_match, 'could not find expected `name: "..."` line in the public Terraform job')
        name = name_match.group(1)
        contexts = re.findall(
            rf'\x60{re.escape(name)} \(([^)]+)\)\x60',
            PROTECTION.read_text(encoding="utf-8"),
        )
        self.assertCountEqual(reduced, contexts)
        self.assertEqual(3, len(reduced))
        self.assertTrue(set(reduced) < set(full))
        self.assertIn("needs.terraform-prewarm-provider-cache.result == 'success'", job)
        self.assertIn("needs.terraform-validate-public-stacks.result == 'success'", WORKFLOW.read_text(encoding="utf-8"))

    def test_warm_script_covers_every_full_matrix_root(self) -> None:
        _, full = self._matrix_lists(self._public_job())
        warm_text = WARM.read_text(encoding="utf-8")
        prewarm = re.findall(r"(?m)^\s+(infra/terraform[^\s]*)\s*$", warm_text)
        self.assertCountEqual(full + ["infra/terraform-private"], prewarm)
        self.assertEqual(18, len(full))

    def test_only_explicit_unrelated_prs_get_successful_lightweight_checks(self) -> None:
        job = self._public_job()
        skip = re.search(
            r"(?m)^      - name: Path-skip Terraform public validate\n[\s\S]*?"
            r"^        run: \|\n((?:^          .*\n)+)",
            job,
        )
        self.assertIsNotNone(skip)
        script = "\n".join(line.strip() for line in skip.group(1).splitlines())
        for event, decision, code in (
            ("pull_request", "false", 0),
            ("pull_request", "", 1),
            ("pull_request", "unknown", 1),
            ("merge_group", "false", 1),
            ("workflow_dispatch", "false", 1),
        ):
            with self.subTest(event=event, decision=decision):
                result = subprocess.run(
                    ["bash", "-c", script],
                    env={**os.environ, "GITHUB_EVENT_NAME": event, "RUN_TERRAFORM": decision},
                    capture_output=True,
                    text=True,
                    check=False,
                )
                self.assertEqual(code, result.returncode, result.stdout + result.stderr)
        self.assertIn(
            "      - uses: actions/checkout@v7\n"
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
