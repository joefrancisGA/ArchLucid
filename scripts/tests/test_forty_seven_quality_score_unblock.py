#!/usr/bin/env python3
"""Unit-style smoke for forty-seven-quality score-unblock CI guard."""

from __future__ import annotations

import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class FortySevenQualityScoreUnblockTests(unittest.TestCase):
    def test_check_script_passes_on_trunk_artifacts(self) -> None:
        completed = subprocess.run(
            ["python3", "scripts/ci/check_forty_seven_quality_score_unblock.py"],
            cwd=ROOT,
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(
            completed.returncode,
            0,
            msg=completed.stderr or completed.stdout,
        )


if __name__ == "__main__":
    unittest.main()