"""Unit tests for scripts/ci/al_bug_crockpot.py."""

from __future__ import annotations

import os
import sys
import unittest
from datetime import datetime, timezone
from pathlib import Path
from typing import Any
from unittest import mock

_CI_ROOT = Path(__file__).resolve().parent.parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from al_bug_crockpot import (  # noqa: E402
    AlBugCrockpot,
    _append_github_output,
    _env_int,
    _env_optional_float,
    build_al_bug_prompt,
    decide,
    main,
)
from evergreen.launch_target import DeliveryMode, LaunchTarget  # noqa: E402

_NOW = datetime(2026, 12, 4, 2, 0, tzinfo=timezone.utc)


class TestBuildAlBugPrompt(unittest.TestCase):
    def test_prompt_targets_master_and_al_bug_workflow(self) -> None:
        prompt = build_al_bug_prompt(branch="master")

        self.assertIn(".cursor/skills/al-bug/workflow.md", prompt)
        self.assertIn("Target branch: master", prompt)
        self.assertIn("al-bug-push-master.ps1 -TargetBranch master", prompt)
        self.assertIn("al-bug crockpot", prompt)
        self.assertIn("Do not open a PR", prompt)
        self.assertIn("al-bug-pick-zone.ps1 -Preview", prompt)

    def test_prompt_push_script_uses_configured_branch(self) -> None:
        prompt = build_al_bug_prompt(branch="bugsmash")

        self.assertIn("Target branch: bugsmash", prompt)
        self.assertIn("al-bug-push-master.ps1 -TargetBranch bugsmash", prompt)
        self.assertIn("git push origin bugsmash", prompt)
        self.assertIn("scheduled hunt targeting bugsmash", prompt)

    def test_hint_and_find_only_change_prompt(self) -> None:
        prompt = build_al_bug_prompt(hint="core-costing", find_only=True, refresh=True)

        self.assertIn("Hunt hint (pin zone): core-costing", prompt)
        self.assertIn("RUN MODE: --find-only", prompt)
        self.assertIn("-Hint 'core-costing'", prompt)
        self.assertIn("-Refresh", prompt)


class TestDecide(unittest.TestCase):
    def test_launches_when_under_cap_and_interval_clear(self) -> None:
        decision = decide(
            branch="master",
            launches_today=0,
            max_per_day=6,
            minutes_since_last_launch=None,
            min_interval_minutes=180,
            now=_NOW,
        )

        self.assertEqual(decision.action, "launch")
        self.assertEqual(decision.cache_key, "al-bug-crockpot-2026-12-04-01")

    def test_idles_when_daily_cap_reached(self) -> None:
        decision = decide(
            branch="master",
            launches_today=6,
            max_per_day=6,
            minutes_since_last_launch=999,
            min_interval_minutes=180,
            now=_NOW,
        )

        self.assertEqual(decision.action, "idle")
        self.assertIn("daily launch cap", decision.reason)

    def test_idles_when_min_interval_non_positive(self) -> None:
        decision = decide(
            branch="master",
            launches_today=0,
            max_per_day=6,
            minutes_since_last_launch=None,
            min_interval_minutes=0,
            now=_NOW,
        )

        self.assertEqual(decision.action, "idle")
        self.assertIn("min_interval_minutes must be positive", decision.reason)

    def test_waits_when_inside_min_interval(self) -> None:
        decision = decide(
            branch="master",
            launches_today=1,
            max_per_day=6,
            minutes_since_last_launch=30,
            min_interval_minutes=180,
            now=_NOW,
        )

        self.assertEqual(decision.action, "wait")

    def test_wait_reason_floors_elapsed_minutes(self) -> None:
        decision = decide(
            branch="master",
            launches_today=1,
            max_per_day=6,
            minutes_since_last_launch=179.6,
            min_interval_minutes=180,
            now=_NOW,
        )

        self.assertEqual(decision.action, "wait")
        self.assertIn("179m ago", decision.reason)
        self.assertNotIn("180m ago", decision.reason)
        self.assertIn("min interval", decision.reason)


class TestAlBugCrockpotTick(unittest.TestCase):
    def test_apply_launch_calls_launcher_once(self) -> None:
        calls: list[tuple[str, str, LaunchTarget]] = []

        def launcher(prompt: str, model: str, target: LaunchTarget) -> dict[str, str]:
            calls.append((prompt, model, target))
            return {"agent_id": "a", "run_id": "r", "url": "https://cursor.com/agents/a", "model": model, "model_id": "m"}

        crockpot = AlBugCrockpot(
            repo_url="https://github.com/o/r",
            launches_today=0,
            minutes_since_last_launch=None,
            launcher=launcher,
            model="cursor-grok-4.6-high",
        )
        result = crockpot.tick(apply=True)

        self.assertEqual(result["action"], "launch")
        self.assertTrue(result["launched"])
        self.assertEqual(len(calls), 1)
        self.assertEqual(calls[0][1], "cursor-grok-4.6-high")
        self.assertEqual(calls[0][2].delivery_mode, DeliveryMode.PUSH_TO_BRANCH)
        self.assertEqual(calls[0][2].starting_ref, "master")
        self.assertTrue(calls[0][2].work_on_current_branch)

    def test_dry_run_does_not_launch(self) -> None:
        def launcher(*_args: Any) -> dict[str, str]:
            raise AssertionError("launcher must not run on dry-run")

        result = AlBugCrockpot(repo_url="https://github.com/o/r", launcher=launcher).tick(apply=False)

        self.assertEqual(result["action"], "launch")
        self.assertNotIn("launched", result)
        self.assertFalse(result["apply"])

    def test_apply_without_api_key_exits_clearly(self) -> None:
        with mock.patch.dict(os.environ, {"CURSOR_API_KEY": ""}, clear=False):
            with self.assertRaises(SystemExit) as raised:
                AlBugCrockpot(repo_url="https://github.com/o/r").tick(apply=True)

        self.assertIn("CURSOR_API_KEY", str(raised.exception))


class TestGithubOutput(unittest.TestCase):
    def test_writes_multiline_delimiter_form(self) -> None:
        import tempfile

        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "out.txt"
            with mock.patch.dict(os.environ, {"GITHUB_OUTPUT": str(path)}, clear=False):
                _append_github_output({"reason": "line1\nline2", "action": "launch"})

            text = path.read_text(encoding="utf-8")

        self.assertIn("reason<<", text)
        self.assertIn("line1\nline2\n", text)
        self.assertIn("action<<", text)


class TestMainCli(unittest.TestCase):
    def test_disabled_env_forces_idle(self) -> None:
        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_DISABLED": "true"}, clear=False):
            with mock.patch("builtins.print") as printed:
                code = main(["--repository", "o/r", "--apply", "--branch", "master"])

        self.assertEqual(code, 0)
        payload_text = "".join(str(call.args[0]) for call in printed.call_args_list)
        self.assertIn('"branch": "master"', payload_text)
        self.assertIn('"launches_today"', payload_text)
        self.assertIn('"model"', payload_text)
        self.assertIn('"apply": true', payload_text)
        self.assertIn('"action": "idle"', payload_text)

    def test_disabled_env_still_writes_github_outputs(self) -> None:
        import tempfile

        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "out.txt"
            with mock.patch.dict(
                os.environ,
                {"AL_BUG_CROCKPOT_DISABLED": "true", "GITHUB_OUTPUT": str(path)},
                clear=False,
            ):
                code = main(["--repository", "o/r", "--apply"])

            text = path.read_text(encoding="utf-8")

        self.assertEqual(code, 0)
        self.assertIn("action<<", text)
        self.assertIn("idle", text)
        self.assertIn("AL_BUG_CROCKPOT_DISABLED", text)
        self.assertIn("agent_url<<", text)
        self.assertIn("cache_key<<", text)

    def test_missing_repository_exits(self) -> None:
        env = {k: v for k, v in os.environ.items() if k not in {"GITHUB_REPOSITORY", "AL_BUG_CROCKPOT_DISABLED"}}
        with mock.patch.dict(os.environ, env, clear=True):
            with self.assertRaises(SystemExit) as raised:
                main([])

        self.assertNotEqual(raised.exception.code, 0)

    def test_minutes_since_last_from_env(self) -> None:
        captured: list[dict[str, Any]] = []

        class FakeCrockpot:
            def __init__(self, **kwargs: Any) -> None:
                captured.append(kwargs)

            def tick(self, *, apply: bool) -> dict[str, Any]:
                return {"action": "wait", "apply": apply, "reason": "spaced", "cache_key": "k"}

        with mock.patch.dict(
            os.environ,
            {
                "GITHUB_REPOSITORY": "o/r",
                "AL_BUG_CROCKPOT_MINUTES_SINCE_LAST": "12",
                "AL_BUG_CROCKPOT_DISABLED": "",
            },
            clear=False,
        ):
            with mock.patch("al_bug_crockpot.AlBugCrockpot", FakeCrockpot):
                code = main([])

        self.assertEqual(code, 0)
        self.assertEqual(captured[0]["minutes_since_last_launch"], 12.0)

    def test_invalid_max_per_day_env_exits_clearly(self) -> None:
        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MAX_PER_DAY": "six"}, clear=False):
            with self.assertRaises(SystemExit) as raised:
                main(["--repository", "o/r"])

        self.assertIn("AL_BUG_CROCKPOT_MAX_PER_DAY", str(raised.exception))
        self.assertIn("six", str(raised.exception))

    def test_invalid_minutes_since_env_exits_clearly(self) -> None:
        with mock.patch.dict(
            os.environ,
            {
                "GITHUB_REPOSITORY": "o/r",
                "AL_BUG_CROCKPOT_MINUTES_SINCE_LAST": "soon",
                "AL_BUG_CROCKPOT_DISABLED": "",
            },
            clear=False,
        ):
            with self.assertRaises(SystemExit) as raised:
                main([])

        self.assertIn("AL_BUG_CROCKPOT_MINUTES_SINCE_LAST", str(raised.exception))


class TestEnvParsers(unittest.TestCase):
    def test_env_int_default_and_valid(self) -> None:
        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MAX_PER_DAY": ""}, clear=False):
            self.assertEqual(_env_int("AL_BUG_CROCKPOT_MAX_PER_DAY", 6), 6)

        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MAX_PER_DAY": "9"}, clear=False):
            self.assertEqual(_env_int("AL_BUG_CROCKPOT_MAX_PER_DAY", 6), 9)

    def test_env_optional_float_blank_is_none(self) -> None:
        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MINUTES_SINCE_LAST": ""}, clear=False):
            self.assertIsNone(_env_optional_float("AL_BUG_CROCKPOT_MINUTES_SINCE_LAST"))

    def test_env_optional_float_rejects_nan_and_negative(self) -> None:
        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MINUTES_SINCE_LAST": "nan"}, clear=False):
            with self.assertRaises(SystemExit) as raised:
                _env_optional_float("AL_BUG_CROCKPOT_MINUTES_SINCE_LAST")

        self.assertIn("finite non-negative", str(raised.exception))

        with mock.patch.dict(os.environ, {"AL_BUG_CROCKPOT_MINUTES_SINCE_LAST": "-1"}, clear=False):
            with self.assertRaises(SystemExit):
                _env_optional_float("AL_BUG_CROCKPOT_MINUTES_SINCE_LAST")


if __name__ == "__main__":
    unittest.main()
