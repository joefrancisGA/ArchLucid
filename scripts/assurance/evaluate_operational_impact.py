#!/usr/bin/env python3
"""FND-123 offline assurance. Does not execute, deploy, or authorize remediation."""

import argparse
from datetime import datetime
from fractions import Fraction
from itertools import product
import sys

import paired_engine_evaluation as paired

MAX_CASES = 32
MAX_NODES = 32
MAX_UNKNOWN = 8
MAX_OBSERVATIONS = 128
STATES = ("available", "unavailable", "unknown")
SAFETY = ("safe", "unsafe", "unknown")
SCENARIOS = {
    "service-outage", "cascade", "redundancy", "incomplete-topology",
    "unsafe-change", "constraint-violation", "uncertainty",
}


def require(condition, message):
    if not condition:
        raise paired.EvaluationError(message)


def digest(value):
    return paired.sha(paired.canonical(value))


def shape(value, fields, label):
    return paired._object(value, fields.split(), label)


def versioned(value, fields, label):
    shape(value, "schemaVersion " + fields, label)
    paired._version(value["schemaVersion"], label)


def pinned(value, expected, label):
    require(isinstance(expected, str) and paired.DIGEST.fullmatch(expected)
            and digest(value) == expected, f"{label}: digest mismatch")


def integer(value, minimum, maximum, label):
    require(type(value) is int and minimum <= value <= maximum, f"{label}: invalid integer")


def unique_names(values, maximum, label):
    rows = paired._rows(values, maximum, label)
    names = [paired._text(item, label) for item in rows]
    require(len(names) == len(set(names)), f"{label}: duplicate identity")
    return names


def reference(case):
    """Exhaustively evaluate small, acyclic AND-of-OR worlds independently of product code."""
    shape(case, "id scenario inputs expected", "case")
    paired._text(case["id"], "case id")
    require(case["scenario"] in SCENARIOS, "unknown fixture scenario")
    data = shape(case["inputs"], "nodes removed protected maxCriticalOutages preflight rollback approval", "inputs")
    rows = paired._rows(data["nodes"], MAX_NODES, "nodes")
    nodes = {}
    for node in rows:
        shape(node, "id state critical requires", "node")
        key = paired._text(node["id"], "node id")
        require(key not in nodes and node["state"] in STATES and type(node["critical"]) is bool, "invalid node")
        for group in paired._rows(node["requires"], MAX_NODES, "required dependency groups"):
            require(unique_names(group, MAX_NODES, "alternatives"), "empty alternatives")
        nodes[key] = node
    require(nodes, "empty topology")
    removed = set(unique_names(data["removed"], MAX_NODES, "removed"))
    protected = set(unique_names(data["protected"], MAX_NODES, "protected"))
    require((removed | protected) <= nodes.keys(), "unknown change or constraint target")
    integer(data["maxCriticalOutages"], 0, len(nodes), "maximum critical outages")
    flags = [data[key] for key in ("preflight", "rollback", "approval")]
    require(all(flag is None or type(flag) is bool for flag in flags), "invalid safety prerequisite")
    order = []
    remaining = dict(nodes)
    while remaining:
        ready = sorted(key for key, row in remaining.items() if
                       all(alt in order for group in row["requires"] for alt in group))
        require(ready, "unknown dependencies or cycle are outside the bounded oracle")
        order.extend(ready)
        for key in ready:
            del remaining[key]

    unknown = [key for key in order if nodes[key]["state"] == "unknown" and key not in removed]
    require(len(unknown) <= MAX_UNKNOWN, "uncertain world exceeds oracle budget")
    seen = {key: set() for key in order}
    bounds = set()
    decisions = set()
    for choices in product((False, True), repeat=len(unknown)):
        assumed = dict(zip(unknown, choices))
        up = {}
        for key in order:
            row = nodes[key]
            up[key] = (key not in removed and assumed.get(key, row["state"] == "available")
                       and all(any(up[alt] for alt in group) for group in row["requires"]))
            seen[key].add(up[key])
        outages = sum(not up[key] and nodes[key]["critical"] for key in order)
        bounds.add(outages)
        decisions.add("unsafe" if False in flags or any(not up[key] for key in protected)
                      or outages > data["maxCriticalOutages"] else "unknown" if None in flags else "safe")
    return {
        "services": {key: "unknown" if len(states) > 1 else STATES[0 if True in states else 1]
                     for key, states in sorted(seen.items())},
        "criticalOutages": [min(bounds), max(bounds)],
        "safety": next(iter(decisions)) if len(decisions) == 1 else "unknown",
    }


def suite_cases(suite):
    versioned(suite, "scope cases", "suite")
    paired._text(suite["scope"], "suite scope")
    cases = {}
    covered = set()
    for case in paired._rows(suite["cases"], MAX_CASES, "cases"):
        expected = reference(case)
        require(case["id"] not in cases, "duplicate case")
        require(paired.canonical(case["expected"]) == paired.canonical(expected),
                f"{case['id']}: independent fixture expectation disagrees with oracle")
        cases[case["id"]] = expected
        covered.add(case["scenario"])
    require(covered == SCENARIOS, "suite does not cover every required scenario")
    return cases


def prediction_rows(prediction, suite, cases, release):
    versioned(prediction, "scope suiteSha256 releaseSha capturedUtc cases", "prediction")
    require(prediction["scope"] == suite["scope"], "prediction scope mismatch")
    pinned(suite, prediction["suiteSha256"], "prediction suite")
    require(isinstance(release, str) and paired.REVISION.fullmatch(release)
            and prediction["releaseSha"] == release, "prediction revision mismatch")
    timestamp(prediction["capturedUtc"])
    by_case = {}
    for row in paired._rows(prediction["cases"], MAX_CASES, "predictions"):
        shape(row, "caseId impact", "prediction row")
        key = paired._text(row["caseId"], "prediction case")
        require(key in cases and key not in by_case, "unknown or duplicate prediction")
        impact = shape(row["impact"], "services criticalOutages safety", "prediction impact")
        require(isinstance(impact["services"], dict)
                and set(impact["services"]) == set(cases[key]["services"])
                and all(state in STATES for state in impact["services"].values()), "prediction services mismatch")
        bounds = paired._rows(impact["criticalOutages"], 2, "prediction bounds")
        require(len(bounds) == 2 and impact["safety"] in SAFETY, "prediction impact shape")
        for bound in bounds:
            integer(bound, 0, len(impact["services"]), "outage bound")
        require(bounds[0] <= bounds[1], "inverted outage bounds")
        by_case[key] = impact
    return by_case


def timestamp(value):
    value = paired._text(value, "timestamp")
    parsed = datetime.fromisoformat(value)
    require(value.endswith("Z") and parsed.utcoffset().total_seconds() == 0, "expected a UTC timestamp")
    return parsed


def calibration(observations, by_case, scope, prediction_pin, predicted_at):
    if observations is None:
        return {"state": "not_available", "windows": {}, "comparisons": [], "driftBps": None}
    versioned(observations, "scope predictionSha256 windows records", "observations")
    require(observations["scope"] == scope and observations["predictionSha256"] == prediction_pin,
            "observation evidence does not bind to prediction and scope")
    windows = shape(observations["windows"], "baseline current", "observation windows")
    intervals = {}
    for name, raw in windows.items():
        shape(raw, "startUtc endUtc", "window")
        start, end = timestamp(raw["startUtc"]), timestamp(raw["endUtc"])
        require(start < end, "empty observation window")
        intervals[name] = (start, end)
    require(intervals["baseline"][1] <= intervals["current"][0], "observation windows overlap")
    result = {name: {"compared": 0, "mismatches": 0, "unknown": 0} for name in intervals}
    comparisons = []
    seen_samples = set()
    used_evidence = set()
    for row in paired._rows(observations["records"], MAX_OBSERVATIONS, "observations"):
        shape(row, "caseId service changeId evidenceSha256 observedUtc state", "observation")
        case_id = paired._text(row["caseId"], "observed case")
        service = paired._text(row["service"], "observed service")
        change_id = paired._text(row["changeId"], "change id")
        key = (change_id, service)
        pin = row["evidenceSha256"]
        require(case_id in by_case and service in by_case[case_id]["services"], "observation has no prediction")
        require(key not in seen_samples and isinstance(pin, str) and paired.DIGEST.fullmatch(pin)
                and pin not in used_evidence, "duplicate sample or invalid evidence pin")
        seen_samples.add(key)
        used_evidence.add(pin)
        observed = timestamp(row["observedUtc"])
        require(predicted_at < observed and row["state"] in STATES, "invalid post-change observation")
        window = next((name for name, (start, end) in intervals.items() if start <= observed < end), None)
        require(window is not None, "observation outside the declared windows")
        expected = by_case[case_id]["services"][service]
        actual = row["state"]
        group = result[window]
        outcome = "unknown" if "unknown" in (expected, actual) else "match" if expected == actual else "mismatch"
        if outcome == "unknown":
            group["unknown"] += 1
        else:
            group["compared"] += 1
            group["mismatches"] += outcome == "mismatch"
        comparisons.append({"caseId": case_id, "service": service, "window": window,
                            "changeId": change_id, "observedUtc": row["observedUtc"], "evidenceSha256": pin,
                            "predicted": expected, "observed": actual, "outcome": outcome})
    rates = {}
    for name, group in result.items():
        rate = Fraction(group["mismatches"], group["compared"]) if group["compared"] else None
        rates[name] = rate
        group["mismatchBps"] = round(rate * 10_000) if rate is not None else None
    drift = (round((rates["current"] - rates["baseline"]) * 10_000)
             if all(rate is not None for rate in rates.values()) else None)
    return {"state": "compared" if any(row["compared"] for row in result.values()) else "insufficient",
            "windows": result, "comparisons": comparisons, "driftBps": drift}


def evaluate(suite, suite_pin, prediction, prediction_pin, release, observations=None, observation_pin=None):
    pinned(suite, suite_pin, "suite")
    pinned(prediction, prediction_pin, "prediction")
    require((observations is None) == (observation_pin is None), "observation document and pin must travel together")
    if observations is not None:
        pinned(observations, observation_pin, "observations")
    cases = suite_cases(suite)
    actual = prediction_rows(prediction, suite, cases, release)
    missing = sorted(cases.keys() - actual.keys())
    regressions = []
    for key, expected in sorted(cases.items()):
        if key not in actual:
            continue
        fields = sorted(name for name in expected if expected[name] != actual[key][name])
        if fields:
            regressions.append({"caseId": key, "fields": fields})
    observed = calibration(observations, actual, suite["scope"], prediction_pin,
                           timestamp(prediction["capturedUtc"]))
    critical = {case["id"]: {node["id"] for node in case["inputs"]["nodes"] if node["critical"]}
                | set(case["inputs"]["protected"]) for case in suite["cases"]}
    holds = [row for row in observed["comparisons"]
             if row["service"] in critical[row["caseId"]] and row["predicted"] == "available"
             and row["observed"] == "unavailable" and actual[row["caseId"]]["safety"] == "safe"]
    return {
        "schemaVersion": 1, "suiteSha256": suite_pin, "predictionSha256": prediction_pin,
        "releaseSha": release, "observationSha256": observation_pin, "promotionAuthorized": False,
        "status": "blocked" if regressions or holds else "insufficient" if missing else "pass",
        "missingCases": missing, "materialRegressions": regressions,
        "observedSafetyHolds": holds,
        "calibration": observed,
        "limitations": ["bounded synthetic worlds", "external evidence custody required",
                        "observations do not establish causation, realized benefit, or operational safety"],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--prediction", required=True)
    parser.add_argument("--prediction-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    parser.add_argument("--observations")
    parser.add_argument("--observations-sha256")
    args = parser.parse_args()
    try:
        report = evaluate(paired.read(args.suite), args.suite_sha256, paired.read(args.prediction),
                          args.prediction_sha256, args.release_sha,
                          paired.read(args.observations) if args.observations else None,
                          args.observations_sha256)
        print(paired.canonical(report).decode("ascii"))
        return 0 if report["status"] == "pass" else 1
    except (OSError, ValueError, TypeError, OverflowError) as error:
        print(f"Invalid assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
