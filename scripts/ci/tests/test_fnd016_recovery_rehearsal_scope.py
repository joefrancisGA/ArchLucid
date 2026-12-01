"""Run the recovery workflow's real selector with controlled compare responses."""
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import textwrap
import unittest

ROOT = Path(__file__).resolve().parents[3]
WORKFLOW = ROOT / ".github/workflows/fnd016-disposable-recovery-rehearsal.yml"


class RecoveryRehearsalScopeTests(unittest.TestCase):
    def select(self, files, expected, *, api_ok=True):
        yaml = WORKFLOW.read_text(encoding="utf-8")
        selector = re.search(
            r"        id: recovery_scope\n.*?        run: \|\n(.*?)      - uses:",
            yaml,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(selector)
        with tempfile.TemporaryDirectory() as work:
            work = Path(work)
            response = work / "response.json"
            response.write_text(json.dumps({"files": files}), encoding="utf-8")
            mock = work / "gh"
            mock.write_text(
                '#!/usr/bin/env bash\n'
                '[[ "$*" == "api repos/o/r/compare/base...head" ]] || exit 3\n'
                + ('cat "$TEST_COMPARE_RESPONSE"\n' if api_ok else 'exit 1\n'),
                encoding="utf-8",
            )
            mock.chmod(0o700)
            output = work / "step-output"
            subprocess.run(
                ["bash", "-c", textwrap.dedent(selector[1])],
                env={**os.environ, "PATH": f"{work}:{os.environ['PATH']}", "RUNNER_TEMP": str(work),
                     "TEST_COMPARE_RESPONSE": str(response), "GITHUB_OUTPUT": str(output),
                     "BASE_SHA": "base", "HEAD_SHA": "head", "GITHUB_REPOSITORY": "o/r",
                     "EXPECTED_FILES": str(expected)},
                check=True, capture_output=True, text=True,
            )
            return output.read_text(encoding="utf-8") if output.exists() else ""

    def test_only_verified_markdown_skips_execution(self):
        self.assertEqual("docs_only=true\n", self.select(
            [{"filename": "docs/ACTIVE_TECHNICAL_BACKLOG.md"},
             {"filename": "docs/library/new.md", "previous_filename": "docs/library/old.md"}], 2))

    def test_unknown_or_runtime_paths_keep_recovery_execution(self):
        for files, expected in (
            ([{"filename": "docs/summary.md"}, {"filename": "scripts/integration/recovery.py"}], 2),
            ([{"filename": "docs/summary.md", "previous_filename": "scripts/integration/recovery.py"}], 1),
            ([{"filename": "docs/summary.md"}], 2),
            ([{"filename": "docs/summary.md"}], ""),
            ([{"filename": "docs/summary.md"}], 300),
            ([{"old_filename": "docs/summary.md"}], 1),
            (None, 1),
            ([], 0),
        ):
            with self.subTest(files=files, expected=expected):
                self.assertEqual("", self.select(files, expected))
        self.assertEqual("", self.select([{"filename": "docs/summary.md"}], 1, api_ok=False))

    def test_existing_job_and_manual_dispatched_checks_are_retained(self):
        yaml = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("  disposable-rehearsal:\n", yaml)
        self.assertIn("  workflow_dispatch:\n", yaml)
        self.assertIn("if: github.event_name == 'pull_request'", yaml)
        self.assertIn("test_fnd016_isolated_recovery_rehearsal.py", yaml)
        self.assertIn("test_fnd016_evidence_bound_attestation.py", yaml)


if __name__ == "__main__":
    unittest.main()
