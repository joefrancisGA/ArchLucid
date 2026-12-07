"""Unit tests for scripts/ci/rc_tip_crockpot.py pure decide() policy."""

from __future__ import annotations

import sys
import unittest
from datetime import datetime, timedelta, timezone
from pathlib import Path

_CI_ROOT = Path(__file__).resolve().parent.parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from rc_tip_crockpot import DEFAULT_MIN_FAILURE_JOBS, count_failed_ci_jobs, decide  # noqa: E402

_NOW = datetime(2026, 12, 4, 1, 0, tzinfo=timezone.utc)
_SHA = "abc123"
_TIP = "RC53"


def _run(
    *,
    run_id: int = 1,
    status: str = "completed",
    conclusion: str | None = "success",
    head_sha: str = _SHA,
    created_at: str | None = None,
    failure_job_count: int | None = None,
) -> dict:
    payload = {
        "id": run_id,
        "status": status,
        "conclusion": conclusion,
        "head_sha": head_sha,
        "html_url": f"https://example.test/runs/{run_id}",
        "created_at": created_at or "2026-12-04T00:00:00Z",
    }

    if failure_job_count is not None:
        payload["failure_job_count"] = failure_job_count

    return payload


class TestRcTipCrockpotDecide(unittest.TestCase):
    def test_dispatches_when_tip_has_no_coverage(self) -> None:
        decision = decide(_TIP, _SHA, [])

        self.assertEqual(decision.action, "dispatch_ci")
        self.assertEqual(decision.tip_branch, _TIP)

    def test_idles_when_tip_head_already_green(self) -> None:
        decision = decide(_TIP, _SHA, [_run(conclusion="success")])

        self.assertEqual(decision.action, "idle_green")

    def test_launches_repair_when_enough_jobs_failed(self) -> None:
        decision = decide(
            _TIP,
            _SHA,
            [
                _run(
                    conclusion="failure",
                    run_id=9,
                    failure_job_count=DEFAULT_MIN_FAILURE_JOBS,
                )
            ],
        )

        self.assertEqual(decision.action, "launch_repair")
        self.assertEqual(decision.run_id, 9)

    def test_idles_when_failure_count_below_threshold(self) -> None:
        decision = decide(
            _TIP,
            _SHA,
            [_run(conclusion="failure", run_id=9, failure_job_count=3)],
        )

        self.assertEqual(decision.action, "idle_partial_failure")
        self.assertEqual(decision.run_id, 9)

    def test_waits_while_ci_is_active(self) -> None:
        decision = decide(
            _TIP,
            _SHA,
            [_run(status="in_progress", conclusion=None, run_id=3)],
        )

        self.assertEqual(decision.action, "wait")
        self.assertEqual(decision.run_id, 3)

    def test_waits_while_ci_is_stale_queued_without_cancelling(self) -> None:
        created = (_NOW - timedelta(hours=4)).strftime("%Y-%m-%dT%H:%M:%SZ")
        decision = decide(
            _TIP,
            _SHA,
            [_run(status="queued", conclusion=None, run_id=4, created_at=created)],
        )

        self.assertEqual(decision.action, "wait")
        self.assertEqual(decision.run_id, 4)

    def test_dispatches_again_after_new_tip_sha(self) -> None:
        decision = decide(
            _TIP,
            "newsha",
            [_run(conclusion="failure", head_sha=_SHA, failure_job_count=5)],
        )

        self.assertEqual(decision.action, "dispatch_ci")

    def test_count_failed_ci_jobs(self) -> None:
        self.assertEqual(
            count_failed_ci_jobs(
                [
                    {"conclusion": "success"},
                    {"conclusion": "failure"},
                    {"conclusion": "skipped"},
                    {"conclusion": "failure"},
                ]
            ),
            2,
        )


if __name__ == "__main__":
    unittest.main()