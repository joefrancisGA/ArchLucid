"""Contract checks for the manual differential mutation lane."""

from pathlib import Path
import json
import os
import subprocess
import sys
from tempfile import TemporaryDirectory
from unittest import TestCase

ROOT = Path(__file__).resolve().parents[3]
PLANNER = ROOT / "scripts/ci/stryker_pr_plan.py"
WORKFLOW = ROOT / ".github/workflows/stryker-pr.yml"


class StrykerDispatchTests(TestCase):
    def setUp(self):
        work = TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.work = Path(work.name)
        self.repo = self.work / "repo"
        self.repo.mkdir()
        self.git("init", "-q")
        self.base = self.commit("README.md", "base")
        self.head = self.commit("ArchLucid.Api/Example.cs", "one API change")
        self.docs = self.commit("README.md", "docs only")
        self.git("checkout", "--detach", self.base)
        self.other = self.commit("other.md", "another history")
        self.git("checkout", "--detach", self.head)

    def git(self, *args):
        return subprocess.run(
            ["git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", *args],
            cwd=self.repo, check=True, capture_output=True, text=True, timeout=15,
        ).stdout.strip()

    def commit(self, path, content):
        file = self.repo / path
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text(content + "\n", encoding="utf-8")
        self.git("add", "--", path)
        self.git("commit", "-qm", content)
        return self.git("rev-parse", "HEAD")

    def plan(self, base, head):
        output = self.work / "outputs"
        output.unlink(missing_ok=True)
        result = subprocess.run(
            [sys.executable, str(PLANNER), "--repo-root", str(self.repo),
             "--base", base, "--head", head, "--verify-dispatch-revisions"],
            env={**os.environ, "GITHUB_OUTPUT": str(output)}, text=True,
            capture_output=True, timeout=20,
        )
        emitted = dict(line.split("=", 1) for line in output.read_text().splitlines()) if output.exists() else {}
        return result, emitted

    def test_exact_pair_selects_only_the_changed_project(self):
        result, emitted = self.plan(self.base, self.head)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual((emitted["base_sha"], emitted["head_sha"]), (self.base, self.head))
        self.assertEqual(emitted["run"], "true")
        self.assertEqual(json.loads(emitted["matrix_include"]), [
            {"label": "Api", "config": "stryker-config.api.json"},
        ])

    def test_docs_only_does_not_schedule_mutation(self):
        self.git("checkout", "--detach", self.docs)
        result, emitted = self.plan(self.head, self.docs)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(emitted["run"], "false")
        self.assertEqual(json.loads(emitted["matrix_include"]), [])

    def test_bad_pairs_do_not_produce_a_runnable_plan(self):
        blob = self.git("rev-parse", "HEAD:README.md")
        for base, head, reason in (
            ("", self.head, "full lowercase"),
            (self.base, "HEAD", "full lowercase"),
            (self.base, self.docs, "checked-out dispatch"),
            (self.head, self.head, "distinct"),
            ("0" * 40, self.head, "available commit"),
            (blob, self.head, "available commit"),
            (self.other, self.head, "ancestor"),
        ):
            with self.subTest(reason=reason, base=base, head=head):
                result, emitted = self.plan(base, head)
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(reason, result.stderr)
                self.assertEqual(emitted, {})


class StrykerWorkflowWiringTests(TestCase):
    def test_manual_input_contract_reaches_both_jobs_and_score_verifier(self):
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertNotIn("github.event.pull_request", workflow)
        for name in ("base_sha", "head_sha"):
            self.assertRegex(workflow, rf"(?m)^      {name}:\n        description: .+\n        required: true\n        type: string$")
            self.assertIn(f"${{{{ inputs.{name} }}}}", workflow)
            self.assertIn(f"${{{{ needs.stryker_pr_plan.outputs.{name} }}}}", workflow)
        self.assertIn("ref: ${{ github.sha }}", workflow)
        self.assertIn("ref: ${{ needs.stryker_pr_plan.outputs.head_sha }}", workflow)
        self.assertIn('--base "$BASE_SHA" --head "$HEAD_SHA" --verify-dispatch-revisions', workflow)
        self.assertIn('--head "$HEAD_SHA" --target "$TARGET" --config "$CONFIG"', workflow)
        self.assertEqual(workflow.count('--base "$BASE_SHA"'), 3)
        self.assertIn("if: needs.stryker_pr_plan.outputs.run == 'true'", workflow)
