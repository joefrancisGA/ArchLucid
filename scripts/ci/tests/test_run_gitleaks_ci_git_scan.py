#!/usr/bin/env python3
"""Guardrails for scoped gitleaks CI script."""

from __future__ import annotations

import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
SCRIPT = REPO_ROOT / "scripts" / "ci" / "run_gitleaks_ci_git_scan.sh"


class RunGitleaksCiGitScanTests(unittest.TestCase):
    def test_script_requires_github_ref_name_and_branch_log_opts(self) -> None:
        text = SCRIPT.read_text(encoding="utf-8")
        self.assertIn("GITHUB_REF_NAME", text)
        self.assertIn("--log-opts=", text)
        self.assertIn('remote_ref="origin/', text)


if __name__ == "__main__":
    unittest.main()