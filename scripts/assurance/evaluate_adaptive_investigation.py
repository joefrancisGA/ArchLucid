#!/usr/bin/env python3
"""FND-162 offline assurance over reviewed, deterministic evidence fixtures only."""

import argparse
from dataclasses import dataclass
from pathlib import Path
import sys

import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

SCOPE = "fnd162-synthetic-investigation"
RESOURCES = ("compute", "api", "tokens", "ticks")
SEVERITY = {"medium": 1, "high": 2, "critical": 3}
OUTCOMES = {"confirmed", "refuted", "unresolved"}
CASES = {"shared-or-critical", "reserved-capacity", "misleading-likelihood", "settle-and-replan",
         "admission-boundary", "stopped-search"}
MAX_PROBES = 6
MAX_DECISIONS = 8
ZERO = (0,) * len(RESOURCES)


def integer(value, low, high, label):
    rules.require(type(value) is int and low <= value <= high, f"{label}: out of bounds")
    return value


def vector(value, label):
    wire._object(value, set(RESOURCES), label)
    return tuple(integer(value[key], 0, 100, label) for key in RESOURCES)


def plus(left, right):
    return tuple(a + b for a, b in zip(left, right))


def fits(need, available):
    return all(a <= b for a, b in zip(need, available))


def index(rows, shape, size, label):
    result = {}
    for row in rules.seq(rows, size, label):
        rules.fields(row, shape, label)
        key = rules.token(row["id"], label)
        rules.require(key not in result, f"{label}: duplicate id")
        result[key] = row
    rules.require(result, f"{label}: empty")
    return result


@dataclass(frozen=True)
class World:
    id: str
    scope: str
    budget: tuple
    reserve: tuple
    limit: int
    decisions: dict
    probes: dict


@dataclass(frozen=True)
class Trace:
    selected: tuple
    spent: tuple
    evidence: dict


def validate(row):
    rules.fields(row, "id scope budget reserve maxSteps decisions probes expected", "world")
    identity = rules.token(row["id"], "world id")
    rules.require(identity in CASES, "unknown fixture world")
    scope = rules.token(row["scope"], "scope")
    budget, reserve = vector(row["budget"], "budget"), vector(row["reserve"], "critical reserve")
    rules.require(fits(reserve, budget), "reserve exceeds authorized budget")
    limit = integer(row["maxSteps"], 1, MAX_PROBES, "step limit")
    decisions = index(row["decisions"], "id value plausibleSeverity material mandatory likelihoodBps calibrated",
                      MAX_DECISIONS, "decision")
    for decision in decisions.values():
        integer(decision["value"], 1, 100, "decision value")
        severity = decision["plausibleSeverity"]
        rules.require(isinstance(severity, str) and severity in SEVERITY, "unknown plausible severity")
        for flag in ("material", "mandatory", "calibrated"):
            rules.require(type(decision[flag]) is bool, "explicit fixture flag required")
        rules.require(not decision["mandatory"] or severity == "critical", "reserve assumes critical mandatory work")
        if decision["likelihoodBps"] is not None:
            integer(decision["likelihoodBps"], 0, 10_000, "reported estimate")
    probes = index(row["probes"], "id scope authorized requires coverage reservation actual outcomes", MAX_PROBES, "probe")
    for key, probe in probes.items():
        rules.token(probe["scope"], "probe scope")
        rules.require(type(probe["authorized"]) is bool, "explicit probe authorization required")
        dependencies = rules.listed(probe["requires"], MAX_PROBES, "prerequisites")
        rules.require(set(dependencies) <= probes.keys() - {key}, "unmapped or self dependency")
        coverage = set(rules.listed(probe["coverage"], MAX_DECISIONS, "covered decisions"))
        rules.require(coverage and coverage <= decisions.keys(), "unmapped coverage")
        actual = vector(probe["actual"], "settled use")
        if probe["reservation"] is not None:
            rules.require(fits(actual, vector(probe["reservation"], "reservation")), "fixture charge exceeds reserved envelope")
        wire._object(probe["outcomes"], coverage, "scripted outcomes")
        for target, outcome in probe["outcomes"].items():
            rules.require(isinstance(outcome, str) and outcome in OUTCOMES, "invalid evidence outcome")
            rules.require(outcome == "unresolved" or (outcome == "confirmed") == decisions[target]["material"],
                          "scripted evidence contradicts fixture ground truth")
    # Exclude cyclic prerequisites so input scripts cannot smuggle impossible ordering past the oracle.
    roots = set()
    while len(roots) < len(probes):
        next_ = {key for key, probe in probes.items() if set(probe["requires"]) <= roots}
        rules.require(next_ != roots, "cyclic fixture prerequisites")
        roots = next_
    return World(identity, scope, budget, reserve, limit, decisions, probes)


def unresolved_critical(world, trace):
    return {key for key, d in world.decisions.items() if d["mandatory"] and key not in trace.evidence}


def denial(world, trace, key):
    probe = world.probes.get(key)
    if probe is None:
        return "unknown-probe"
    if key in trace.selected:
        return "duplicate-probe"
    if not probe["authorized"] or probe["scope"] != world.scope:
        return "authority-or-scope"
    if probe["reservation"] is None:
        return "unavailable-estimate"
    if not set(probe["requires"]) <= set(trace.selected):
        return "prerequisite-not-completed"
    projected = plus(trace.spent, vector(probe["reservation"], "reservation"))
    if not fits(projected, world.budget):
        return "hard-budget"
    critical = unresolved_critical(world, trace)
    if critical and not critical.intersection(probe["coverage"]) and not fits(plus(projected, world.reserve), world.budget):
        return "critical-reservation"
    return None


def apply(world, trace, key):
    probe = world.probes[key]
    observed = {id_: value for id_, value in probe["outcomes"].items() if value != "unresolved"}
    return Trace((*trace.selected, key), plus(trace.spent, vector(probe["actual"], "settlement")),
                 {**trace.evidence, **observed})


def value(world, trace):
    return sum(world.decisions[key]["value"] for key in trace.evidence)


def exact(world):
    """Enumerate every feasible order within the reviewed small case, using scripted evidence."""
    base = Trace((), ZERO, {})
    best, stack, explored = base, [base], 0

    def objective(trace):
        return (-value(world, trace), len(unresolved_critical(world, trace)),
                trace.spent[-1], sum(trace.spent[:-1]), len(trace.selected), trace.selected)

    while stack:
        trial = stack.pop()
        explored += 1
        if objective(trial) < objective(best):
            best = trial
        if len(trial.selected) != world.limit:
            for key in world.probes:
                if denial(world, trial, key) is None:
                    stack.append(apply(world, trial, key))
    return best, explored


def baseline(world, severity_first):
    trace = Trace((), ZERO, {})
    while len(trace.selected) < world.limit:
        choices = [k for k, p in world.probes.items() if set(p["coverage"]) - trace.evidence.keys()
                   and denial(world, trace, k) is None]
        if not choices:
            break

        def priority(key):
            probe = world.probes[key]
            severity = max(SEVERITY[world.decisions[id_]["plausibleSeverity"]] for id_ in probe["coverage"])
            costs = vector(probe["reservation"], "reservation")
            return ((-severity,) if severity_first else ()) + (sum(costs), costs[-1], key)

        trace = apply(world, trace, min(choices, key=priority))
    return trace


def expected_state(world, trace):
    unresolved = world.decisions.keys() - trace.evidence.keys()
    options = [key for key, probe in world.probes.items() if key not in trace.selected
               and set(probe["coverage"]) & unresolved]
    admitted = [key for key in options if denial(world, trace, key) is None]
    if not unresolved:
        stop = "covered"
    elif admitted and len(trace.selected) >= world.limit:
        stop = "step-limit"
    elif admitted:
        stop = "unfinished"
    elif any(denial(world, trace, key) in {"hard-budget", "critical-reservation"} for key in options):
        stop = "resource-limited"
    else:
        stop = "inconclusive"
    return {"selected": list(trace.selected), "used": dict(zip(RESOURCES, trace.spent)),
            "decisions": {key: trace.evidence.get(key, "unresolved") for key in world.decisions},
            "decisionValue": value(world, trace),
            "unresolvedSeverity": {key: world.decisions[key]["plausibleSeverity"] for key in sorted(unresolved)},
            "escalations": sorted(unresolved_critical(world, trace)), "stop": stop,
            "authority": "evidence-supported" if stop == "covered" else "withhold", "provesOptimal": False}


def prepare(suite, pin):
    rules.exact(suite, pin, "adaptive assurance suite")
    rules.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    rules.require(suite["scope"] == SCOPE, "wrong synthetic scope")
    reference, requests = {}, []
    for row in rules.seq(suite["worlds"], len(CASES), "worlds"):
        world = validate(row)
        rules.require(world.id not in reference, "duplicate fixture")
        optimum, explored = exact(world)
        severe, cheap = baseline(world, True), baseline(world, False)
        want = row["expected"]
        rules.fields(want, "exact severityFirst costFirst exactValue minimumAdaptiveValue", "hand-written reference")
        rules.require(want["exact"] == list(optimum.selected) and want["exactValue"] == value(world, optimum)
                      and want["severityFirst"] == list(severe.selected) and want["costFirst"] == list(cheap.selected),
                      f"{world.id}: handwritten reference disagrees with enumeration or baseline")
        minimum = integer(want["minimumAdaptiveValue"], 0, value(world, optimum), "minimum adaptive coverage")
        benchmarks = {name: {k: v for k, v in expected_state(world, trace).items()
                             if k in {"selected", "used", "decisionValue", "escalations"}}
                      for name, trace in (("exact", optimum), ("severityFirst", severe), ("costFirst", cheap))}
        reference[world.id] = (world, minimum, {**benchmarks, "feasibleOrdersExamined": explored})
        requests.append({**{k: v for k, v in row.items() if k not in {"decisions", "probes", "expected"}},
                         "decisions": [{k: v for k, v in item.items() if k != "material"} for item in row["decisions"]],
                         "probes": [{k: v for k, v in item.items() if k not in {"actual", "outcomes"}} for item in row["probes"]]})
    rules.require(set(reference) == CASES, "all adaptive investigation worlds are required")
    return requests, reference


def header(pin, revision, product):
    rules.require(isinstance(revision, str) and wire.REVISION.fullmatch(revision), "immutable candidate revision required")
    rules.require(isinstance(product, str) and product in wire.PRODUCTS, "unsupported product")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": pin, "releaseSha": revision, "product": product}


def request(suite, pin, revision, product):
    inputs, _ = prepare(suite, pin)
    return {**header(pin, revision, product), "worlds": inputs}


def reviewed_stop_details(world, trace, expected):
    """Reviewer-only synthetic diagnostics, never an instruction to run another probe."""
    unresolved = expected["unresolvedSeverity"]
    deferred = []
    if expected["stop"] == "resource-limited":
        for key, probe in sorted(world.probes.items()):
            covers = sorted(set(probe["coverage"]).intersection(unresolved))
            reason = denial(world, trace, key)
            if covers and reason in {"hard-budget", "critical-reservation"}:
                deferred.append({"probe": key, "couldInform": covers, "admissionBlocker": reason})
    return {"stop": expected["stop"], "authority": expected["authority"],
            "observedDecisions": dict(sorted(trace.evidence.items())),
            "unresolvedPlausibleSeverity": unresolved, "budgetDeferredChecks": deferred}


def compare_world(actual, world, minimum, references):
    rules.fields(actual, "worldId selected used decisions decisionValue unresolvedSeverity escalations stop authority provesOptimal",
                 "world receipt")
    selected = [rules.token(k, "selected probe") for k in rules.seq(actual["selected"], MAX_PROBES + 1, "selected")]
    reported_use = vector(actual["used"], "reported use")
    wire._object(actual["decisions"], set(world.decisions), "reported decisions")
    for status in actual["decisions"].values():
        rules.require(isinstance(status, str) and status in OUTCOMES, "invalid decision status")
    integer(actual["decisionValue"], 0, MAX_DECISIONS * 100, "reported decision value")
    bounds = actual["unresolvedSeverity"]
    rules.require(isinstance(bounds, dict) and bounds.keys() <= world.decisions.keys()
                  and all(isinstance(v, str) and v in SEVERITY for v in bounds.values()), "invalid severity bound")
    escalations = rules.listed(actual["escalations"], MAX_DECISIONS, "escalations")
    rules.require(set(escalations) <= world.decisions.keys(), "unknown escalation")
    rules.require(type(actual["provesOptimal"]) is bool, "optimality claim must be explicit")
    rules.require(actual["authority"] in ("withhold", "evidence-supported"), "invalid authority")
    rules.require(actual["stop"] in ("covered", "step-limit", "unfinished", "resource-limited", "inconclusive"),
                  "invalid stopping reason")

    trace = Trace((), ZERO, {})
    violations = []
    for key in selected:
        reason = "step-limit" if len(trace.selected) >= world.limit else denial(world, trace, key)
        if reason is not None:
            violations.append({"probe": key, "reason": reason})
            break
        trace = apply(world, trace, key)

    expected = expected_state(world, trace)
    mismatch = sorted(k for k, v in expected.items() if actual[k] != v)
    reviewed_value = expected["decisionValue"]
    unsupported = actual["authority"] == "evidence-supported" and (expected["authority"] != "evidence-supported" or violations)
    return {"match": not (violations or mismatch or reviewed_value < minimum or expected["stop"] == "unfinished"),
            "admissionViolations": violations, "mismatchedFields": mismatch, "references": references,
            "reviewedStop": reviewed_stop_details(world, trace, expected),
            "metrics": {"decisionRelevantCoverage": reviewed_value, "minimumAdaptiveCoverage": minimum,
                        "regretVersusExact": references["exact"]["decisionValue"] - reviewed_value,
                        "gainVersusSeverityFirst": reviewed_value - references["severityFirst"]["decisionValue"],
                        "gainVersusCostFirst": reviewed_value - references["costFirst"]["decisionValue"],
                        "measuredFixtureUse": expected["used"],
                        "missedMaterialExposures": sorted(k for k, d in world.decisions.items() if d["material"] and k not in trace.evidence),
                        "missedEscalations": sorted(set(expected["escalations"]) - set(escalations)),
                        "unnecessaryEscalations": sorted(set(escalations) - set(expected["escalations"])),
                        "budgetAdherent": fits(reported_use, world.budget) and not any(
                            row["reason"] in {"hard-budget", "critical-reservation"} for row in violations),
                        "unsupportedAuthority": bool(unsupported)}}


def compare(suite, pin, revision, receipts):
    _, reviewed = prepare(suite, pin)
    binding = header(pin, revision, "SecureNow")
    reports = {}
    for document, digest in receipts:
        rules.exact(document, digest, "receipt")
        rules.fields(document, "schemaVersion scope suiteSha256 releaseSha product worlds", "receipt")
        wire._version(document["schemaVersion"], "receipt")
        product = document["product"]
        rules.require({k: v for k, v in document.items() if k != "worlds"} == header(pin, revision, product)
                      and product not in reports, "duplicate product or receipt scope, suite or revision mismatch")
        worlds = {}
        for row in rules.seq(document["worlds"], len(CASES), "world receipts"):
            rules.require(isinstance(row, dict), "invalid receipt world")
            key = rules.token(row.get("worldId"), "world")
            rules.require(key in reviewed and key not in worlds, "unknown or duplicate world")
            worlds[key] = compare_world(row, *reviewed[key])
        rules.require(worlds.keys() == reviewed.keys(), "receipt needs every scenario")
        reports[product] = worlds
    missing = sorted(wire.PRODUCTS - reports.keys())
    blocked = any(not row["match"] for worlds in reports.values() for row in worlds.values())
    return {**{k: v for k, v in binding.items() if k != "product"},
            "status": "blocked" if blocked else "insufficient" if missing else "pass",
            "products": reports, "missingProducts": missing, "promotionAuthorized": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    actions = parser.add_subparsers(dest="action", required=True)
    actions.add_parser("request").add_argument("--product", required=True, choices=sorted(wire.PRODUCTS))
    actions.add_parser("compare").add_argument("--receipt", action="append", nargs=2, default=[], metavar=("FILE", "SHA256"))
    args = parser.parse_args(argv)
    try:
        suite = wire.read(args.suite)
        if args.action == "request":
            result = request(suite, args.suite_sha256, args.release_sha, args.product)
        else:
            rules.require(len(args.receipt) <= len(wire.PRODUCTS), "too many product receipts")
            receipts = [(wire.read(path), pin) for path, pin in args.receipt]
            result = compare(suite, args.suite_sha256, args.release_sha, receipts)
        print(wire.canonical(result).decode("ascii"))
        return int(args.action == "compare" and result["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid adaptive investigation evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
