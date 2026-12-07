#!/usr/bin/env python3
"""FND-086: pinned control-change shadow case returns recompute_complete_domain."""

import json
import subprocess
import sys
import unittest
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from verify_incremental_equivalence import digest, paired  # noqa: E402

CASE_PATH = Path("scripts/assurance/regression-evidence/fnd086-control-change-recompute.json")


class Fnd086ControlChangeShadowSmokeTests(unittest.TestCase):
    def test_pinned_case_forces_complete_domain_recompute(self) -> None:
        case = paired.read(CASE_PATH)
        case_sha = digest(case)

        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/verify_incremental_equivalence.py",
                "--case",
                str(CASE_PATH),
                "--case-sha256",
                case_sha,
            ],
            check=True,
            capture_output=True,
            text=True,
        )

        report = json.loads(completed.stdout)
        self.assertEqual(report["status"], "shadow_pass")
        row = report["queries"][0]
        self.assertEqual(row["action"], "recompute_complete_domain")
        self.assertIn("control_state_changed", row["changedDependencies"])
        self.assertIs(report["rolloutAuthorized"], False)


if __name__ == "__main__":
    unittest.main()