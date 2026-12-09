#!/usr/bin/env python3
"""Guardrail: golden-cohort nightly keeps honest job ids and PR vs nightly split."""

from __future__ import annotations

import re
import sys
from pathlib import Path

from check_workflow_pull_request_branches import on_trigger_keys


PR_SKIP_MARKER = "github.event_name != 'pull_request'"

# Heavy nightly/eval jobs must not consume the PR hot path.
PR_SKIP_JOBS: tuple[str, ...] = (
    "cohort-contract",
    "cohort-faithfulness-phase-b-warn",
    "cohort-rag-live-model-faithfulness",
    "cohort-simulator-drift",
    "cohort-authority-contract",
    "cohort-real-mode-eval-corpus",
)

AUTHORITY_JOB_ID = "cohort-authority-contract"

# Existing Authority evidence tests. The nightly job runs these and does not re-lock cohort.json.
AUTHORITY_CONTRACT_CASES: tuple[str, ...] = (
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests.Pinned_app_and_database_are_reported_without_claiming_coverage_or_missing_sql",
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests.Missing_optional_inventory_holds_the_named_check_without_inventing_a_finding",
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests.Missing_policy_required_inventory_fails_before_a_manifest_can_be_sealed",
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests.Pinned_typed_inventory_produces_a_scoped_cited_finding_and_verified_seal",
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests.Golden_brief_commits_requested_target_platforms_without_observed_inventory",
)

# The gate still runs on the nightly schedule. Pull-request runs of the same job id live in ci.yml.
PR_KEEP_JOBS: tuple[str, ...] = ("cohort-real-llm-gate",)

_JOB_HEADER = re.compile(r"^  ([a-z0-9-]+):\s*$")
_JOB_LEVEL_IF = re.compile(r"^    if:")
_CONCURRENCY_GROUP = re.compile(r"^  group:\s*(.+)$")
_CONCURRENCY_CANCEL = re.compile(r"^  cancel-in-progress:\s*true\s*$")

# Workflow-level group must be PR-aware (PR number) with a ref fallback.
EXPECTED_CONCURRENCY_GROUP = (
    "golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}"
)


def _normalize_newlines(text: str) -> str:
    """Treat CRLF and lone CR as LF so Windows checkouts parse the same as LF."""
    return text.replace("\r\n", "\n").replace("\r", "\n")


def _job_blocks(text: str) -> dict[str, str]:
    """Split the ``jobs:`` section into job-id -> job body (through the next job)."""
    blocks: dict[str, str] = {}
    current: str | None = None
    lines: list[str] = []
    in_jobs = False

    for line in text.splitlines(keepends=True):
        if not in_jobs:
            if line.rstrip("\r\n") == "jobs:":
                in_jobs = True

            continue

        match = _JOB_HEADER.match(line)

        if match is not None:
            if current is not None:
                blocks[current] = "".join(lines)

            current = match.group(1)
            lines = [line]
            continue

        if current is not None:
            lines.append(line)

    if current is not None:
        blocks[current] = "".join(lines)

    return blocks


def _job_level_if_text(job_body: str) -> str:
    """Return the job-level ``if:`` expression (possibly multiline), else empty."""
    body_lines = job_body.splitlines()
    collected: list[str] = []
    capturing = False

    for line in body_lines[1:]:
        if not capturing:
            if _JOB_LEVEL_IF.match(line):
                capturing = True
                collected.append(line)
            continue

        if line.startswith("      ") or line.strip() == "":
            collected.append(line)
            continue

        break

    return "\n".join(line.split("#", 1)[0] for line in collected)


def _workflow_level_concurrency_block(text: str) -> str:
    """Return the top-level ``concurrency:`` mapping, ignoring job-level keys."""
    collected: list[str] = []
    capturing = False

    for line in text.splitlines():
        if not capturing:
            if line == "concurrency:":
                capturing = True
                collected.append(line)

            continue

        if line.startswith("  ") or line.strip() == "":
            collected.append(line)
            continue

        break

    return "\n".join(collected)


def _concurrency_errors(text: str) -> list[str]:
    """Require the workflow-level concurrency block, not a substring of the workflow name."""
    block = _workflow_level_concurrency_block(text)
    errors: list[str] = []

    if not block:
        return [
            "golden-cohort-nightly.yml missing top-level concurrency: block "
            f"(group: {EXPECTED_CONCURRENCY_GROUP} with cancel-in-progress: true)"
        ]

    group_value: str | None = None
    cancel_ok = False

    for line in block.splitlines():
        group_match = _CONCURRENCY_GROUP.match(line)

        if group_match is not None:
            group_value = group_match.group(1).strip().strip("\"'")

        if _CONCURRENCY_CANCEL.match(line):
            cancel_ok = True

    if group_value != EXPECTED_CONCURRENCY_GROUP:
        errors.append(
            "golden-cohort-nightly.yml concurrency.group must be "
            f"{EXPECTED_CONCURRENCY_GROUP} (found {group_value!r})"
        )

    if not cancel_ok:
        errors.append(
            "golden-cohort-nightly.yml concurrency.cancel-in-progress must be true "
            "on the workflow-level concurrency block"
        )

    return errors


def check_workflow_text(text: str) -> list[str]:
    text = _normalize_newlines(text)
    errors: list[str] = []

    if "cohort-real-llm-preflight:" in text:
        errors.append(
            "golden-cohort-nightly.yml regressed to cohort-real-llm-preflight; "
            "use cohort-real-llm-gate for branch-protection check name parity."
        )

    if "cohort-real-llm-gate:" not in text:
        errors.append("golden-cohort-nightly.yml missing cohort-real-llm-gate job")

    errors.extend(_concurrency_errors(text))

    blocks = _job_blocks(text)

    for job_id in PR_SKIP_JOBS:
        body = blocks.get(job_id)

        if body is None:
            errors.append(f"golden-cohort-nightly.yml missing job {job_id}")
            continue

        if PR_SKIP_MARKER not in _job_level_if_text(body):
            errors.append(
                f"{job_id} must skip pull_request ({PR_SKIP_MARKER} on the job-level if:)"
            )

    for job_id in PR_KEEP_JOBS:
        body = blocks.get(job_id)

        if body is None:
            errors.append(f"golden-cohort-nightly.yml missing job {job_id}")
            continue

        if PR_SKIP_MARKER in _job_level_if_text(body):
            errors.append(
                f"{job_id} must stay runnable on schedule and workflow_dispatch "
                "(do not add the pull_request skip)"
            )

    return errors


def nightly_trigger_errors(text: str) -> list[str]:
    """The nightly file keeps the gate job for the schedule. CI owns the pull-request run."""
    keys = on_trigger_keys(text)

    if "pull_request" in keys or "merge_group" in keys:
        return [
            "golden-cohort-nightly.yml must not register pull_request or merge_group; "
            "cohort-real-llm-gate runs in ci.yml"
        ]

    return []


def check_authority_contract_job(job_body: str, allowlist_text: str) -> list[str]:
    """Require the Authority nightly job to run the named cases and leave the Simulator lock alone."""
    errors: list[str] = []

    if not job_body:
        return [f"golden-cohort-nightly.yml missing job {AUTHORITY_JOB_ID}"]

    if "run_disposable_api_sql_smoke.sh" not in job_body:
        errors.append(
            f"{AUTHORITY_JOB_ID} must run scripts/ci/run_disposable_api_sql_smoke.sh"
        )

    if "lock-baseline" in job_body or "cohort.json" in job_body:
        errors.append(f"{AUTHORITY_JOB_ID} must leave the Simulator lock untouched")

    allowlist = {line.strip() for line in allowlist_text.splitlines() if line.strip()}

    for case in AUTHORITY_CONTRACT_CASES:
        if case not in job_body:
            errors.append(f"{AUTHORITY_JOB_ID} missing Authority case {case}")

        if case not in allowlist:
            errors.append(f"{case} is not in scripts/ci/focused-api-sql-cases.txt")

    return errors


def main() -> int:
    root = Path(__file__).resolve().parents[2]
    path = root / ".github" / "workflows" / "golden-cohort-nightly.yml"
    workflow = _normalize_newlines(path.read_text(encoding="utf-8"))
    errors = check_workflow_text(workflow)
    errors.extend(nightly_trigger_errors(workflow))
    ci_workflow = _normalize_newlines(
        (root / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
    )

    if "\n  cohort-real-llm-gate:\n" not in f"\n{ci_workflow}":
        errors.append("ci.yml missing cohort-real-llm-gate job")

    allowlist = (root / "scripts" / "ci" / "focused-api-sql-cases.txt").read_text(encoding="utf-8")
    errors.extend(
        check_authority_contract_job(_job_blocks(workflow).get(AUTHORITY_JOB_ID, ""), allowlist)
    )

    for message in errors:
        print(f"::error::{message}")

    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
