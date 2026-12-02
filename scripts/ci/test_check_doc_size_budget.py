"""Unit tests for check_doc_size_budget.py."""

from __future__ import annotations

import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


class CheckDocSizeBudgetTests(unittest.TestCase):
    def test_under_budget_passes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp) / "small.md"
            p.write_text("a\nb\n", encoding="utf-8")
            code = subprocess.run(
                [sys.executable, str(Path(__file__).resolve().parent / "check_doc_size_budget.py"), "--max-lines", "10", str(p)],
                capture_output=True,
                text=True,
                check=False,
            ).returncode

        self.assertEqual(code, 0)

    def test_over_budget_fails(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp) / "big.md"
            p.write_text("\n".join(["x"] * 12) + "\n", encoding="utf-8")
            code = subprocess.run(
                [sys.executable, str(Path(__file__).resolve().parent / "check_doc_size_budget.py"), "--max-lines", "5", str(p)],
                capture_output=True,
                text=True,
                check=False,
            ).returncode

        self.assertEqual(code, 1)


    def test_exact_budget_only_counts_physical_lines(self) -> None:
        script = Path(__file__).resolve().parent / "check_doc_size_budget.py"
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp) / "boundary.md"
            for content, expected in (("a\nb", 0), ("a\nb\n", 0), ("a\nb\n\n", 1)):
                with self.subTest(content=content):
                    p.write_text(content, encoding="utf-8")
                    result = subprocess.run(
                        [sys.executable, str(script), "--max-lines", "2", str(p)],
                        capture_output=True,
                        text=True,
                        check=False,
                    )
                    self.assertEqual(expected, result.returncode, result.stderr)


if __name__ == "__main__":
    unittest.main()
