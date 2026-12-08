#!/usr/bin/env python3
"""Smoke: FND-193 engineering closeout doc."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND193_ENGINEERING_CLOSEOUT.md"
WORKFLOW = ROOT / ".github" / "workflows" / "fnd193-ai-agent-exposure-assurance.yml"


class Fnd193EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_workflow_exist(self) -> None:
        text = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering complete", text)
        self.assertTrue(WORKFLOW.is_file())


if __name__ == "__main__":
    unittest.main()