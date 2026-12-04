#!/usr/bin/env python3
"""Al-bug crockpot: launch Cloud Agent hunts on a schedule.

Each tick launches at most one full ``/al-bug`` hunt that pushes to the target
branch (default ``master``, ``workOnCurrentBranch=true``), matching
``scripts/Invoke-AlBugApi.ps1``.

The Actions job does **not** wait for the hunt to finish (hunts can run for hours).
Spacing + a daily cap keep concurrent target-branch pushes rare; use
``AL_BUG_CROCKPOT_MIN_INTERVAL_MINUTES`` if hunts routinely outlast the schedule.

Dry-run by default; pass ``--apply`` from GitHub Actions to launch.
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, Callable

_CI_ROOT = Path(__file__).resolve().parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from evergreen.cloud_agent_client import DEFAULT_MODEL, CloudAgentClient  # noqa: E402
from evergreen.launch_target import DeliveryMode, LaunchTarget  # noqa: E402

CACHE_KEY_PREFIX = "al-bug-crockpot"
DEFAULT_BRANCH = "master"
DEFAULT_MAX_PER_DAY = 6
DEFAULT_MIN_INTERVAL_MINUTES = 180


@dataclass(frozen=True)
class BugCrockpotDecision:
    action: str
    reason: str
    branch: str
    launches_today: int
    cache_key: str

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)


def build_al_bug_prompt(
    *,
    branch: str = DEFAULT_BRANCH,
    hint: str = "",
    find_only: bool = False,
    refresh: bool = False,
) -> str:
    """Mirror ``Build-AlBugCloudPrompt`` in ``scripts/Invoke-AlBugApi.ps1``."""
    trimmed_hint = hint.strip()
    hint_line = (
        f"Hunt hint (pin zone): {trimmed_hint}"
        if trimmed_hint
        else "Hunt hint: none (use picker output only)."
    )
    mode_line = (
        "RUN MODE: --find-only — complete Phase 1 only; do not fix, commit, or push."
        if find_only
        else "RUN MODE: full hunt — find, fix, scoped verification, commit, and push to the target branch."
    )
    refresh_line = (
        "Picker: pass -Refresh to al-bug-pick-zone.ps1 when running the picker."
        if refresh
        else "Picker: use default churn from the ledger (no -Refresh)."
    )
    picker_hint_arg = f" -Hint '{trimmed_hint}'" if trimmed_hint else ""
    picker_refresh_arg = " -Refresh" if refresh else ""

    return f"""ArchLucid /al-bug cloud hunt

Read and follow .cursor/skills/al-bug/workflow.md end-to-end (Phases 0-4). This is the canonical workflow — do not substitute a shorter generic bug hunt.

{mode_line}
Target branch: {branch} (push commits here; workOnCurrentBranch is enabled).
{hint_line}
{refresh_line}

Cloud environment (Linux VM):
1. Phase 0 — Run the deterministic zone picker before hunting:
   - Prefer: pwsh ./scripts/agent/al-bug-pick-zone.ps1 -Preview{picker_hint_arg}{picker_refresh_arg}
   - Fallback: read docs/library/AL_BUG_HUNT_LEDGER.md and scripts/agent/al-bug-pick-zone.ps1 logic; hunt ONLY one picked zoneId.
2. Phase 1 — Repro-first: failing scoped test before any production fix. Use the picker testFilter with dotnet test.
3. Phase 2 — Minimal fix + permanent regression test. Scoped compile check when .NET production code changes.
4. Phase 3 — Ship scoped paths only to origin/{branch}:
   - Prefer: pwsh ./scripts/agent/al-bug-push-master.ps1 -TargetBranch {branch} when available
   - Else: git add <scoped paths>; git commit; git push origin {branch}
5. Phase 4 — Update docs/library/AL_BUG_HUNT_LEDGER.md and docs/library/AL_BUG_HUNT_RUN_LOG.jsonl; record stats with al-bug-rolling-stats.ps1 when pwsh is available.

Run kind (announce immediately after the picker preview, before reading files):
- If picker seedHunt is true (or zone status is unseeded): say "This /al-bug run is a seed hunt" for the zone. Reseed hypotheses. Prove any newly hunt-ready row in this same run. If nothing is hunt-ready, stop as seed-only and keep Kind = seed hunt in the result table.
- Otherwise: say "This /al-bug run is a thorough defect hunt" for the zone. Complete cheap-disproof and failing-repro attempts. Do not exit after a file skim.

Queued /al-bug follow-ups do not shorten this run. Do not skip scoped tests, record seed-only on a thorough hunt, or invent another zone to reach the next queued command.

This launch is from the **al-bug crockpot** (scheduled hunt targeting {branch}). Do not open a PR (autoCreatePR is false).

Guardrails:
- Hunt only the picker zone; no drive-by refactors.
- Stage only paths changed for this bug; never git add -A on a dirty tree.
- Do not open a PR (autoCreatePR is false).
- Finish with the /al-bug result markdown table from al-bug.md Phase 4. Kind (seed hunt / thorough hunt) is the first row.
"""


def decide(
    *,
    branch: str,
    launches_today: int,
    max_per_day: int,
    minutes_since_last_launch: float | None,
    min_interval_minutes: int,
    now: datetime | None = None,
) -> BugCrockpotDecision:
    """Pure policy: launch, wait for spacing, or idle on the daily cap."""
    clock = now or datetime.now(timezone.utc)
    cache_key = f"{CACHE_KEY_PREFIX}-{clock.date().isoformat()}-{launches_today + 1:02d}"

    if max_per_day <= 0:
        return BugCrockpotDecision("idle", "max_per_day must be positive", branch, launches_today, cache_key)

    if min_interval_minutes <= 0:
        return BugCrockpotDecision(
            "idle",
            "min_interval_minutes must be positive",
            branch,
            launches_today,
            cache_key,
        )

    if launches_today >= max_per_day:
        return BugCrockpotDecision(
            "idle",
            f"daily launch cap reached ({launches_today}/{max_per_day})",
            branch,
            launches_today,
            cache_key,
        )

    if (
        minutes_since_last_launch is not None
        and minutes_since_last_launch < min_interval_minutes
    ):
        # Floor so the printed age cannot round up past the threshold and contradict "wait".
        elapsed_minutes = math.floor(minutes_since_last_launch)
        return BugCrockpotDecision(
            "wait",
            (
                f"last launch was {elapsed_minutes}m ago; "
                f"min interval is {min_interval_minutes}m"
            ),
            branch,
            launches_today,
            cache_key,
        )

    return BugCrockpotDecision(
        "launch",
        f"launch one /al-bug hunt on {branch}",
        branch,
        launches_today,
        cache_key,
    )


class AlBugCrockpot:
    """Launch one hunt for the configured target branch when policy allows."""

    def __init__(
        self,
        *,
        repo_url: str,
        branch: str = DEFAULT_BRANCH,
        max_per_day: int = DEFAULT_MAX_PER_DAY,
        min_interval_minutes: int = DEFAULT_MIN_INTERVAL_MINUTES,
        model: str = DEFAULT_MODEL,
        hint: str = "",
        find_only: bool = False,
        refresh: bool = False,
        launches_today: int = 0,
        minutes_since_last_launch: float | None = None,
        launcher: Callable[[str, str, LaunchTarget], dict[str, str]] | None = None,
    ) -> None:
        self._repo_url = repo_url
        self._branch = branch
        self._max_per_day = max_per_day
        self._min_interval_minutes = min_interval_minutes
        self._model = model
        self._hint = hint
        self._find_only = find_only
        self._refresh = refresh
        self._launches_today = launches_today
        self._minutes_since_last_launch = minutes_since_last_launch
        self._launcher = launcher

    def tick(self, *, apply: bool) -> dict[str, Any]:
        decision = decide(
            branch=self._branch,
            launches_today=self._launches_today,
            max_per_day=self._max_per_day,
            minutes_since_last_launch=self._minutes_since_last_launch,
            min_interval_minutes=self._min_interval_minutes,
        )
        result: dict[str, Any] = {**decision.to_dict(), "apply": apply, "model": self._model}

        if decision.action != "launch" or not apply:
            print(json.dumps(result, indent=2))
            return result

        prompt = build_al_bug_prompt(
            branch=self._branch,
            hint=self._hint,
            find_only=self._find_only,
            refresh=self._refresh,
        )
        # PUSH_TO_BRANCH sets work_on_current_branch=True via LaunchTarget property
        # (same as Invoke-AlBugApi.ps1 -WorkOnCurrentBranch / autoCreatePR=false).
        target = LaunchTarget(starting_ref=self._branch, delivery_mode=DeliveryMode.PUSH_TO_BRANCH)

        if self._launcher is not None:
            launched = self._launcher(prompt, self._model, target)
        else:
            api_key = os.environ.get("CURSOR_API_KEY", "").strip()

            if not api_key:
                raise SystemExit("CURSOR_API_KEY is required to launch an al-bug crockpot hunt")

            client = CloudAgentClient(api_key=api_key, repo_url=self._repo_url)
            launched = client.launch(prompt, self._model, target).to_dict()

        result["launched"] = True
        result["agent"] = launched
        print(json.dumps(result, indent=2))
        return result


def _append_github_output(values: dict[str, str]) -> None:
    """Write Actions outputs using the multiline delimiter form (safe for newlines)."""
    output_path = os.environ.get("GITHUB_OUTPUT")

    if not output_path:
        return

    with open(output_path, "a", encoding="utf-8") as handle:
        for key, value in values.items():
            # Random delimiter avoids corrupting GITHUB_OUTPUT when values contain newlines.
            delimiter = f"ghadelim_{key}_{os.urandom(8).hex()}"
            handle.write(f"{key}<<{delimiter}\n{value}\n{delimiter}\n")


def _env_int(name: str, default: int) -> int:
    raw = os.environ.get(name, "").strip()

    if not raw:
        return default

    try:
        return int(raw)
    except ValueError as error:
        raise SystemExit(f"{name} must be an integer (got {raw!r})") from error


def _env_optional_float(name: str) -> float | None:
    raw = os.environ.get(name, "").strip()

    if not raw:
        return None

    try:
        value = float(raw)
    except ValueError as error:
        raise SystemExit(f"{name} must be a number of minutes (got {raw!r})") from error

    # float("nan"/"inf") parses without ValueError; reject so spacing cannot be bypassed.
    if not math.isfinite(value) or value < 0:
        raise SystemExit(f"{name} must be a finite non-negative number of minutes (got {raw!r})")

    return value


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repository", default=os.environ.get("GITHUB_REPOSITORY", ""), help="owner/name")
    parser.add_argument("--repo-url", default="", help="https repo URL; default derived from --repository")
    parser.add_argument("--branch", default=DEFAULT_BRANCH)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--hint", default="")
    parser.add_argument("--find-only", action="store_true")
    parser.add_argument("--refresh", action="store_true")
    parser.add_argument("--max-per-day", type=int, default=None)
    parser.add_argument("--min-interval-minutes", type=int, default=None)
    parser.add_argument("--model", default=None)
    parser.add_argument("--launches-today", type=int, default=None)
    parser.add_argument(
        "--minutes-since-last-launch",
        type=float,
        default=None,
        help="Omit when unknown (treated as clear to launch on spacing)",
    )
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)

    if os.environ.get("AL_BUG_CROCKPOT_DISABLED", "").strip().lower() in {"1", "true", "yes"}:
        # Keep the same top-level shape as AlBugCrockpot.tick() for log consumers.
        disabled_model = (
            args.model or os.environ.get("AL_BUG_CROCKPOT_MODEL") or os.environ.get("EVERGREEN_MODEL") or DEFAULT_MODEL
        )
        disabled_launches = (
            args.launches_today if args.launches_today is not None else _env_int("AL_BUG_CROCKPOT_LAUNCHES_TODAY", 0)
        )
        payload = {
            "action": "idle",
            "reason": "AL_BUG_CROCKPOT_DISABLED",
            "branch": args.branch,
            "launches_today": disabled_launches,
            "cache_key": "",
            "apply": args.apply,
            "model": disabled_model,
        }
        print(json.dumps(payload, indent=2))
        _append_github_output(
            {
                "action": "idle",
                "cache_key": "",
                "agent_url": "",
                "reason": "AL_BUG_CROCKPOT_DISABLED",
            }
        )
        return 0

    repository = args.repository or os.environ.get("GITHUB_REPOSITORY", "")
    repo_url = args.repo_url.strip() or (f"https://github.com/{repository}" if repository else "")

    if not repo_url:
        raise SystemExit("--repo-url or --repository / GITHUB_REPOSITORY is required")

    minutes_since = args.minutes_since_last_launch

    if minutes_since is None:
        minutes_since = _env_optional_float("AL_BUG_CROCKPOT_MINUTES_SINCE_LAST")
    elif not math.isfinite(minutes_since) or minutes_since < 0:
        raise SystemExit("--minutes-since-last-launch must be a finite non-negative number of minutes")

    max_per_day = args.max_per_day if args.max_per_day is not None else _env_int("AL_BUG_CROCKPOT_MAX_PER_DAY", DEFAULT_MAX_PER_DAY)
    min_interval_minutes = (
        args.min_interval_minutes
        if args.min_interval_minutes is not None
        else _env_int("AL_BUG_CROCKPOT_MIN_INTERVAL_MINUTES", DEFAULT_MIN_INTERVAL_MINUTES)
    )
    model = args.model or os.environ.get("AL_BUG_CROCKPOT_MODEL") or os.environ.get("EVERGREEN_MODEL") or DEFAULT_MODEL
    launches_today = args.launches_today if args.launches_today is not None else _env_int("AL_BUG_CROCKPOT_LAUNCHES_TODAY", 0)

    crockpot = AlBugCrockpot(
        repo_url=repo_url,
        branch=args.branch,
        max_per_day=max_per_day,
        min_interval_minutes=min_interval_minutes,
        model=model,
        hint=args.hint,
        find_only=args.find_only,
        refresh=args.refresh,
        launches_today=launches_today,
        minutes_since_last_launch=minutes_since,
    )
    result = crockpot.tick(apply=args.apply)
    _append_github_output(
        {
            "action": str(result.get("action", "")),
            "cache_key": str(result.get("cache_key", "")),
            "agent_url": str((result.get("agent") or {}).get("url", "")),
            "reason": str(result.get("reason", "")),
        }
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
