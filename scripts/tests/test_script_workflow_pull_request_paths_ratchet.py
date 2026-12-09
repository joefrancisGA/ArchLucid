"""Ratchet: FND and other satellite workflows are not pull-request gates.

``ci.yml`` is the only ``pull_request`` / ``merge_group`` workflow. Path filters
are not a substitute for that rule.
"""

from __future__ import annotations

import sys
import unittest
from pathlib import Path

_REPO = Path(__file__).resolve().parents[2]
_CI = _REPO / "scripts" / "ci"

if str(_CI) not in sys.path:
    sys.path.insert(0, str(_CI))

from check_workflow_pull_request_branches import on_trigger_keys  # noqa: E402


class ScriptWorkflowPullRequestPathsRatchet(unittest.TestCase):
    def test_satellite_workflows_are_not_pull_request_gates(self) -> None:
        offenders: list[str] = []

        for path in sorted((_REPO / ".github" / "workflows").glob("*.yml")):
            if path.name == "ci.yml":
                continue

            keys = on_trigger_keys(path.read_text(encoding="utf-8"))

            if "pull_request" in keys or "merge_group" in keys:
                offenders.append(path.name)

        self.assertEqual(
            offenders,
            [],
            "Move the gate into ci.yml. Satellite workflows stay on workflow_dispatch or schedule: "
            + ", ".join(offenders),
        )


if __name__ == "__main__":
    unittest.main()