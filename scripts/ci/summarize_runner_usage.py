#!/usr/bin/env python3
"""Aggregate verified per-workflow runner utilization reports, not bills."""
import argparse
import collections
import datetime as dt
from html import escape
import json
import math
from pathlib import Path
import re
from statistics import median
import sys

from report_runner_minutes import PUSH_CORSET_METRICS

RUN_ID = re.compile(r"[1-9][0-9]*")
METRICS = {"jobs", "elapsed_minutes", "rounded_minutes", "canceled", "unknown_duration"}


def aggregate(reports):
    totals = collections.defaultdict(lambda: collections.Counter())
    seen = set()
    for report in reports:
        run_id = report["run_id"]
        if run_id in seen:
            raise ValueError(f"duplicate run: {run_id}")
        seen.add(run_id)
        for runner, values in report["runner_minutes_by_label"].items():
            totals[runner].update(values)
    return len(seen), dict(totals)


def expected_runs(directory):
    ids = (directory / "run-ids.txt").read_text(encoding="utf-8").splitlines()
    if any(not RUN_ID.fullmatch(run_id) for run_id in ids) or len(set(ids)) != len(ids):
        raise ValueError("invalid run manifest")
    return set(ids)


def report_window(directory):
    values = (directory / "window.txt").read_text(encoding="utf-8").splitlines()
    if len(values) != 2:
        raise ValueError("invalid report window")
    try:
        start, end = (dt.datetime.strptime(value, "%Y-%m-%dT%H:%M:%SZ") for value in values)
    except ValueError:
        raise ValueError("invalid report window") from None
    if start > end:
        raise ValueError("invalid report window")
    return values


def verified_report(path, run_id):
    report = json.loads(path.read_text(encoding="utf-8"))
    expected = report["jobs_expected"]
    collected = report["jobs_collected"]
    rows = report["runner_minutes_by_label"]
    for row in rows.values():
        if row.keys() != METRICS or any(
            type(value) not in (int, float) or not math.isfinite(value) or value < 0
            for value in row.values()
        ):
            raise ValueError("invalid utilization metrics")
    if (str(report["run_id"]) != run_id or type(expected) is not int or expected < 0
            or type(collected) is not int or expected != collected
            or any(type(row["jobs"]) is not int for row in rows.values())
            or sum(row["jobs"] for row in rows.values()) != collected):
        raise ValueError("unverified run report")
    scheduling = report.get("push_corset_scheduling")
    if scheduling is not None:
        if (not isinstance(scheduling, dict)
                or not isinstance(scheduling.get("conclusion"), str)
                or type(scheduling.get("latest_attempt_job_records")) is not int
                or not 0 <= scheduling["latest_attempt_job_records"] <= collected
                or any(key not in scheduling or (scheduling[key] is not None and
                       (type(scheduling[key]) is not int or scheduling[key] < 0))
                       for key in PUSH_CORSET_METRICS)):
            raise ValueError("invalid push scheduling metrics")
    return report


def print_push_corset_scheduling(reports):
    rows = [
        row for report in reports
        if (row := report.get("push_corset_scheduling")) and row.get("branch") == "master"
    ]
    if not rows:
        return
    canceled = sum(row["conclusion"] == "cancelled" and row["latest_attempt_job_records"] == 0 for row in rows)
    print("\n## Master push corset scheduling")
    print(f"\nCompleted runs: {len(rows)}. Canceled with no job records in the latest attempt: {canceled}.")
    print("Latest attempt only. Missing timings are excluded; counts are shown. Intervals are not additive or billable.")
    print()
    print("| Interval | Samples | Median seconds | P90 seconds |")
    print("|---|---:|---:|---:|")
    for key, label in PUSH_CORSET_METRICS.items():
        values = sorted(row[key] for row in rows if row[key] is not None)
        if values:
            p90 = values[math.ceil(0.9 * len(values)) - 1]
            print(f"| {label} | {len(values)} | {median(values):g} | {p90} |")
        else:
            print(f"| {label} | 0 | — | — |")


def summarize_directory(directory):
    try:
        expected = expected_runs(directory)
        window_start, window_end = report_window(directory)
    except (OSError, ValueError):
        print("## Runner utilization — incomplete\n")
        print("Expected workflow runs unavailable because the run manifest or report window is missing or invalid.")
        return 1

    paths = {path.stem: path for path in directory.glob("*.json")}
    missing = expected - paths.keys()
    unexpected = paths.keys() - expected
    invalid = set()
    reports = []
    for run_id in sorted(expected & paths.keys()):
        try:
            reports.append(verified_report(paths[run_id], run_id))
        except (OSError, ValueError, TypeError, KeyError, AttributeError, OverflowError):
            invalid.add(run_id)
    count = len(reports)
    if missing or unexpected or invalid:
        print("## Runner utilization — incomplete\n")
        print(f"Workflow runs expected: {len(expected)}. Collected and verified: {count}. Totals withheld.")
        if missing:
            print(f"\nMissing run reports ({len(missing)}): {', '.join(sorted(missing)[:10])}.")
        if invalid:
            print(f"\nInvalid run reports ({len(invalid)}): {', '.join(sorted(invalid)[:10])}.")
        if unexpected:
            print(f"\nUnexpected report files: {len(unexpected)}.")
        return 1

    _, totals = aggregate(reports)
    print("## Runner utilization — completed workflow runs in a bounded UTC window")
    print()
    print(f"Window: `{window_start}` through `{window_end}` (inclusive).")
    print()
    print(f"Workflow runs expected: {len(expected)}. Collected and verified: {count}.")
    expected_jobs = sum(report["jobs_expected"] for report in reports)
    collected_jobs = sum(report["jobs_collected"] for report in reports)
    print(f"Jobs expected: {expected_jobs}. Collected and verified: {collected_jobs}. Includes all reported attempts.")
    print()
    print("| Runner label | Jobs | Elapsed minutes | Rounded job minutes | Canceled jobs | Unknown duration |")
    print("|---|---:|---:|---:|---:|---:|")
    for label, row in sorted(totals.items()):
        label = escape(" ".join(label.splitlines())).replace("|", "&#124;")
        print(f"| {label} | {row['jobs']} | {row['elapsed_minutes']:.2f} | {row['rounded_minutes']} | {row['canceled']} | {row['unknown_duration']} |")
    print()
    print("Estimates exclude unfinished jobs and jobs without usable timestamps. Not billed usage or a dollar estimate.")
    print_push_corset_scheduling(reports)
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    return summarize_directory(args.directory)


if __name__ == "__main__":
    sys.exit(main())
