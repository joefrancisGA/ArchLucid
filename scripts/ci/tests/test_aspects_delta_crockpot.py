"""Policy tests for the four-times-daily Aspects delta launcher."""
from __future__ import annotations

import os
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from aspects_delta_crockpot import FILE_CAP, build_prompt, decide, tick  # noqa: E402
from evergreen.launch_target import LaunchTarget  # noqa: E402


class AspectsDeltaCrockpotTests(unittest.TestCase):
    def test_launches_when_under_cap_and_interval_clear(self) -> None:
        decision = decide(
            branch="master",
            launches_today=0,
            max_per_day=4,
            minutes_since_last_launch=None,
            min_interval_minutes=300,
        )
        self.assertEqual(decision.action, "launch")

    def test_idles_at_daily_cap(self) -> None:
        decision = decide(
            branch="master",
            launches_today=4,
            max_per_day=4,
            minutes_since_last_launch=None,
            min_interval_minutes=300,
        )
        self.assertEqual(decision.action, "idle")
        self.assertIn("daily launch cap", decision.reason)

    def test_waits_inside_min_interval(self) -> None:
        decision = decide(
            branch="master",
            launches_today=1,
            max_per_day=4,
            minutes_since_last_launch=299,
            min_interval_minutes=300,
        )
        self.assertEqual(decision.action, "wait")

    def test_prompt_caps_the_batch_and_keeps_blob_identity(self) -> None:
        prompt = build_prompt("master")
        self.assertIn(str(FILE_CAP), prompt)
        self.assertIn("current blob", prompt)
        self.assertIn("40-character", prompt)
        self.assertNotIn("Stryker survivors", prompt)

    def test_dry_run_does_not_launch(self) -> None:
        def launcher(*_args: object) -> dict[str, str]:
            raise AssertionError("launcher must not run on dry-run")

        result = tick(
            branch="master",
            apply=False,
            launches_today=0,
            minutes_since_last_launch=None,
            max_per_day=4,
            min_interval_minutes=300,
            model="composer-2.5",
            repo_url="https://github.com/joefrancisGA/ArchLucid",
            launcher=launcher,
        )
        self.assertEqual(result["action"], "launch")
        self.assertNotIn("launched", result)

    def test_apply_calls_launcher_once(self) -> None:
        seen: list[LaunchTarget] = []

        def launcher(prompt: str, model: str, target: LaunchTarget) -> dict[str, str]:
            seen.append(target)
            self.assertIn("aspects-evidence", prompt)
            self.assertEqual(model, "composer-2.5")
            return {"url": "https://cursor.com/agents/example", "agent_id": "bc-example"}

        result = tick(
            branch="master",
            apply=True,
            launches_today=0,
            minutes_since_last_launch=None,
            max_per_day=4,
            min_interval_minutes=300,
            model="composer-2.5",
            repo_url="https://github.com/joefrancisGA/ArchLucid",
            launcher=launcher,
        )
        self.assertTrue(result["launched"])
        self.assertEqual(len(seen), 1)
        self.assertTrue(seen[0].auto_create_pr)

    def test_disabled_env_idles(self) -> None:
        previous = os.environ.get("ASPECTS_DELTA_CROCKPOT_DISABLED")
        os.environ["ASPECTS_DELTA_CROCKPOT_DISABLED"] = "true"
        try:
            result = tick(
                branch="master",
                apply=True,
                launches_today=0,
                minutes_since_last_launch=None,
                max_per_day=4,
                min_interval_minutes=300,
                model="composer-2.5",
                repo_url="https://github.com/joefrancisGA/ArchLucid",
                launcher=lambda *_args: {"url": "should-not-run"},
            )
        finally:
            if previous is None:
                os.environ.pop("ASPECTS_DELTA_CROCKPOT_DISABLED", None)
            else:
                os.environ["ASPECTS_DELTA_CROCKPOT_DISABLED"] = previous
        self.assertEqual(result["action"], "idle")


if __name__ == "__main__":
    unittest.main()
