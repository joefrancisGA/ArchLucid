#!/usr/bin/env python3
"""RC tip crockpot: keep the highest ``RCn`` branch in a build → fail → fix → rebuild loop.

Full CI on release candidates is ``workflow_dispatch`` only (RC pushes must not start the
costly matrix). This controller:

1. Resolves the tip ``RCn`` branch (highest numeric suffix).
2. Dispatches ``CI`` when the tip HEAD is not covered by an active or successful run.
3. On a failed tip-HEAD run, launches an Evergreen Cloud Agent in ``rc_tip`` push mode.
4. Idles when tip HEAD is green or a run/agent is already in flight.

Dry-run by default; pass ``--apply`` from the GitHub Actions workflow to mutate.
"""

from __future__ import annotations

import argparse
import json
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
from evergreen.failure_digest import FailureDigest, FailureDigestBuilder  # noqa: E402
from evergreen.fingerprint import FingerprintCalculator  # noqa: E402
from evergreen.github_cli import GitHubCli  # noqa: E402
from evergreen.github_state import GitHubStateReader  # noqa: E402
from evergreen.lane import Lane  # noqa: E402
from evergreen.launch_policy import LaunchDecision, LaunchPolicy  # noqa: E402
from evergreen.launch_target import DeliveryMode, LaunchTarget, LaunchTargetResolver  # noqa: E402
from evergreen.prompt_renderer import PromptRenderer  # noqa: E402
from rc_tip import highest_rc_branch  # noqa: E402

ACTIVE_STATUSES = frozenset({"queued", "in_progress", "waiting", "pending", "requested"})
CI_WORKFLOW_PATH = "ci.yml"
DEFAULT_MIN_FAILURE_JOBS = 4


@dataclass(frozen=True)
class CrockpotDecision:
    action: str
    tip_branch: str
    tip_sha: str
    reason: str
    run_id: int | None = None
    run_url: str | None = None

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)


def _failure_job_count(run: dict[str, Any]) -> int | None:
    raw = run.get("failure_job_count")

    if raw is None:
        return None

    return int(raw)


def decide(
    tip_branch: str,
    tip_sha: str,
    runs: list[dict[str, Any]],
    *,
    min_failure_jobs: int = DEFAULT_MIN_FAILURE_JOBS,
    now: datetime | None = None,
) -> CrockpotDecision:
    """Pure policy over tip HEAD and recent CI workflow_dispatch runs on that branch."""
    if not tip_branch or not tip_sha:
        return CrockpotDecision("idle", tip_branch or "", tip_sha or "", "tip branch or sha missing")

    if min_failure_jobs < 1:
        raise ValueError("min_failure_jobs must be at least 1")

    active: list[dict[str, Any]] = [run for run in runs if run.get("status") in ACTIVE_STATUSES]

    if active:
        oldest = min(active, key=lambda run: str(run.get("created_at") or ""))

        return CrockpotDecision(
            "wait",
            tip_branch,
            tip_sha,
            "CI already active on tip branch; do not cancel in-flight or queued runs",
            run_id=int(oldest["id"]),
            run_url=str(oldest.get("html_url") or "") or None,
        )

    head_runs: list[dict[str, Any]] = [run for run in runs if run.get("head_sha") == tip_sha]

    if any(run.get("conclusion") == "success" for run in head_runs):
        return CrockpotDecision("idle_green", tip_branch, tip_sha, "tip HEAD already has a successful CI run")

    failed_head: list[dict[str, Any]] = [run for run in head_runs if run.get("conclusion") == "failure"]

    if failed_head:
        latest_failed = max(failed_head, key=lambda run: int(run["id"]))
        failed_count = _failure_job_count(latest_failed)

        if failed_count is not None and failed_count < min_failure_jobs:
            return CrockpotDecision(
                "idle_partial_failure",
                tip_branch,
                tip_sha,
                f"tip HEAD CI has {failed_count} failing jobs; need at least {min_failure_jobs} before repair",
                run_id=int(latest_failed["id"]),
                run_url=str(latest_failed.get("html_url") or "") or None,
            )

        return CrockpotDecision(
            "launch_repair",
            tip_branch,
            tip_sha,
            "tip HEAD CI failed with enough jobs to repair; launch rc_tip repair agent",
            run_id=int(latest_failed["id"]),
            run_url=str(latest_failed.get("html_url") or "") or None,
        )

    return CrockpotDecision(
        "dispatch_ci",
        tip_branch,
        tip_sha,
        "tip HEAD has no successful or active CI coverage; dispatch full CI",
    )


def count_failed_ci_jobs(jobs: list[dict[str, Any]]) -> int:
    """Count matrix jobs that failed (exclude skipped/cancelled/success)."""
    return sum(1 for job in jobs if job.get("conclusion") == "failure")


def _enrich_failure_job_counts(
    tip_sha: str,
    runs: list[dict[str, Any]],
    *,
    fetch_jobs: Callable[[int], list[dict[str, Any]]],
) -> list[dict[str, Any]]:
    enriched: list[dict[str, Any]] = []

    for run in runs:
        copy = dict(run)

        if (
            copy.get("head_sha") == tip_sha
            and copy.get("conclusion") == "failure"
            and copy.get("failure_job_count") is None
        ):
            copy["failure_job_count"] = count_failed_ci_jobs(fetch_jobs(int(copy["id"])))

        enriched.append(copy)

    return enriched


class RcTipCrockpot:
    """GitHub + Evergreen side effects for one crockpot tick."""

    def __init__(
        self,
        github: GitHubCli,
        *,
        workflow_path: str = CI_WORKFLOW_PATH,
        max_per_day: int = 6,
        model: str = DEFAULT_MODEL,
        min_failure_jobs: int = DEFAULT_MIN_FAILURE_JOBS,
        launcher: Callable[[FailureDigest, LaunchDecision, str], dict[str, str]] | None = None,
    ) -> None:
        self._github = github
        self._workflow_path = workflow_path
        self._max_per_day = max_per_day
        self._model = model
        self._min_failure_jobs = min_failure_jobs
        self._launcher = launcher

    def tick(self, *, apply: bool) -> dict[str, Any]:
        tip_branch = self._resolve_tip_branch()

        if tip_branch is None:
            payload = {"action": "idle", "reason": "no RCn branches found", "apply": apply}
            print(json.dumps(payload, indent=2))
            return payload

        tip_sha = str(self._github.api_json(self._github.repo_path(f"branches/{tip_branch}"))["commit"]["sha"])
        runs = self._enrich_runs_with_failure_counts(tip_sha, self._list_ci_runs(tip_branch))
        decision = decide(
            tip_branch,
            tip_sha,
            runs,
            min_failure_jobs=self._min_failure_jobs,
        )
        result: dict[str, Any] = {**decision.to_dict(), "apply": apply}

        if not apply:
            print(json.dumps(result, indent=2))
            return result

        if decision.action == "dispatch_ci":
            result["dispatched"] = self._dispatch_ci(tip_branch)
        elif decision.action == "launch_repair" and decision.run_id is not None:
            result["launch"] = self._launch_repair(decision.run_id, tip_branch)

        print(json.dumps(result, indent=2))
        return result

    def _resolve_tip_branch(self) -> str | None:
        # matching-refs stays small even when the repo has hundreds of feature branches.
        payload = self._github.api_json(self._github.repo_path("git/matching-refs/heads/RC"))
        names: list[str] = []

        if isinstance(payload, list):
            for item in payload:
                ref = str(item.get("ref") or "")
                prefix = "refs/heads/"

                if ref.startswith(prefix):
                    names.append(ref[len(prefix) :])

        return highest_rc_branch(names)

    def _list_ci_runs(self, tip_branch: str) -> list[dict[str, Any]]:
        path = self._github.repo_path(
            f"actions/workflows/{self._workflow_path}/runs"
            f"?branch={tip_branch}&event=workflow_dispatch&per_page=30"
        )
        return list(self._github.api_json(path).get("workflow_runs") or [])

    def _enrich_runs_with_failure_counts(self, tip_sha: str, runs: list[dict[str, Any]]) -> list[dict[str, Any]]:
        return _enrich_failure_job_counts(tip_sha, runs, fetch_jobs=self._list_jobs_for_run)

    def _list_jobs_for_run(self, run_id: int) -> list[dict[str, Any]]:
        jobs: list[dict[str, Any]] = []
        page = 1

        while True:
            payload = self._github.api_json(
                self._github.repo_path(f"actions/runs/{run_id}/jobs?per_page=100&page={page}")
            )
            batch = list(payload.get("jobs") or [])
            jobs.extend(batch)

            if len(batch) < 100:
                break

            page += 1

        return jobs

    def _dispatch_ci(self, tip_branch: str) -> dict[str, Any]:
        path = self._github.repo_path(f"actions/workflows/{self._workflow_path}/dispatches")
        body = self._github.api_post(path, {"ref": tip_branch})
        return {"ref": tip_branch, "response": body if body else {"ok": True}}

    def _launch_repair(self, run_id: int, tip_branch: str) -> dict[str, Any]:
        digest: FailureDigest = FailureDigestBuilder(self._github).build(run_id)
        state = GitHubStateReader(self._github)
        now = datetime.now(timezone.utc)
        calculator = FingerprintCalculator()
        policy = LaunchPolicy(
            max_per_day=self._max_per_day,
            target_resolver=LaunchTargetResolver(tip_rc_branch=tip_branch),
        )
        decision: LaunchDecision = policy.decide(
            digest=digest,
            fingerprint=calculator.compute(digest),
            family=calculator.family(digest),
            now=now,
            prior=state.prior_work(digest.pull_request_numbers),
            todays_cache_keys=state.todays_launch_cache_keys(now.date()),
        )

        if not decision.launch:
            return {"launched": False, "reason": decision.reason, "decision": decision.to_dict()}

        if self._launcher is not None:
            launched = self._launcher(digest, decision, self._model)
        else:
            api_key = os.environ.get("CURSOR_API_KEY", "")
            client = CloudAgentClient(api_key=api_key, repo_url=f"https://github.com/{self._github.repository}")
            target = LaunchTarget(
                starting_ref=decision.starting_ref,
                delivery_mode=DeliveryMode(decision.delivery_mode),
                lane=Lane(decision.lane or Lane.RC_TIP.value),
            )
            prompt_text = PromptRenderer().render(digest, decision)
            launched = client.launch(prompt_text, self._model, target).to_dict()

        return {"launched": True, "reason": decision.reason, "decision": decision.to_dict(), "agent": launched}


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repository", default=os.environ.get("GITHUB_REPOSITORY", ""), help="owner/name")
    parser.add_argument("--apply", action="store_true", help="dispatch CI / launch agents (default dry-run)")
    parser.add_argument("--max-per-day", type=int, default=int(os.environ.get("EVERGREEN_MAX_PER_DAY", "6")))
    parser.add_argument("--model", default=os.environ.get("EVERGREEN_MODEL", DEFAULT_MODEL))
    parser.add_argument(
        "--min-failure-jobs",
        type=int,
        default=int(os.environ.get("RC_TIP_MIN_FAILURE_JOBS", str(DEFAULT_MIN_FAILURE_JOBS))),
        help="Launch rc_tip repair only when the latest tip-HEAD CI run has at least this many failed jobs",
    )
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)
    repository = args.repository or os.environ.get("GITHUB_REPOSITORY")

    if not repository:
        raise SystemExit("--repository or GITHUB_REPOSITORY is required")

    if os.environ.get("RC_TIP_CROCKPOT_DISABLED", "").strip().lower() in {"1", "true", "yes"}:
        print(json.dumps({"action": "idle", "reason": "RC_TIP_CROCKPOT_DISABLED", "apply": False}, indent=2))
        return 0

    crockpot = RcTipCrockpot(
        GitHubCli(repository),
        max_per_day=args.max_per_day,
        model=args.model,
        min_failure_jobs=args.min_failure_jobs,
    )
    crockpot.tick(apply=args.apply)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
