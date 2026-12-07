#!/usr/bin/env python3
"""FND-122: discovery-only smoke linking rollback + operational-plan harness commands."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
ROLLBACK_SMOKE = REPO / "scripts/tests/test_fnd122_rollback_honesty_smoke.py"
OPS_WORKFLOW = REPO / ".github/workflows/pr-operational-plan-review.yml"
OFFLINE_SLICE = REPO / "docs/assurance/FND122_OFFLINE_SLICE.md"


class Fnd122OfflineDiscoveryMetaSmokeTests(unittest.TestCase):
    def test_rollback_smoke_and_ops_workflow_documented_together(self) -> None:
        self.assertTrue(ROLLBACK_SMOKE.is_file())
        self.assertTrue(OPS_WORKFLOW.is_file())
        self.assertTrue(OFFLINE_SLICE.is_file())

        slice_text = OFFLINE_SLICE.read_text(encoding="utf-8")
        self.assertIn("pr-operational-plan-review.yml", slice_text)
        self.assertIn("test_fnd122_rollback_honesty_smoke.py", slice_text)

        workflow = OPS_WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("Fnd122", workflow)


if __name__ == "__main__":
    unittest.main()