#!/usr/bin/env python3
"""Smoke: fnd140_regression.sh exists and is executable."""
from __future__ import annotations

import os
import stat
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "scripts/assurance/fnd140_regression.sh"


class Fnd140RegressionScriptSmokeTests(unittest.TestCase):
    def test_regression_script_present(self) -> None:
        self.assertTrue(SCRIPT.is_file())
        mode = SCRIPT.stat().st_mode
        self.assertTrue(mode & stat.S_IXUSR, "fnd140_regression.sh should be executable")


if __name__ == "__main__":
    unittest.main()