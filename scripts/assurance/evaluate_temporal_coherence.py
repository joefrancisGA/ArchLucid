#!/usr/bin/env python3
"""FND-135 offline temporal-coherence assurance for bounded synthetic graphs."""

import argparse
from collections import defaultdict
from pathlib import Path
import sys

import paired_engine_evaluation as wire
import verify_incremental_equivalence as graph

SCOPE = "fnd135-synthetic-temporal"
MODES = ("full", "incremental")
DECISIONS = {"verified", "not-observed", "unknown"}
MAX_TICK = 63
MAX_EVENTS = 64
MAX_STEPS = 16
WORLDS = {"never-coexisted", "short-lived"}


def number(value, lower, upper, label):
    graph.require(type(value) is int and lower <= value <= upper, f"{label}: out of bounds")
    return value


def frame_result(at, active):
    """Convert tick results to maximal, half-open intervals."""
    if active is None:
        return {"at": at, "decision": "unknown", "intervals": []}
    intervals = []
    for tick in sorted(active):
        if intervals and intervals[-1][1] == tick:
            intervals[-1][1] += 1
        else:
            intervals.append([tick, tick + 1])
    return {"at": at, "decision": "verified" if intervals else "not-observed", "intervals": intervals}


def validate_result(row, at):
    graph.fields(row, "at decision intervals", "checkpoint result")
    graph.require(number(row["at"], 0, MAX_TICK, "result tick") == at, "result checkpoint mismatch")
    graph.require(isinstance(row["decision"], str) and row["decision"] in DECISIONS, "invalid decision")
    intervals = wire._rows(row["intervals"], MAX_TICK + 1, "intervals")
    previous_end = -1
    for interval in intervals:
        if not isinstance(interval, list) or len(interval) != 2:
            raise wire.EvaluationError("invalid interval pair")
        start = number(interval[0], 0, at, "interval start")
        end = number(interval[1], start + 1, at + 1, "interval end")
        graph.require(start > previous_end, "intervals must be sorted, disjoint and maximal")
        previous_end = end
    graph.require(bool(intervals) == (row["decision"] == "verified"), "decision and intervals disagree")
    return row


def prepare(suite, suite_pin):
    graph.exact(suite, suite_pin, "temporal suite")
    graph.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    graph.require(suite["scope"] == SCOPE, "expected synthetic temporal scope")
    plans, expected = {}, {}
    for world in wire._rows(suite["worlds"], len(WORLDS), "worlds"):
        plan, truth = prepare_world(world)
        graph.require(plan["id"] in WORLDS and plan["id"] not in plans, "unknown or duplicate world")
        plans[plan["id"]], expected[plan["id"]] = plan, truth
    graph.require(set(plans) == WORLDS, "both temporal worlds are required")
    graph.require(all(row["decision"] != "verified" for row in expected["never-coexisted"])
                  and any(row["decision"] == "verified" for row in expected["short-lived"]),
                  "fixtures must prove both a phantom and a real brief path")
    return list(plans.values()), expected


def topology(world):
    vertices = graph.listed(world["vertices"], 16, "vertex")
    graph.fields(world["query"], "from to", "path query")
    start, end = (graph.token(world["query"][key], key) for key in ("from", "to"))
    graph.require(start != end and start in vertices and end in vertices, "invalid path query")
    edges = {}
    for row in wire._rows(world["edges"], 24, "edges"):
        graph.fields(row, "id from to", "edge")
        edge, source, target = (graph.token(row[key], key) for key in ("id", "from", "to"))
        graph.require(edge not in edges and source in vertices and target in vertices, "invalid or duplicate edge")
        edges[edge] = (source, target, [edge])
    graph.require(edges, "missing edges")
    return vertices, edges, {"domain": "temporal", "from": start, "to": end}


def prepare_world(world):
    graph.fields(world, "id vertices edges query truth checkpoints", "temporal world")
    world_id = graph.token(world["id"], "world")
    vertices, edges, query = topology(world)
    events, events_by_edge = {}, defaultdict(list)
    for i, event in enumerate(wire._rows(world["truth"], MAX_EVENTS, "truth"), start=1):
        graph.fields(event, "sequence edge fromTick untilTick", "observation")
        sequence = number(event["sequence"], 1, MAX_EVENTS, "sequence")
        edge = graph.token(event["edge"], "observed edge")
        start = number(event["fromTick"], 0, MAX_TICK, "effective start")
        end = number(event["untilTick"], start + 1, MAX_TICK + 1, "effective end")
        graph.require(sequence == i and edge in edges, "truth stream must have contiguous, known observations")
        events[sequence] = event
        events_by_edge[edge].append((sequence, start, end))
    graph.require(events, "missing truth observations")

    steps, expected, received = [], [], set()
    prior_tick, watermark = -1, 0
    for step in wire._rows(world["checkpoints"], MAX_STEPS, "checkpoints"):
        graph.fields(step, "at throughSequence deliveries expected", "checkpoint")
        at = number(step["at"], prior_tick + 1, MAX_TICK, "checkpoint tick")
        watermark = number(step["throughSequence"], watermark, len(events), "checkpoint watermark")
        graph.require(all(events[seq]["fromTick"] <= at for seq in range(1, watermark + 1)),
                      "watermark cannot include observations not yet effective")
        batch = []
        for item in wire._rows(step["deliveries"], MAX_EVENTS, "deliveries"):
            sequence = number(item, 1, watermark, "delivery")
            received.add(sequence)
            batch.append(events[sequence])
        projected = None
        if len(received) == watermark:
            projected = {
                tick for tick in range(at + 1)
                if graph.reference({"collectionComplete": True, "domains": {"temporal": {
                    "complete": True, "vertices": vertices, "edges": edges,
                    "enabledControls": [edge for edge, windows in events_by_edge.items()
                                        if any(seq <= watermark and start <= tick < end for seq, start, end in windows)],
                }}}, query)
            }
        oracle = frame_result(at, projected)
        expected.append(validate_result(step["expected"], at))
        graph.require(expected[-1] == oracle, f"{world_id} at {at}: hand-written expectation disagrees with full oracle")
        steps.append({"at": at, "throughSequence": watermark, "deliveries": batch})
        prior_tick = at
    graph.require(steps and len(received) == len(events), "a final complete checkpoint is required")
    return {"id": world_id, "vertices": world["vertices"], "edges": world["edges"],
            "query": world["query"], "checkpoints": steps}, expected


def header(suite_pin, release, product, mode):
    graph.require(isinstance(release, str) and wire.REVISION.fullmatch(release), "immutable 40-character release SHA required")
    graph.require(isinstance(product, str) and product in wire.PRODUCTS, "unsupported product")
    graph.require(isinstance(mode, str) and mode in MODES, "unsupported evaluation mode")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": suite_pin, "releaseSha": release, "product": product, "mode": mode}


def request(suite, suite_pin, release, product, mode):
    plans, _ = prepare(suite, suite_pin)
    return {**header(suite_pin, release, product, mode), "worlds": plans}


def compare_world(rows, expected):
    graph.require(len(rows) == len(expected), "checkpoint count mismatch")
    differences, checkpoints = [], []
    metrics = {"falseVerifiedCheckpoints": 0, "missedVerifiedCheckpoints": 0,
               "unsupportedConclusions": 0, "firstMatchedDetectionDelayTicks": None}
    start = next((row["intervals"][0][0] for row in expected if row["intervals"]), None)
    for raw, want in zip(rows, expected):
        got = validate_result(raw, want["at"])
        # Do not export a disputed candidate as a definitive security conclusion.
        reported = got if got == want else frame_result(want["at"], None)
        reason = ("comparison-disagrees" if got != want
                  else "insufficient-temporal-evidence" if reported["decision"] == "unknown" else None)
        checkpoints.append({**reported, "reason": reason})
        if got != want:
            differences.append({"at": want["at"], "expected": want, "actual": got})
            if want["decision"] == "unknown":
                metrics["unsupportedConclusions"] += 1
            elif want["decision"] == "verified" and got["decision"] != "verified":
                metrics["missedVerifiedCheckpoints"] += 1
            elif want["decision"] == "not-observed" and got["decision"] == "verified":
                metrics["falseVerifiedCheckpoints"] += 1
        elif start is not None and got["decision"] == "verified" and metrics["firstMatchedDetectionDelayTicks"] is None:
            metrics["firstMatchedDetectionDelayTicks"] = got["at"] - start
    return {"differences": differences, "metrics": metrics, "checkpoints": checkpoints}


def render_markdown(report):
    labels = {"verified": "Verified in this comparison",
              "not-observed": "Not observed in the tested interval",
              "unknown": "Unknown"}
    lines = ["# Temporal assurance", "", f"Product: {report['product']}",
             f"Comparison status: {report['status']}", "",
             "Offline comparison only. Not a release authorization.", "",
             "| Mode | World | Checkpoint | Assessment | Reason |",
             "| --- | --- | ---: | --- | --- |"]
    for mode, worlds in report["modes"].items():
        for world, evidence in worlds.items():
            for row in evidence["checkpoints"]:
                reason = (row["reason"] or "—").replace("-", " ")
                lines.append(f"| {mode} | {world} | {row['at']} | {labels[row['decision']]} | {reason} |")
    if report["missingModes"]:
        lines.extend(["", "Missing comparisons: " + ", ".join(report["missingModes"])])
    return "\n".join(lines)


def evaluate(suite, suite_pin, release, product, receipts):
    _, expected = prepare(suite, suite_pin)
    context = header(suite_pin, release, product, "full")
    del context["mode"]
    outcomes = {}
    for document, pin in receipts:
        graph.exact(document, pin, "receipt")
        graph.fields(document, "schemaVersion scope suiteSha256 releaseSha product mode worlds", "receipt")
        wire._version(document["schemaVersion"], "receipt")
        mode = document["mode"]
        graph.require({k: v for k, v in document.items() if k != "worlds"} == header(suite_pin, release, product, mode),
                      "receipt scope, suite, revision or product mismatch")
        graph.require(mode not in outcomes, "duplicate receipt mode")
        worlds = {}
        for row in wire._rows(document["worlds"], len(WORLDS), "receipt worlds"):
            graph.fields(row, "worldId checkpoints", "world receipt")
            world = graph.token(row["worldId"], "receipt world")
            graph.require(world in expected and world not in worlds, "unknown or duplicate receipt world")
            worlds[world] = compare_world(wire._rows(row["checkpoints"], MAX_STEPS, "receipt checkpoints"), expected[world])
        graph.require(set(worlds) == WORLDS, "receipt must cover both worlds")
        outcomes[mode] = worlds
    missing = [mode for mode in MODES if mode not in outcomes]
    blocked = any(world["differences"] for worlds in outcomes.values() for world in worlds.values())
    return {**context, "status": "blocked" if blocked else "insufficient" if missing else "pass", "modes": outcomes,
            "missingModes": missing, "promotionAuthorized": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    parser.add_argument("--product", required=True, choices=sorted(wire.PRODUCTS))
    actions = parser.add_subparsers(dest="action", required=True)
    actions.add_parser("request").add_argument("--mode", required=True, choices=MODES)
    compare = actions.add_parser("compare")
    compare.add_argument("--receipt", action="append", nargs=2, metavar=("FILE", "SHA256"), default=[])
    compare.add_argument("--format", choices=("json", "markdown"), default="json")
    args = parser.parse_args(argv)
    try:
        suite = wire.read(args.suite)
        if args.action == "request":
            result = request(suite, args.suite_sha256, args.release_sha, args.product, args.mode)
        else:
            receipts = [(wire.read(path), pin) for path, pin in args.receipt]
            result = evaluate(suite, args.suite_sha256, args.release_sha, args.product, receipts)
        if args.action == "compare" and args.format == "markdown":
            print(render_markdown(result))
        else:
            print(wire.canonical(result).decode("ascii"))
        return int(args.action == "compare" and result["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid temporal assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
