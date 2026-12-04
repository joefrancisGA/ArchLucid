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


def decide(
    tip_branch: str,
    tip_sha: str,
    runs: list[dict[str, Any]],
    *,
    stale_queued_minutes: int = 180,
    now: datetime | None = None,
) -> CrockpotDecision:
    """Pure policy over tip HEAD and recent CI workflow_dispatch runs on that branch."""
    if not tip_branch or not tip_sha:
        return CrockpotDecision("idle", tip_branch or "", tip_sha or "", "tip branch or sha missing")

    clock: datetime = now or datetime.now(timezone.utc)
    active: list[dict[str, Any]] = [run for run in runs if run.get("status") in ACTIVE_STATUSES]

    if active:
        oldest = min(active, key=lambda run: str(run.get("created_at") or ""))
        created_at = _parse_github_time(str(oldest.get("created_at") or ""))

        if (
            oldest.get("status") == "queued"
            and created_at is not None
            and (clock - created_at).total_seconds() >= stale_queued_minutes * 60
        ):
            return CrockpotDecision(
                "cancel_stale_queued",
                tip_branch,
                tip_sha,
                f"CI run queued longer than {stale_queued_minutes} minutes",
                run_id=int(oldest["id"]),
                run_url=str(oldest.get("html_url") or "") or None,
            )

        return CrockpotDecision(
            "wait",
            tip_branch,
            tip_sha,
            "CI already active on tip branch",
            run_id=int(active[0]["id"]),
            run_url=str(active[0].get("html_url") or "") or None,
        )

    head_runs: list[dict[str, Any]] = [run for run in runs if run.get("head_sha") == tip_sha]

    if any(run.get("conclusion") == "success" for run in head_runs):
        return CrockpotDecision("idle_green", tip_branch, tip_sha, "tip HEAD already has a successful CI run")

    failed_head: list[dict[str, Any]] = [run for run in head_runs if run.get("conclusion") == "failure"]

    if failed_head:
        latest_failed = max(failed_head, key=lambda run: int(run["id"]))
        return CrockpotDecision(
            "launch_repair",
            tip_branch,
            tip_sha,
            "tip HEAD CI failed; launch rc_tip repair agent",
            run_id=int(latest_failed["id"]),
            run_url=str(latest_failed.get("html_url") or "") or None,
        )

    return CrockpotDecision(
        "dispatch_ci",
        tip_branch,
        tip_sha,
        "tip HEAD has no successful or active CI coverage; dispatch full CI",
    )


def _parse_github_time(value: str) -> datetime | None:
    if not value:
        return None

    try:
        return datetime.fromisoformat(value.replace("Z", "+00:00"))
    except ValueError:
        return None


class RcTipCrockpot:
    """GitHub + Evergreen side effects for one crockpot tick."""

    def __init__(
        self,
        github: GitHubCli,
        *,
        workflow_path: str = CI_WORKFLOW_PATH,
        max_per_day: int = 6,
        model: str = DEFAULT_MODEL,
        stale_queued_minutes: int = 180,
        launcher: Callable[[FailureDigest, LaunchDecision, str], dict[str, str]] | None = None,
    ) -> None:
        self._github = github
        self._workflow_path = workflow_path
        self._max_per_day = max_per_day
        self._model = model
        self._stale_queued_minutes = stale_queued_minutes
        self._launcher = launcher

    def tick(self, *, apply: bool) -> dict[str, Any]:
        tip_branch = self._resolve_tip_branch()

        if tip_branch is None:
            payload = {"action": "idle", "reason": "no RCn branches found", "apply": apply}
            print(json.dumps(payload, indent=2))
            return payload

        tip_sha = str(self._github.api_json(self._github.repo_path(f"branches/{tip_branch}"))["commit"]["sha"])
        runs = self._list_ci_runs(tip_branch)
        decision = decide(
            tip_branch,
            tip_sha,
            runs,
            stale_queued_minutes=self._stale_queued_minutes,
        )
        result: dict[str, Any] = {**decision.to_dict(), "apply": apply}

        if not apply:
            print(json.dumps(result, indent=2))
            return result

        if decision.action == "dispatch_ci":
            result["dispatched"] = self._dispatch_ci(tip_branch)
        elif decision.action == "cancel_stale_queued" and decision.run_id is not None:
            self._github.api_post(self._github.repo_path(f"actions/runs/{decision.run_id}/cancel"), {})
            result["cancelled_run_id"] = decision.run_id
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
        "--stale-queued-minutes",
        type=int,
        default=int(os.environ.get("RC_TIP_STALE_QUEUED_MINUTES", "180")),
        help="Cancel and re-dispatch tip CI stuck in queued longer than this",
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
        stale_queued_minutes=args.stale_queued_minutes,
    )
    crockpot.tick(apply=args.apply)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
