#!/usr/bin/env python3
"""Report elapsed runner minutes from GitHub Actions jobs (not billed minutes)."""
import argparse
import collections
import datetime as dt
from email.parser import HeaderParser
import itertools
import json
import math
import os
from pathlib import Path
import re
import subprocess
import sys
import time
from urllib.parse import urlencode

MAX_ATTEMPTS = 3
REQUEST_TIMEOUT_SECONDS = 30
RUN_SEARCH_LIMIT = 1000  # GitHub caps filtered workflow-run searches.
MAX_RETRY_DELAY_SECONDS = 60
TRANSIENT_STATUSES = {408, 500, 502, 503, 504}
PUSH_CORSET_PATH = ".github/workflows/ui-typecheck-on-push.yml"
PUSH_CORSET_METRICS = {
    "run_to_scan_created_seconds": "Run creation to gitleaks job creation",
    "scan_queue_seconds": "Gitleaks job creation to runner start",
    "scan_execution_seconds": "Gitleaks execution",
    "scan_to_build_start_seconds": "Gitleaks completion to production-build start",
    "build_queue_seconds": "Production-build job creation to runner start",
    "build_execution_seconds": "Production-build execution",
}
TRANSIENT_NETWORK_ERROR = re.compile(
    r"unexpected EOF|: EOF\s*$|connection reset|connection refused|broken pipe|"
    r"i/o timeout|TLS handshake timeout|temporary failure in name resolution|server misbehaving",
    re.IGNORECASE,
)


class CollectionError(Exception):
    """Contains only report-generated text and validated numeric metadata."""


class RunSearchLimit(CollectionError):
    """A run search hit the filtered API result cap and must be split."""


def numeric_header(headers, name):
    value = headers.get(name, "").strip()
    return int(value) if re.fullmatch(r"[0-9]{1,16}", value) else None


def retry_delay(status, headers, error_text, attempt):
    backoff = 2 ** (attempt - 1)
    retry_after = numeric_header(headers, "Retry-After")
    if status in (403, 429):
        remaining = numeric_header(headers, "X-RateLimit-Remaining")
        secondary = re.search(r"secondary rate limit|abuse detection", error_text, re.I)
        if status == 403 and remaining != 0 and retry_after is None and not secondary:
            return None
        if remaining == 0:
            reset = numeric_header(headers, "X-RateLimit-Reset")
            if reset is None:
                return None
            return max(backoff, retry_after or 0, math.ceil(reset - time.time()))
        return max(backoff, retry_after if retry_after is not None else 60 * backoff)
    if status in TRANSIENT_STATUSES:
        return max(backoff, retry_after or 0)
    if status is None and TRANSIENT_NETWORK_ERROR.search(error_text):
        return backoff
    return None


def api_page(endpoint, context):
    for attempt in range(1, MAX_ATTEMPTS + 1):
        try:
            result = subprocess.run(
                ["gh", "api", "--method", "GET", "--include", endpoint],
                capture_output=True, text=True, errors="replace",
                timeout=REQUEST_TIMEOUT_SECONDS, env=dict(os.environ, GH_DEBUG=""),
            )
        except subprocess.TimeoutExpired:
            reason, delay = "request timed out", 2 ** (attempt - 1)
        except OSError:
            raise CollectionError(f"{context}: could not start GitHub CLI") from None
        else:
            parts = re.split(r"\r?\n\r?\n", result.stdout, maxsplit=1)
            raw_headers = parts[0]
            body = parts[1] if len(parts) == 2 else ""

            header_lines_list = raw_headers.splitlines()
            status_line = header_lines_list[0] if header_lines_list else ""
            header_lines = "\n".join(header_lines_list[1:]) if len(header_lines_list) > 1 else ""

            status_match = re.match(r"HTTP/\S+ ([0-9]{3})(?:\s|$)", status_line)
            headers = HeaderParser().parsestr(header_lines if status_match else "")
            status = int(status_match[1]) if status_match else None
            if result.returncode == 0 and status == 200:
                try:
                    next_page = any(
                        re.search(r';\s*rel="next"', link)
                        for link in headers.get_all("Link", [])
                    )
                    return json.loads(body), next_page
                except ValueError:
                    raise CollectionError(f"{context}: invalid API JSON") from None
            # Some CLI failures provide only stderr. Never emit it or the response body.
            if status is None:
                match = re.search(r"\(HTTP ([0-9]{3})\)", result.stderr)
                status = int(match[1]) if match else None
            reason = f"HTTP {status}" if status is not None else f"GitHub CLI exit {result.returncode}"
            delay = retry_delay(status, headers, result.stderr + body, attempt)

        message = f"{context}: {reason} (attempt {attempt}/{MAX_ATTEMPTS})"
        if delay is None or attempt == MAX_ATTEMPTS:
            raise CollectionError(message)
        if delay > MAX_RETRY_DELAY_SECONDS:
            raise CollectionError(f"{message}; required wait exceeds {MAX_RETRY_DELAY_SECONDS}s")
        print(f"{message}; retrying in {delay}s", file=sys.stderr)
        time.sleep(delay)


def collect_pages(endpoint, field, context):
    expected = None
    items = {}
    for page in itertools.count(1):
        payload, has_next = api_page(f"{endpoint}&per_page=100&page={page}", f"{context}, page {page}")
        count = payload.get("total_count") if isinstance(payload, dict) else None
        rows = payload.get(field) if isinstance(payload, dict) else None
        if type(count) is not int or count < 0 or not isinstance(rows, list):
            raise CollectionError(f"{context}, page {page}: invalid API count or item list")
        if expected is None:
            expected = count
            if field == "workflow_runs" and expected >= RUN_SEARCH_LIMIT:
                raise RunSearchLimit(f"{context}: cannot verify completeness at the {RUN_SEARCH_LIMIT}-run API limit")
        elif count != expected:
            raise CollectionError(f"{context}, page {page}: expected count changed from {expected} to {count}")
        for row in rows:
            item_id = row.get("id") if isinstance(row, dict) else None
            if type(item_id) is not int or item_id <= 0:
                raise CollectionError(f"{context}, page {page}: invalid item ID")
            if item_id in items:
                raise CollectionError(f"{context}, page {page}: duplicate item ID {item_id}")
            items[item_id] = row
        if not has_next:
            break
        if not rows or len(items) >= expected:
            raise CollectionError(f"{context}, page {page}: inconsistent pagination")
    if len(items) != expected:
        raise CollectionError(f"{context}: expected {expected}, collected {len(items)} unique items")
    return expected, items


def timestamp(value):
    return dt.datetime.fromisoformat(value.replace("Z", "+00:00"))

def summarize(jobs):
    totals = collections.defaultdict(lambda: {"jobs": 0, "elapsed_minutes": 0.0, "rounded_minutes": 0, "canceled": 0, "unknown_duration": 0})
    for job in jobs:
        labels = job.get("labels") or []
        runner = next((label for label in labels if label.startswith(("ubuntu-", "windows-", "macos-"))), "unknown")
        if "self-hosted" in labels:
            runner = "self-hosted"
        row = totals[runner]
        row["jobs"] += 1
        row["canceled"] += int(job.get("conclusion") == "cancelled")
        start, end = job.get("started_at"), job.get("completed_at")
        if not start or not end or job.get("status") != "completed" or job.get("conclusion") == "skipped":
            row["unknown_duration"] += 1
            continue
        seconds = (timestamp(end) - timestamp(start)).total_seconds()
        if seconds < 0:
            row["unknown_duration"] += 1
            continue
        row["elapsed_minutes"] += seconds / 60
        row["rounded_minutes"] += math.ceil(seconds / 60)
    return dict(totals)


def elapsed_seconds(start, end):
    if not start or not end:
        return None
    try:
        seconds = (timestamp(end) - timestamp(start)).total_seconds()
    except (AttributeError, ValueError, TypeError):
        return None
    return int(seconds) if seconds >= 0 else None


def push_corset_scheduling(run, jobs):
    """Use only the latest attempt; a partial rerun may not include the scan."""
    if run.get("path") != PUSH_CORSET_PATH or run.get("event") != "push":
        return None
    attempt = run.get("run_attempt")
    if type(attempt) is not int or attempt < 1:
        return None
    jobs = [job for job in jobs if job.get("run_attempt") == attempt]

    def job_with_runner(name):
        matches = [job for job in jobs if job.get("name") == name]
        if len(matches) == 1 and matches[0].get("runner_id") and matches[0].get("conclusion") != "skipped":
            return matches[0]
        return {}

    scan = job_with_runner("Security: gitleaks (secret scan)")
    build = job_with_runner("Operator UI: jwt-bearer production build (blocking)")
    return {
        "head_sha": run.get("head_sha"),
        "branch": run.get("head_branch"),
        "attempt": attempt,
        "conclusion": run.get("conclusion"),
        "latest_attempt_job_records": len(jobs),
        "run_to_scan_created_seconds": elapsed_seconds(
            run.get("created_at") if attempt == 1 else None, scan.get("created_at")
        ),
        "scan_queue_seconds": elapsed_seconds(scan.get("created_at"), scan.get("started_at")),
        "scan_execution_seconds": elapsed_seconds(scan.get("started_at"), scan.get("completed_at")),
        "scan_to_build_start_seconds": elapsed_seconds(scan.get("completed_at"), build.get("started_at")),
        "build_queue_seconds": elapsed_seconds(build.get("created_at"), build.get("started_at")),
        "build_execution_seconds": elapsed_seconds(build.get("started_at"), build.get("completed_at")),
    }


def run_report(repo, run_id, *, run=None):
    expected, jobs = collect_pages(
        f"repos/{repo}/actions/runs/{run_id}/jobs?filter=all", "jobs", f"jobs for run {run_id}"
    )
    try:
        totals = summarize(jobs.values())
    except (AttributeError, ValueError, TypeError):
        raise CollectionError(f"jobs for run {run_id}: invalid job metadata") from None
    report = {"run_id": str(run_id), "jobs_expected": expected, "jobs_collected": len(jobs),
              "runner_minutes_by_label": totals,
              "note": "Runner utilization only, not billed usage. Unfinished jobs excluded from duration."}
    if run is not None:
        scheduling = push_corset_scheduling(run, jobs.values())
        if scheduling is not None:
            report["push_corset_scheduling"] = scheduling
    return report


def write_atomic(path, text):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(text, encoding="utf-8")
    temporary.replace(path)


def utc_text(value):
    return value.astimezone(dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def collect_runs(repo, since, until):
    """Enumerate disjoint UTC-second windows so no filtered search exceeds the API cap."""
    def collect(start, end):
        created = f"{start:%Y-%m-%dT%H:%M:%SZ}..{end:%Y-%m-%dT%H:%M:%SZ}"
        query = urlencode({"status": "completed", "created": created})
        try:
            _, runs = collect_pages(
                f"repos/{repo}/actions/runs?{query}", "workflow_runs", f"completed runs {created}"
            )
        except RunSearchLimit:
            seconds = (end - start) // dt.timedelta(seconds=1)
            if seconds == 0:
                raise
            split = start + dt.timedelta(seconds=seconds // 2)
            collect(start, split)
            collect(split + dt.timedelta(seconds=1), end)
            return
        overlap = seen.keys() & runs.keys()
        if overlap:
            raise CollectionError(f"completed runs {created}: duplicate ID across windows: {min(overlap)}")
        seen.update(runs)

    if since > until:
        raise CollectionError("report start is later than report end")
    seen = {}
    collect(since, until)
    return seen


def require_job_request_budget(run_count):
    if run_count == 0:
        return
    limits, _ = api_page("rate_limit", "job request budget")
    try:
        remaining = limits["resources"]["core"]["remaining"]
    except (KeyError, TypeError):
        remaining = None
    if type(remaining) is not int or remaining < 0:
        raise CollectionError("job request budget: invalid remaining request count")
    # Each run needs at least one REST request. Pagination, retries and other
    # users of the token can still exhaust the budget after a successful check.
    if remaining < run_count:
        raise CollectionError(
            f"job request budget: at least {run_count} requests required, {remaining} remaining; "
            "no job requests started"
        )


def collect_window(repo, since, directory, *, until=None):
    directory.mkdir(parents=True, exist_ok=True)
    if (directory / "run-ids.txt").exists() or any(directory.glob("*.json")):
        raise CollectionError("output directory already contains report data")
    if until is None:
        until = dt.datetime.now(dt.timezone.utc)
    since = since.astimezone(dt.timezone.utc) if since.tzinfo else since.replace(tzinfo=dt.timezone.utc)
    until = until.astimezone(dt.timezone.utc) if until.tzinfo else until.replace(tzinfo=dt.timezone.utc)
    runs = collect_runs(repo, since.replace(microsecond=0), until.replace(microsecond=0))
    run_ids = sorted(runs)
    # A missing manifest means enumeration did not complete, not that there were zero runs.
    write_atomic(directory / "window.txt", f"{utc_text(since)}\n{utc_text(until)}\n")
    write_atomic(directory / "run-ids.txt", "".join(f"{run_id}\n" for run_id in run_ids))
    require_job_request_budget(len(run_ids))
    for run_id in run_ids:
        rendered = json.dumps(run_report(repo, run_id, run=runs[run_id]), indent=2)
        write_atomic(directory / f"{run_id}.json", rendered + "\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", required=True)
    selection = parser.add_mutually_exclusive_group(required=True)
    selection.add_argument("--run-id", type=int)
    selection.add_argument("--since")
    parser.add_argument("--until")
    parser.add_argument("--json-out", type=Path)
    parser.add_argument("--directory", type=Path)
    args = parser.parse_args()
    if args.since is not None:
        if args.directory is None or args.json_out is not None:
            parser.error("--since requires --directory and cannot be used with --json-out")
        try:
            since = dt.datetime.strptime(args.since, "%Y-%m-%dT%H:%M:%SZ")
        except ValueError:
            parser.error("--since must use UTC YYYY-MM-DDTHH:MM:SSZ")
        if args.until is not None:
            try:
                until = dt.datetime.strptime(args.until, "%Y-%m-%dT%H:%M:%SZ")
            except ValueError:
                parser.error("--until must use UTC YYYY-MM-DDTHH:MM:SSZ")
        else:
            until = None
    elif args.run_id <= 0 or args.directory is not None:
        parser.error("--run-id must be positive and cannot be used with --directory")
    elif args.until is not None:
        parser.error("--until requires --since")
    if not re.fullmatch(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+", args.repo):
        parser.error("--repo must be owner/name")
    try:
        if args.since is not None:
            collect_window(args.repo, since, args.directory, until=until)
        else:
            rendered = json.dumps(run_report(args.repo, args.run_id), indent=2)
            if args.json_out:
                write_atomic(args.json_out, rendered + "\n")
            print(rendered)
    except CollectionError as error:
        print(f"Runner utilization collection failed: {error}", file=sys.stderr)
        return 1
    except OSError:
        print("Runner utilization collection failed: could not write report data", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
