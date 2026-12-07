#!/usr/bin/env python3
"""Smoke: merge hints script is executable and cites playbook."""

import json
import subprocess
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
SCRIPT = REPO / "scripts/assurance/print_fnd_assurance_merge_hints.sh"


class FndAssuranceMergeHintsTests(unittest.TestCase):
    def test_merge_hints_script_emits_playbook_pointer(self) -> None:
        self.assertTrue(SCRIPT.is_file())
        completed = subprocess.run(
            ["bash", str(SCRIPT)],
            cwd=REPO,
            check=True,
            capture_output=True,
            text=True,
        )
        output = completed.stdout
        self.assertIn("merge playbook", output.lower())
        self.assertIn("clear_stack", output)
        self.assertIn("FND_ASSURANCE_AGENT_SLICES.md", output)
        self.assertIn("CRITICAL_QUEUE_NEXT_SLICES.md", output)

    def test_json_mode_emits_parseable_object(self) -> None:
        completed = subprocess.run(
            ["bash", str(SCRIPT), "--json"],
            cwd=REPO,
            check=True,
            capture_output=True,
            text=True,
        )
        payload = json.loads(completed.stdout)
        self.assertIn("prs", payload)
        self.assertIn("playbook", payload)


if __name__ == "__main__":
    unittest.main()