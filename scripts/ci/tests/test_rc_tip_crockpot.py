"""Unit tests for scripts/ci/rc_tip_crockpot.py pure decide() policy."""

from __future__ import annotations

import sys
import unittest
from datetime import datetime, timedelta, timezone
from pathlib import Path

_CI_ROOT = Path(__file__).resolve().parent.parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from rc_tip_crockpot import decide  # noqa: E402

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
) -> dict:
    return {
        "id": run_id,
        "status": status,
        "conclusion": conclusion,
        "head_sha": head_sha,
        "html_url": f"https://example.test/runs/{run_id}",
        "created_at": created_at or "2026-12-04T00:00:00Z",
    }


class TestRcTipCrockpotDecide(unittest.TestCase):
    def test_dispatches_when_tip_has_no_coverage(self) -> None:
        decision = decide(_TIP, _SHA, [], now=_NOW)

        self.assertEqual(decision.action, "dispatch_ci")
        self.assertEqual(decision.tip_branch, _TIP)

    def test_idles_when_tip_head_already_green(self) -> None:
        decision = decide(_TIP, _SHA, [_run(conclusion="success")], now=_NOW)

        self.assertEqual(decision.action, "idle_green")

    def test_launches_repair_when_tip_head_failed(self) -> None:
        decision = decide(_TIP, _SHA, [_run(conclusion="failure", run_id=9)], now=_NOW)

        self.assertEqual(decision.action, "launch_repair")
        self.assertEqual(decision.run_id, 9)

    def test_waits_while_ci_is_active(self) -> None:
        decision = decide(
            _TIP,
            _SHA,
            [_run(status="in_progress", conclusion=None, run_id=3)],
            now=_NOW,
        )

        self.assertEqual(decision.action, "wait")
        self.assertEqual(decision.run_id, 3)

    def test_cancels_stale_queued_run(self) -> None:
        created = (_NOW - timedelta(hours=4)).strftime("%Y-%m-%dT%H:%M:%SZ")
        decision = decide(
            _TIP,
            _SHA,
            [_run(status="queued", conclusion=None, run_id=4, created_at=created)],
            stale_queued_minutes=180,
            now=_NOW,
        )

        self.assertEqual(decision.action, "cancel_stale_queued")
        self.assertEqual(decision.run_id, 4)

    def test_dispatches_again_after_new_tip_sha(self) -> None:
        decision = decide(
            _TIP,
            "newsha",
            [_run(conclusion="failure", head_sha=_SHA)],
            now=_NOW,
        )

        self.assertEqual(decision.action, "dispatch_ci")


if __name__ == "__main__":
    unittest.main()
