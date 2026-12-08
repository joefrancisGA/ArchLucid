#!/usr/bin/env python3
"""FND-122: offline assurance workflow paths include batch guard scripts."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
WORKFLOW = REPO / ".github/workflows/fnd122-offline-assurance.yml"

REQUIRED_PATH_FRAGMENTS = [
    "scripts/tests/test_fnd122_rollback_honesty_smoke.py",
    "scripts/tests/test_fnd122_oracle_schema_joint_guard.py",
    "scripts/tests/fnd_offline_oracle_schema_guard.py",
    "scripts/tests/test_fnd122_offline_discovery_meta_smoke.py",
    "scripts/tests/test_fnd122_operational_plan_workflow_paths_ratchet.py",
]


class Fnd122OfflineAssuranceWorkflowPathsRatchetTests(unittest.TestCase):
    def test_workflow_lists_guard_script_paths(self) -> None:
        text = WORKFLOW.read_text(encoding="utf-8")
        for fragment in REQUIRED_PATH_FRAGMENTS:
            self.assertIn(fragment, text, msg=f"fnd122-offline-assurance.yml missing path {fragment}")


if __name__ == "__main__":
    unittest.main()