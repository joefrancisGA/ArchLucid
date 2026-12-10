"""Unit tests for FND-197 disposable-catalog static contract script."""
from __future__ import annotations

import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CONTRACT = ROOT / "scripts/ci/check_fnd197_disposable_catalog_contract.py"


class Fnd197DisposableCatalogContractTests(unittest.TestCase):
    def test_contract_script_passes_on_trunk_layout(self) -> None:
        completed = subprocess.run(
            [sys.executable, str(CONTRACT)],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(
            0,
            completed.returncode,
            msg=completed.stderr or completed.stdout,
        )


if __name__ == "__main__":
    unittest.main()