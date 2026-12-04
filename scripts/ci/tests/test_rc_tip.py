"""Unit tests for scripts/ci/rc_tip.py."""

from __future__ import annotations

import sys
import unittest
from pathlib import Path

_CI_ROOT = Path(__file__).resolve().parent.parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from rc_tip import highest_rc_branch, is_rc_branch  # noqa: E402


class TestHighestRcBranch(unittest.TestCase):
    def test_picks_highest_numeric_suffix(self) -> None:
        self.assertEqual(
            highest_rc_branch(["RC2", "RC52", "RC53", "RC9", "master", "cursor/RC99-fix"]),
            "RC53",
        )

    def test_returns_none_when_no_rc_branches(self) -> None:
        self.assertIsNone(highest_rc_branch(["master", "bugsmash", "cursor/foo"]))

    def test_is_rc_branch(self) -> None:
        self.assertTrue(is_rc_branch("RC53"))
        self.assertFalse(is_rc_branch("rc53"))
        self.assertFalse(is_rc_branch("RC53-fix"))
        self.assertFalse(is_rc_branch("cursor/RC53"))


if __name__ == "__main__":
    unittest.main()
