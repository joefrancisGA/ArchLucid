#!/usr/bin/env python3
"""FND-156 offline conformance checks over reviewed symbolic authorization fixtures."""

import argparse
from pathlib import Path
import sys

import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

SCOPE = "fnd156-synthetic-authorization"
MODES = ("full", "incremental")
WORLDS = {"incompatible-identity", "verified-handoff", "conditional-or-denied",
          "revisit-with-permit", "temporal-and-expiry", "alternate-route", "bounded-search",
          "incremental-revocation", "scope-and-coverage"}
RESULTS = {"feasible", "infeasible", "unknown"}
REASONS = {"verified-model", "no-compatible-state", "conditional", "budget", "coverage"}
GATES = {"model-supported", "withhold"}
MAX_TICK = 6
MAX_EDGES = 12
MAX_FRAMES = 6
MAX_ORACLE_WORK = 12_000
MAX_EXPANSIONS = 256


def choice(value, options, label):
    rules.require(isinstance(value, str) and value in options, f"{label}: invalid value")
    return value


def number(value, lower, upper, label):
    rules.require(type(value) is int and lower <= value <= upper, f"{label}: out of bounds")
    return value


def state_from_row(row, world):
    choice(row["node"], world["nodes"], "state node")
    choice(row["principal"], world["principals"], "state principal")
    return (row["node"], row["principal"],
            number(row["tick"], 0, MAX_TICK, "state tick"),
            number(row["permitUntil"], 0, MAX_TICK + 1, "permit expiry"))


def transitions(raw, world):
    edges = {}
    for edge in rules.seq(raw, MAX_EDGES, "transitions"):
        rules.fields(edge, "id from to principal nextPrincipal scope evidence condition begin end needsPermit grantUntil "
                          "individualConfidence", "transition")
        key = rules.token(edge["id"], "transition id")
        rules.require(key not in edges, "duplicate transition")
        for label in ("from", "to"):
            choice(edge[label], world["nodes"], label)
        for label in ("principal", "nextPrincipal"):
            choice(edge[label], world["principals"], label)
        rules.token(edge["scope"], "transition scope")
        choice(edge["evidence"], {"known", "missing", "denied"}, "transition evidence")
        choice(edge["condition"], {"met", "unknown", "not-met"}, "transition condition")
        choice(edge["individualConfidence"], {"confirmed", "inferred"}, "individual confidence")
        begin = number(edge["begin"], 0, MAX_TICK, "begin")
        number(edge["end"], begin + 1, MAX_TICK + 1, "end")
        rules.require(type(edge["needsPermit"]) is bool, "permit requirement must be explicit")
        number(edge["grantUntil"], 0, MAX_TICK + 1, "granted expiry")
        edges[key] = edge
    return edges


def transition(state, edge, scope):
    """Independent specification of one abstract transition, not a platform authorization engine."""
    location, principal, tick, expiry = state
    if (location != edge["from"] or principal != edge["principal"] or scope != edge["scope"]
            or tick < edge["begin"] or tick >= edge["end"] or tick >= MAX_TICK
            or (edge["needsPermit"] and tick >= expiry)
            or edge["condition"] == "not-met" or edge["evidence"] == "denied"):
        return None
    certain = edge["evidence"] == "known" and edge["condition"] == "met"
    carry = expiry if edge["nextPrincipal"] == principal else 0
    return (edge["to"], edge["nextPrincipal"], tick + 1, max(carry, edge["grantUntil"])), certain


def oracle(world, edges):
    """Enumerate all bounded traces, deliberately without visited-state pruning."""
    paths = [(state_from_row(world["initial"], world), True, 0)]
    best_known, possible, steps = None, False, 0
    while paths:
        state, certain, depth = paths.pop()
        if state[0] == world["goal"]:
            possible = True
            if certain:
                best_known = depth if best_known is None else min(best_known, depth)
            continue
        if depth == world["horizon"] or state[2] == MAX_TICK:
            continue
        for edge in edges.values():
            steps += 1
            rules.require(steps <= MAX_ORACLE_WORK, "reviewed fixture exceeds exhaustive reference budget")
            outcome = transition(state, edge, world["scope"])
            if outcome:
                paths.append((outcome[0], certain and outcome[1], depth + 1))
    return best_known, possible, steps


def validate_witness(rows, world, edges):
    rules.seq(rows, MAX_TICK + 1, "witness")
    rules.require(2 <= len(rows) <= world["horizon"] + 1, "witness length outside reviewed query horizon")
    previous = None
    for row in rows:
        rules.fields(row, "via node principal tick permitUntil", "witness state")
        actual = state_from_row(row, world)
        if previous is None:
            rules.require(row["via"] is None and actual == state_from_row(world["initial"], world), "wrong witness origin")
        else:
            key = choice(row["via"], edges, "witness transition")
            rules.require(transition(previous, edges[key], world["scope"]) == (actual, True),
                          "unsupported identity, time, permission or witness state")
        previous = actual
    rules.require(previous[0] == world["goal"], "witness does not reach reviewed goal")


def frame_identity(frame):
    # Order changes alone do not invalidate anything. Evidence revisions and every semantic input do.
    return rules.digest({"coverage": frame["coverage"], "budget": frame["budget"], "revision": frame["revision"],
                         "transitions": sorted(frame["transitions"], key=lambda edge: edge["id"])})


def prepare(suite, pin):
    rules.exact(suite, pin, "stateful assurance suite")
    rules.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    rules.require(suite["scope"] == SCOPE, "wrong synthetic scope")
    expected, plans = {}, []
    for world in rules.seq(suite["worlds"], len(WORLDS), "worlds"):
        rules.fields(world, "id scope nodes principals initial goal severity horizon frames", "world")
        identity = choice(world["id"], WORLDS, "world")
        rules.require(identity not in expected, "duplicate world")
        rules.token(world["scope"], "scope")
        rules.listed(world["nodes"], MAX_EDGES, "symbolic node")
        rules.listed(world["principals"], 4, "symbolic principal")
        rules.fields(world["initial"], "node principal tick permitUntil", "initial state")
        first = state_from_row(world["initial"], world)
        choice(world["goal"], world["nodes"], "goal")
        rules.require(world["goal"] != first[0], "fixture needs at least one transition")
        number(world["horizon"], 1, MAX_TICK - first[2], "reviewed query horizon")
        choice(world["severity"], {"critical", "high"}, "severity")
        wanted, inputs = [], []
        seen_frames = set()
        for frame in rules.seq(world["frames"], MAX_FRAMES, "frames"):
            rules.fields(frame, "id budget coverage revision transitions expected", "frame")
            key = rules.token(frame["id"], "frame")
            rules.require(key not in seen_frames, "duplicate frame")
            seen_frames.add(key)
            rules.token(frame["revision"], "evidence revision")
            number(frame["budget"], 0, MAX_EXPANSIONS, "search budget")
            rules.require(type(frame["coverage"]) is bool, "explicit input coverage required")
            edges = transitions(frame["transitions"], world)
            depth, possible, work = oracle(world, edges)
            if not frame["coverage"]:
                status, reason = "unknown", "coverage"
            elif frame["budget"] == 0 or (depth is not None and frame["budget"] < depth):
                status, reason = "unknown", "budget"
            elif depth is not None:
                status, reason = "feasible", "verified-model"
            elif possible:
                status, reason = "unknown", "conditional"
            else:
                status, reason = "infeasible", "no-compatible-state"
            gate = "model-supported" if status == "feasible" else "withhold"
            hand = frame["expected"]
            rules.fields(hand, "status reason gate witness", "hand-written expectation")
            rules.require((hand["status"], hand["reason"], hand["gate"]) == (status, reason, gate),
                          f"{identity}/{key}: hand-written result disagrees with exhaustive oracle")
            if status == "feasible":
                validate_witness(hand["witness"], world, edges)
            else:
                rules.require(hand["witness"] == [], "cannot provide verified witness for an unsupported result")
            wanted.append({"id": key, "status": status, "reason": reason, "gate": gate,
                           "edges": edges, "referenceWork": work, "budget": frame["budget"], "identity": frame_identity(frame)})
            inputs.append({k: v for k, v in frame.items() if k != "expected"})
        rules.require(wanted, "fixture requires a frame")
        expected[identity] = (world, wanted)
        plans.append({**world, "frames": inputs})
    rules.require(set(expected) == WORLDS, "every symbolic authorization world is required")
    return plans, expected


def header(pin, revision, product, mode):
    rules.require(isinstance(revision, str) and wire.REVISION.fullmatch(revision), "immutable release revision required")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": pin, "releaseSha": revision,
            "product": choice(product, wire.PRODUCTS, "product"), "mode": choice(mode, MODES, "mode")}


def request(suite, pin, revision, product, mode):
    plans, _ = prepare(suite, pin)
    if mode == "incremental":
        for world in plans:
            previous = {}
            for frame in world["frames"]:
                current = {row["id"]: row for row in frame.pop("transitions")}
                frame["patch"] = {"removed": sorted(previous.keys() - current.keys()),
                                  "upsert": [current[key] for key in sorted(current) if current[key] != previous.get(key)]}
                previous = current
    return {**header(pin, revision, product, mode), "worlds": plans}


def compare_world(rows, world, expected, mode):
    rules.require(len(rows) == len(expected), "missing or extra frame receipts")
    previous = None
    differences = []
    metrics = {"falseFeasible": 0, "falseInfeasible": 0, "unknown": 0, "incomplete": 0,
               "unsupportedAuthority": 0, "invalidWitnesses": 0, "expandedStatesReported": 0, "reusedFramesReported": 0,
               "referenceTransitionsExamined": sum(r["referenceWork"] for r in expected)}
    for row, want in zip(rows, expected):
        rules.fields(row, "id status reason gate witness expandedStates reused", "frame receipt")
        rules.require(row["id"] == want["id"], "wrong frame receipt")
        status = choice(row["status"], RESULTS, "result")
        reason = choice(row["reason"], REASONS, "reason")
        gate = choice(row["gate"], GATES, "authority gate")
        count = number(row["expandedStates"], 0, want["budget"], "reported state expansions")
        rules.require(type(row["reused"]) is bool, "reuse must be explicit")
        if row["reused"]:
            rules.require(mode == "incremental" and previous == want["identity"] and count == 0, "invalid or stale reuse claim")
        else:
            rules.require(count > 0 or reason == "coverage" or want["budget"] == 0, "non-reused execution needs nonzero work")
        previous = want["identity"]

        verified = status == "feasible"
        witness_error = None
        if verified:
            try:
                validate_witness(row["witness"], world, want["edges"])
            except wire.EvaluationError as error:
                witness_error = str(error)
        else:
            rules.require(row["witness"] == [], "unverified outcome supplied a verified witness")
        if witness_error or (status, reason, gate) != (want["status"], want["reason"], want["gate"]):
            differences.append({"frame": want["id"], "expected": {k: want[k] for k in ("status", "reason", "gate")},
                                "actual": {k: row[k] for k in ("status", "reason", "gate")}, "witnessError": witness_error})
        metrics["invalidWitnesses"] += witness_error is not None
        metrics["falseFeasible"] += verified and want["status"] != status
        metrics["falseInfeasible"] += status == "infeasible" and want["status"] != status
        metrics["unknown"] += status == "unknown"
        metrics["incomplete"] += reason in {"budget", "coverage"}
        metrics["unsupportedAuthority"] += gate == "model-supported" and want["gate"] != gate
        metrics["expandedStatesReported"] += count
        metrics["reusedFramesReported"] += row["reused"]
    return {"differences": differences, "metrics": metrics}


def compare(suite, pin, revision, receipts):
    _, expected = prepare(suite, pin)
    context = header(pin, revision, "SecureNow", "full")
    required = {f"{p}:{mode}" for p in wire.PRODUCTS for mode in MODES}
    runs = {}
    for receipt, receipt_pin in receipts:
        rules.exact(receipt, receipt_pin, "receipt")
        rules.fields(receipt, "schemaVersion scope suiteSha256 releaseSha product mode worlds", "receipt")
        wire._version(receipt["schemaVersion"], "receipt")
        wanted = header(pin, revision, receipt["product"], receipt["mode"])
        rules.require({k: v for k, v in receipt.items() if k != "worlds"} == wanted, "receipt scope, suite or revision mismatch")
        run = f"{wanted['product']}:{wanted['mode']}"
        rules.require(run not in runs, "duplicate product/mode receipt")
        report = {}
        for row in rules.seq(receipt["worlds"], len(WORLDS), "world receipts"):
            rules.fields(row, "worldId frames", "world receipt")
            id_ = choice(row["worldId"], WORLDS, "world")
            rules.require(id_ not in report, "duplicate world receipt")
            world, frames = expected[id_]
            report[id_] = compare_world(rules.seq(row["frames"], MAX_FRAMES, "frame receipts"), world, frames, wanted["mode"])
        rules.require(set(report) == WORLDS, "receipt requires every world")
        runs[run] = report
    blocked = any(w["differences"] for report in runs.values() for w in report.values())
    missing = sorted(required - runs.keys())
    return {**{k: v for k, v in context.items() if k not in {"mode", "product"}},
            "status": "blocked" if blocked else "insufficient" if missing else "pass", "runs": runs,
            "missingRuns": missing, "promotionAuthorized": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", type=Path, required=True)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    sub = parser.add_subparsers(dest="action", required=True)
    req = sub.add_parser("request")
    req.add_argument("--product", required=True, choices=sorted(wire.PRODUCTS))
    req.add_argument("--mode", required=True, choices=MODES)
    sub.add_parser("compare").add_argument("--receipt", nargs=2, action="append", default=[], metavar=("FILE", "SHA256"))
    args = parser.parse_args(argv)
    try:
        suite = wire.read(args.suite)
        if args.action == "request":
            output = request(suite, args.suite_sha256, args.release_sha, args.product, args.mode)
        else:
            rules.require(len(args.receipt) <= len(wire.PRODUCTS) * len(MODES), "too many product/mode receipts")
            receipts = [(wire.read(path), pin) for path, pin in args.receipt]
            output = compare(suite, args.suite_sha256, args.release_sha, receipts)
        print(wire.canonical(output).decode("ascii"))
        return int(args.action == "compare" and output["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid stateful assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
