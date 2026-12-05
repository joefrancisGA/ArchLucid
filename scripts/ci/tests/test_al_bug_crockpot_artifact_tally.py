"""Unit tests for scripts/ci/al_bug_crockpot_artifact_tally.py."""

from __future__ import annotations

import json
import sys
import unittest
from pathlib import Path
from unittest import mock

_CI_ROOT = Path(__file__).resolve().parent.parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from al_bug_crockpot_artifact_tally import tally_launch_artifacts  # noqa: E402


class TestTallyLaunchArtifacts(unittest.TestCase):
    def test_counts_matching_artifacts_for_today(self) -> None:
        payload = {
            "artifacts": [
                {"name": "al-bug-crockpot-launch-2026-12-05-01", "created_at": "2026-12-05T01:00:00Z", "expired": False},
                {"name": "other", "created_at": "2026-12-05T02:00:00Z", "expired": False},
                {"name": "al-bug-crockpot-launch-2026-12-04-01", "created_at": "2026-12-04T23:00:00Z", "expired": False},
            ]
        }

        with mock.patch("al_bug_crockpot_artifact_tally.subprocess.run") as run_mock:
            run_mock.return_value = mock.Mock(returncode=0, stdout=json.dumps(payload))

            result = tally_launch_artifacts(
                today="2026-12-05",
                prefix="al-bug-crockpot-launch-2026-12-05-",
                repo="owner/repo",
            )

        self.assertEqual(result["count"], 1)
        self.assertEqual(result["newest"], "2026-12-05T01:00:00Z")

    def test_stops_when_gh_api_fails(self) -> None:
        with mock.patch("al_bug_crockpot_artifact_tally.subprocess.run") as run_mock:
            run_mock.return_value = mock.Mock(returncode=1, stdout="")

            result = tally_launch_artifacts(today="2026-12-05", prefix="p-", repo="o/r")

        self.assertEqual(result["count"], 0)
        self.assertEqual(result["newest"], "")


if __name__ == "__main__":
    unittest.main()