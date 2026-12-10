#!/usr/bin/env python3
"""Launch one backend Aspects delta review on a schedule.

Each tick reviews only current-blob files the ledger does not already cover,
capped at 120 files. Dry-run unless --apply. The workflow default is once per
day (max 1 launch, at least 1440 minutes apart).
"""
from __future__ import annotations

import argparse
import math
import os
import sys
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Callable

_CI_ROOT = Path(__file__).resolve().parent
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

from evergreen.cloud_agent_client import CloudAgentClient  # noqa: E402
from evergreen.launch_target import DeliveryMode, LaunchTarget  # noqa: E402

CACHE_KEY_PREFIX = "aspects-delta-crockpot"
FILE_CAP = 120


@dataclass(frozen=True)
class DeltaDecision:
    action: str
    reason: str
    branch: str
    launches_today: int
    cache_key: str


def build_prompt(branch: str) -> str:
    """Instructions for the launched agent. Ledger identity is the blob, not the path."""
    return f"""You are the scheduled backend Aspects delta review for ArchLucid.

Target branch for the evidence pull request: {branch}.

Do one batch only. Do not start Stryker, mutation testing, or a frontend review.

1. Fetch origin/master and origin evidence branches named cursor/aspects-evidence-*.
2. The ledger is docs/engineering/aspects-review-ledger.jsonl. Start from the ref whose ledger has the highest numeric ASPECTS- review id (an open evidence branch tip, or origin/master when that ledger is ahead). A plan that ignores the accumulated ledger will reread the backend.
3. Plan with a full 40-character SHA: git rev-parse origin/master. The aspects planner rejects a branch name. Use the UTF-16-aware nonblank counter when that fix is on the branch you started from (scripts/aspects_systematic_review.py decode_git_blob_payload).
4. Review only remaining_candidates, at most {FILE_CAP} files. New and changed blobs only. A file whose current blob is already fully covered stays out of the queue.
5. Record with the existing aspects-backend record path. Next review ids continue after the highest ASPECTS- id already in the ledger.
6. Push a new branch cursor/aspects-evidence-<start>-<end>-6b36 and open one evidence pull request into {branch}. Ledger only, unless you are fixing a defect you just recorded. A defect fix goes on its own cursor/aspects-backend-* branch from origin/master.
7. If remaining_candidates is 0, report eligible files, reviewed files, and systematic_coverage_percent, then stop. Do not reread clean files.

Stop when this batch is recorded or the queue is empty. Do not launch another delta agent.
"""


def decide(
    *,
    branch: str,
    launches_today: int,
    max_per_day: int,
    minutes_since_last_launch: float | None,
    min_interval_minutes: int,
    now: datetime | None = None,
) -> DeltaDecision:
    clock = now or datetime.now(timezone.utc)
    cache_key = f"{CACHE_KEY_PREFIX}-{clock.date().isoformat()}-{launches_today + 1:02d}"

    if max_per_day <= 0 or min_interval_minutes <= 0:
        return DeltaDecision("idle", "max_per_day and min_interval_minutes must be positive", branch, launches_today, cache_key)

    if launches_today >= max_per_day:
        return DeltaDecision(
            "idle",
            f"daily launch cap reached ({launches_today}/{max_per_day})",
            branch,
            launches_today,
            cache_key,
        )

    if minutes_since_last_launch is not None and minutes_since_last_launch < min_interval_minutes:
        elapsed = math.floor(minutes_since_last_launch)
        return DeltaDecision(
            "wait",
            f"last launch was {elapsed}m ago; min interval is {min_interval_minutes}m",
            branch,
            launches_today,
            cache_key,
        )

    return DeltaDecision(
        "launch",
        f"launch one backend Aspects delta (cap {FILE_CAP} files) on {branch}",
        branch,
        launches_today,
        cache_key,
    )


def _env_int(name: str, default: int) -> int:
    raw = os.environ.get(name, "").strip()
    if not raw:
        return default
    return int(raw)


def _append_github_output(values: dict[str, str]) -> None:
    path = os.environ.get("GITHUB_OUTPUT", "").strip()
    if not path:
        return
    with open(path, "a", encoding="utf-8") as handle:
        for key, value in values.items():
            handle.write(f"{key}={value}\n")


def tick(
    *,
    branch: str,
    apply: bool,
    launches_today: int,
    minutes_since_last_launch: float | None,
    max_per_day: int,
    min_interval_minutes: int,
    model: str,
    repo_url: str,
    launcher: Callable[[str, str, LaunchTarget], dict[str, str]] | None = None,
) -> dict[str, object]:
    if os.environ.get("ASPECTS_DELTA_CROCKPOT_DISABLED", "").strip().lower() == "true":
        decision = DeltaDecision("idle", "ASPECTS_DELTA_CROCKPOT_DISABLED=true", branch, launches_today, "")
    else:
        decision = decide(
            branch=branch,
            launches_today=launches_today,
            max_per_day=max_per_day,
            minutes_since_last_launch=minutes_since_last_launch,
            min_interval_minutes=min_interval_minutes,
        )

    result: dict[str, object] = {
        "action": decision.action,
        "reason": decision.reason,
        "cache_key": decision.cache_key,
        "launches_today": launches_today,
    }
    _append_github_output({
        "action": decision.action,
        "reason": decision.reason.replace("\n", " "),
        "cache_key": decision.cache_key,
        "agent_url": "",
    })

    if decision.action != "launch" or not apply:
        return result

    prompt = build_prompt(branch)
    target = LaunchTarget(starting_ref=branch, delivery_mode=DeliveryMode.PULL_REQUEST)
    if launcher is not None:
        launched = launcher(prompt, model, target)
    else:
        api_key = os.environ.get("CURSOR_API_KEY", "").strip()
        if not api_key:
            raise SystemExit("CURSOR_API_KEY is required to launch an Aspects delta review")
        launched = CloudAgentClient(api_key, repo_url).launch(prompt, model, target).to_dict()

    result["launched"] = True
    result["agent"] = launched
    _append_github_output({"agent_url": str(launched.get("url", ""))})
    return result


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Scheduled backend Aspects delta review")
    parser.add_argument("--branch", default="master")
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--launches-today", type=int, default=None)
    parser.add_argument("--minutes-since-last-launch", default=None)
    args = parser.parse_args(argv)

    launches_today = args.launches_today if args.launches_today is not None else _env_int("ASPECTS_DELTA_LAUNCHES_TODAY", 0)
    minutes_raw = args.minutes_since_last_launch
    if minutes_raw is None:
        minutes_raw = os.environ.get("ASPECTS_DELTA_MINUTES_SINCE_LAST", "").strip()
    minutes_since: float | None = None
    if minutes_raw not in (None, ""):
        minutes_since = float(minutes_raw)
        if not math.isfinite(minutes_since) or minutes_since < 0:
            raise SystemExit("--minutes-since-last-launch must be a finite non-negative number of minutes")

    repo = os.environ.get("ASPECTS_DELTA_REPO_URL", "").strip()
    if not repo:
        slug = os.environ.get("GITHUB_REPOSITORY", "joefrancisGA/ArchLucid").strip()
        repo = f"https://github.com/{slug}"

    result = tick(
        branch=args.branch,
        apply=args.apply,
        launches_today=launches_today,
        minutes_since_last_launch=minutes_since,
        max_per_day=_env_int("ASPECTS_DELTA_MAX_PER_DAY", 1),
        min_interval_minutes=_env_int("ASPECTS_DELTA_MIN_INTERVAL_MINUTES", 1440),
        model=os.environ.get("ASPECTS_DELTA_MODEL", "composer-2.5").strip() or "composer-2.5",
        repo_url=repo,
    )
    print(result["action"], result["reason"])
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
