"""Summarize an approved, pinned FND-073 aggregate telemetry export offline."""
import argparse
from datetime import datetime
import json
import math
from pathlib import Path
import re

LATENCY_BUDGET_MS = 250
OPERATIONS = {
    "admit": {"allowed", "blocked", "recovery_probe", "not_enforcing", "error", "canceled"},
    "adjudicate": {"processed", "quarantined", "recovered", "reopened", "error", "canceled"},
}
BACKENDS = {"process", "durable"}
UTC = re.compile(r"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z")
SHA = re.compile(r"[0-9a-f]{40}")
MAX_INPUT_BYTES = 100_000


class EvidenceError(ValueError):
    pass


def check(condition, reason):
    if not condition:
        raise EvidenceError(reason)


def keys(obj, expect, reason):
    check(type(obj) is dict and obj.keys() == set(expect.split()), reason)


def number(value):
    return (type(value) in (int, float) and 0 <= value <= 1e15 and math.isfinite(value))


def utc(value):
    check(type(value) is str and UTC.fullmatch(value), "invalid_utc_window")
    try:
        return datetime.fromisoformat(value.replace("Z", "+00:00"))
    except ValueError:
        raise EvidenceError("invalid_utc_window") from None


def histogram(row):
    count, buckets = row["count"], row["buckets"]
    check(number(count) and type(buckets) is list and 2 <= len(buckets) <= 128, "invalid_histogram")
    lower, previous = -1, 0
    for i, bucket in enumerate(buckets):
        check(type(bucket) is list and len(bucket) == 2, "invalid_bucket")
        boundary, cumulative = bucket
        check(number(cumulative) and previous <= cumulative, "invalid_bucket_count")
        if i == len(buckets) - 1:
            check(boundary == "+Inf" and math.isclose(cumulative, count, rel_tol=1e-9, abs_tol=0.0),
                  "histogram_count_mismatch")
        else:
            check(number(boundary) and boundary > lower, "invalid_bucket_bounds")
            lower = boundary
        previous = cumulative
    return count, buckets


def quantile(total, buckets, fraction):
    lower, previous = 0, 0
    for upper, count in buckets:
        if count > previous and count >= total * fraction:
            if upper == "+Inf":
                return {"lower_ms": lower, "upper_ms": None, "estimate_ms": None}
            # Standard linear interpolation is an estimate. Only the bucket bounds
            # establish on which side of the budget the observations lie.
            portion = (total * fraction - previous) / (count - previous)
            return {
                "lower_ms": lower,
                "upper_ms": upper,
                "estimate_ms": round(lower + portion * (upper - lower), 3),
            }
        lower, previous = upper, count
    raise EvidenceError("histogram_count_mismatch")


def review_summary(review):
    keys(review, "distinct reviewed confirmed_false unresolved", "review_shape")
    distinct, reviewed, false, unresolved = (review[key] for key in ("distinct", "reviewed", "confirmed_false", "unresolved"))
    check(all(type(n) is int and 0 <= n <= 10**15 for n in (distinct, reviewed, false, unresolved))
          and false + unresolved <= reviewed <= distinct, "review_count_mismatch")
    return {
        **review,
        "review_coverage": reviewed / distinct if distinct else None,
        "reviewed_cohort_false_fraction_bounds": [false / reviewed, (false + unresolved) / reviewed] if reviewed else None,
    }


def summarize(data):
    keys(data, "schema_version revision deployment start_utc end_utc scrapes_complete quarantine_enforced backends latency quarantine_review",
         "observation_shape")
    check(type(data["schema_version"]) is int and data["schema_version"] == 1
          and type(data["revision"]) is str and SHA.fullmatch(data["revision"])
          and type(data["deployment"]) is str and re.fullmatch(r"[a-z0-9][a-z0-9_-]{0,47}", data["deployment"]),
          "deployment_pin")
    check(utc(data["start_utc"]) < utc(data["end_utc"]), "invalid_utc_window")
    check(type(data["scrapes_complete"]) is bool and type(data["quarantine_enforced"]) is bool,
          "observation_settings")
    selected = data["backends"]
    check(type(selected) is list and 1 <= len(selected) <= len(BACKENDS)
          and all(type(value) is str and value in BACKENDS for value in selected)
          and len(set(selected)) == len(selected), "backend_scope")
    expected = {(backend, operation) for backend in selected for operation in OPERATIONS}
    rows = data["latency"]
    check(type(rows) is list and len(rows) == len(expected), "latency_coverage")
    results = []
    for row in rows:
        keys(row, "backend operation count buckets outcomes", "latency_shape")
        backend, operation = row["backend"], row["operation"]
        check(type(backend) is str and type(operation) is str and (backend, operation) in expected, "latency_coverage")
        expected.remove((backend, operation))
        count, buckets = histogram(row)
        outcomes = row["outcomes"]
        check(type(outcomes) is dict and outcomes.keys() <= OPERATIONS[operation]
              and all(number(n) for n in outcomes.values()), "invalid_outcomes")
        # Separately exported counters can differ due to scrape coverage or metric collection.
        # Retain the discrepancy explicitly rather than treating it as a performance pass.
        outcome_count_matches = math.isclose(sum(outcomes.values()), count, rel_tol=1e-9, abs_tol=1e-9)
        estimates = count > 0 and data["scrapes_complete"]
        p50 = quantile(count, buckets, 0.50) if estimates else None
        p95 = quantile(count, buckets, 0.95) if estimates else None
        if not data["scrapes_complete"]:
            verdict = "incomplete_scrapes"
        elif not count:
            verdict = "no_samples"
        elif not outcome_count_matches:
            verdict = "counter_mismatch"
        elif p95["upper_ms"] is not None and p95["upper_ms"] <= LATENCY_BUDGET_MS:
            verdict = "within_budget"
        elif p95["lower_ms"] >= LATENCY_BUDGET_MS:
            verdict = "above_budget"
        else:
            verdict = "unresolved_bucket"
        results.append({
            "backend": backend, "operation": operation, "count": count, "outcomes": outcomes,
            "p50": p50, "p95": p95, "budget_evidence": verdict,
        })

    return {
        "scope": "supplied_aggregates_only",
        "deployment": data["deployment"],
        "revision": data["revision"],
        "start_utc": data["start_utc"],
        "end_utc": data["end_utc"],
        "quarantine_enforced": data["quarantine_enforced"],
        "latency": sorted(results, key=lambda row: (row["backend"], row["operation"])),
        "quarantine_review": review_summary(data["quarantine_review"]),
    }


def unique_object(pairs):
    obj = dict(pairs)
    check(len(obj) == len(pairs), "duplicate_evidence_key")
    return obj


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("evidence", type=Path)
    args = parser.parse_args(argv)
    try:
        with args.evidence.open("rb") as stream:
            raw = stream.read(MAX_INPUT_BYTES + 1)
        check(len(raw) <= MAX_INPUT_BYTES, "evidence_too_large")
        print(json.dumps(summarize(json.loads(raw, object_pairs_hook=unique_object)), sort_keys=True, allow_nan=False))
        return 0
    except EvidenceError as error:
        print(json.dumps({"result": "invalid_input", "reason": str(error)}))
    except (OSError, ValueError, OverflowError, RecursionError):
        print(json.dumps({"result": "invalid_input", "reason": "unreadable_evidence"}))
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
