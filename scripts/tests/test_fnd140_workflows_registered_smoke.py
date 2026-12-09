#!/usr/bin/env python3
"""Smoke: FND-140 GitHub workflows are registered in-repo."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORKFLOWS = ROOT / ".github/workflows"


class Fnd140WorkflowsRegisteredSmokeTests(unittest.TestCase):
    def test_fnd140_workflow_files_exist(self) -> None:
        for name in (
            "fnd140-conditional-risk-acceptance.yml",
            "fnd140-sql-pipeline.yml",
        ):
            path = WORKFLOWS / name
            self.assertTrue(path.is_file(), f"Missing workflow {name}")


if __name__ == "__main__":
    unittest.main()