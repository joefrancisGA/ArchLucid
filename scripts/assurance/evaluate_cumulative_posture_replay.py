#!/usr/bin/env python3
"""FND-129 independent offline replay assurance. No operational actions are authorized."""

import argparse
import os
from pathlib import Path
import sys
import tempfile
import time

import paired_engine_evaluation as wire

SCOPE = "fnd129-synthetic-posture"
MAX_WORLDS = 16
MAX_STEPS = 24
MAX_FACTS = 48
MAX_EVENTS = 96
MAX_DAY = 366
STATUSES = {"comparable", "incomparable", "insufficient"}
ACTIONS = {"none", "open-material", "open-critical", "escalate-critical", "recover"}
NOTICES = ACTIONS - {"none", "recover"}
REQUIRED = {"ordered", "disrupted", "benign", "score-version", "coverage", "critical"}


def check(condition, message):
    if not condition:
        raise wire.EvaluationError(message)


def shape(value, fields, label):
    return wire._object(value, fields.split(), label)


def versioned(value, fields, label):
    shape(value, "schemaVersion " + fields, label)
    wire._version(value["schemaVersion"], label)


def digest(value):
    return wire.sha(wire.canonical(value))


def pin(value, expected, label):
    check(isinstance(expected, str) and wire.DIGEST.fullmatch(expected) and digest(value) == expected,
          f"{label}: invalid or mismatched digest")


def integer(value, minimum, maximum, label):
    check(type(value) is int and minimum <= value <= maximum, f"{label}: invalid integer")


def boolean(value, label):
    check(type(value) is bool, f"{label}: expected boolean")


def names(values, maximum, label):
    items = [wire._text(value, label) for value in wire._rows(values, maximum, label)]
    check(len(items) == len(set(items)), f"{label}: duplicate identity")
    return set(items)


def world_inputs(world):
    shape(world, "id scenario facts exposures policy checkpoints", "world")
    key = wire._text(world["id"], "world ID")
    check(world["scenario"] in REQUIRED, "unknown scenario")
    facts = names(world["facts"], MAX_FACTS, "facts")
    check(facts, "empty fact universe")
    exposures = wire._rows(world["exposures"], MAX_FACTS, "exposures")
    exposure_ids = set()
    for entry in exposures:
        shape(entry, "id weight critical paths", "exposure")
        identifier = wire._text(entry["id"], "exposure ID")
        check(identifier not in exposure_ids, "duplicate exposure")
        exposure_ids.add(identifier)
        integer(entry["weight"], 0, 1000, "exposure weight")
        boolean(entry["critical"], "critical exposure")
        paths = wire._rows(entry["paths"], MAX_FACTS, "paths")
        check(paths, "empty exposure path set")
        for path in paths:
            dependencies = names(path, MAX_FACTS, "path facts")
            check(dependencies and dependencies <= facts, "empty path or unknown fact reference")

    policy = shape(world["policy"], "baseline scoreVersion openDelta recoverDelta", "policy")
    integer(policy["baseline"], 0, 1000 * MAX_FACTS, "baseline")
    integer(policy["openDelta"], 1, 1000 * MAX_FACTS, "open delta")
    integer(policy["recoverDelta"], 0, policy["openDelta"] - 1, "recover delta")
    wire._text(policy["scoreVersion"], "score version")

    frames = wire._rows(world["checkpoints"], MAX_STEPS, "checkpoints")
    check(frames, "no checkpoints")
    previous = -1
    sequences = {}
    external = []
    for frame in frames:
        shape(frame, "day scoreVersion coverage inventory reconcile deliveries expected", "checkpoint")
        day = frame["day"]
        integer(day, previous + 1, MAX_DAY, "checkpoint day")
        previous = day
        inventory = names(frame["inventory"], MAX_FACTS, "observed inventory")
        check(inventory <= facts, "unknown observed fact")
        boolean(frame["coverage"], "coverage")
        boolean(frame["reconcile"], "reconcile")
        wire._text(frame["scoreVersion"], "checkpoint score version")
        for event in wire._rows(frame["deliveries"], MAX_EVENTS, "deliveries"):
            shape(event, "sequence fact present", "event")
            sequence = event["sequence"]
            integer(sequence, 1, MAX_EVENTS, "event sequence")
            check(event["fact"] in facts, "unknown delivery fact")
            boolean(event["present"], "event presence")
            check(sequences.setdefault(sequence, event) == event, "conflicting replay of a sequence")
        external.append({
            "day": day, "scoreVersion": frame["scoreVersion"], "coverage": frame["coverage"],
            "reconciliation": ({"present": frame["inventory"], "throughSequence": max(sequences, default=0)}
                               if frame["reconcile"] else None),
            "deliveries": frame["deliveries"],
        })
    return {"id": key, "facts": world["facts"], "exposures": exposures, "policy": policy,
            "checkpoints": external}


def reference(world):
    """Rebuild every exposure from independently recorded full snapshots, never from delivery history."""
    policy = world["policy"]
    opened = None
    level = None
    work = 0
    decisions = []
    for frame in world["checkpoints"]:
        visible = set(frame["inventory"])
        active = []
        for exposure in world["exposures"]:
            matched = False
            for path in exposure["paths"]:
                work += 1  # One complete path predicate evaluation, even when it was already matched.
                if visible.issuperset(path):
                    matched = True
            if matched:
                active.append(exposure)
        complete = frame["coverage"]
        comparable = complete and frame["scoreVersion"] == policy["scoreVersion"]
        score = sum(entry["weight"] for entry in active) if comparable else None
        critical = any(entry["critical"] for entry in active) if complete else None
        delta = score - policy["baseline"] if comparable else None
        action = "none"
        if critical is True and level != "critical":
            action = "escalate-critical" if opened is not None else "open-critical"
            if opened is None:
                opened = frame["day"]
            level = "critical"
        elif opened is None and comparable and delta >= policy["openDelta"]:
            action, opened, level = "open-material", frame["day"], "material"
        elif opened is not None and critical is False and comparable and delta <= policy["recoverDelta"]:
            action, opened, level = "recover", None, None
        decisions.append({
            "day": frame["day"], "state": ("comparable" if comparable else
                                          "incomparable" if complete else "insufficient"),
            "score": score, "critical": critical, "action": action, "episodeOpenedDay": opened,
        })
    return decisions, work


def prepare(suite, suite_pin):
    pin(suite, suite_pin, "fixture")
    versioned(suite, "scope worlds limits", "fixture")
    check(suite["scope"] == SCOPE, "synthetic scope required")
    limits = shape(suite["limits"], "maxPathChecksPerWorld maxMillisPerWorld", "resource limits")
    integer(limits["maxPathChecksPerWorld"], 1, 1_000_000, "max path checks")
    integer(limits["maxMillisPerWorld"], 1, 120_000, "max elapsed time")
    inputs = []
    expected = {}
    seen = set()
    for world in wire._rows(suite["worlds"], MAX_WORLDS, "worlds"):
        supplied = world_inputs(world)
        key = supplied["id"]
        check(key not in expected, "duplicate world")
        result, work = reference(world)
        check(wire.canonical([frame["expected"] for frame in world["checkpoints"]]) == wire.canonical(result),
              f"{key}: independent fixture expectations disagree with full-state oracle")
        inputs.append(supplied)
        expected[key] = (result, work)
        seen.add(world["scenario"])
    check(seen == REQUIRED, "required replay scenarios missing")
    return inputs, expected


def request(suite, suite_pin, release, product):
    check(isinstance(release, str) and wire.REVISION.fullmatch(release), "invalid release revision")
    check(product in wire.PRODUCTS, "invalid product")
    inputs, _ = prepare(suite, suite_pin)
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": suite_pin, "releaseSha": release,
            "product": product, "worlds": inputs, "limits": suite["limits"]}


def validate_frame(row, allowed):
    shape(row, "day state score critical action episodeOpenedDay", "candidate checkpoint")
    integer(row["day"], 0, MAX_DAY, "candidate day")
    check(row["day"] in allowed and row["state"] in STATUSES and row["action"] in ACTIONS,
          "unknown day, state or action")
    if row["state"] == "comparable":
        integer(row["score"], 0, 1000 * MAX_FACTS, "candidate score")
    else:
        check(row["score"] is None, "unavailable score must not be substituted")
    if row["state"] == "insufficient":
        check(row["critical"] is None and row["action"] == "none",
              "insufficient coverage cannot support an authoritative transition")
    else:
        boolean(row["critical"], "candidate critical")
    if row["episodeOpenedDay"] is not None:
        integer(row["episodeOpenedDay"], 0, row["day"], "episode open day")
        check(row["episodeOpenedDay"] in allowed, "unknown incident identity")


def notice_metrics(expected, actual):
    """Match like notices in the same expected episode window, including late detection."""
    unmatched = [(row["day"], row["action"]) for row in actual if row["action"] in NOTICES]
    delay = []
    missed = 0
    missed_episodes = 0
    for i, want in enumerate(expected):
        if want["action"] not in NOTICES:
            continue
        end = next((row["day"] for row in expected[i + 1:] if row["action"] == "recover"), MAX_DAY + 1)
        match = next(((day, action) for day, action in unmatched
                      if want["day"] <= day < end and action == want["action"]), None)
        if match is None:
            missed += 1
            missed_episodes += want["action"].startswith("open-")
        else:
            unmatched.remove(match)
            delay.append(match[0] - want["day"])
    return {"detectionDelayDays": delay, "missedNotices": missed,
            "missedEpisodes": missed_episodes, "falseNotices": len(unmatched)}


def compare_world(row, expected, full_work, limits):
    shape(row, "worldId checkpoints counters", "candidate world")
    allowed = {frame["day"]: frame for frame in expected}
    actual = {}
    for day in wire._rows(row["checkpoints"], MAX_STEPS, "candidate checkpoints"):
        validate_frame(day, allowed)
        check(day["day"] not in actual, "duplicate candidate checkpoint")
        actual[day["day"]] = day
    missing = sorted(allowed.keys() - actual.keys())
    differences = [{"day": key, "fields": sorted(k for k in allowed[key] if allowed[key][k] != actual[key][k])}
                   for key in sorted(actual) if allowed[key] != actual[key]]
    counters = row["counters"]
    budget = "unverified"
    saved = None
    if counters is not None:
        shape(counters, "pathChecks elapsedMillis", "candidate counters")
        integer(counters["pathChecks"], 0, 100_000_000, "path checks")
        integer(counters["elapsedMillis"], 0, 100_000_000, "elapsed milliseconds")
        budget = ("exceeded" if counters["pathChecks"] > limits["maxPathChecksPerWorld"] or
                  counters["elapsedMillis"] > limits["maxMillisPerWorld"] else "within_reported_bounds")
        if not missing and not differences:
            saved = full_work - counters["pathChecks"]
    return {
        "worldId": row["worldId"], "missingDays": missing, "differences": differences,
        "notices": (None if missing else notice_metrics(expected, [actual[day] for day in sorted(actual)])),
        "work": {"fullReferencePathChecks": full_work, "producerReportedCounters": counters,
                 "producerReportedPathChecksSaved": saved, "budget": budget},
    }


def evaluate(suite, suite_pin, release, evidence):
    check(isinstance(release, str) and wire.REVISION.fullmatch(release), "invalid release revision")
    _, expected = prepare(suite, suite_pin)
    products = {}
    for receipt, receipt_pin in evidence:
        pin(receipt, receipt_pin, "candidate receipt")
        versioned(receipt, "scope suiteSha256 releaseSha product worlds", "candidate receipt")
        product = receipt["product"]
        check(product in wire.PRODUCTS and product not in products, "unknown or duplicate candidate product")
        check(receipt["scope"] == SCOPE and receipt["suiteSha256"] == suite_pin and receipt["releaseSha"] == release,
              "receipt scope, fixture or revision mismatch")
        worlds = {}
        for row in wire._rows(receipt["worlds"], MAX_WORLDS, "candidate worlds"):
            shape(row, "worldId checkpoints counters", "candidate world")
            key = wire._text(row["worldId"], "world ID")
            check(key in expected and key not in worlds, "unknown or duplicate candidate world")
            worlds[key] = compare_world(row, *expected[key], suite["limits"])
        products[product] = {"receiptSha256": receipt_pin, "missingWorlds": sorted(expected.keys() - worlds.keys()),
                             "worlds": [worlds[key] for key in sorted(worlds)]}
    missing_products = sorted(wire.PRODUCTS - products.keys())
    rows = [row for product in products.values() for row in product["worlds"]]
    blocked = any(row["differences"] or row["work"]["budget"] == "exceeded" for row in rows)
    incomplete = (missing_products or any(product["missingWorlds"] for product in products.values()) or
                  any(row["missingDays"] or row["work"]["budget"] == "unverified" for row in rows))
    return {
        "schemaVersion": 1, "suiteSha256": suite_pin, "releaseSha": release,
        "status": "blocked" if blocked else "insufficient" if incomplete else "pass",
        "missingProducts": missing_products, "products": products, "promotionAuthorized": False,
        "limitations": ["synthetic fixtures only", "candidate counters are producer-reported",
                        "receipt pins do not establish producer identity or evidence authorization"],
    }


def run_adapters(suite, suite_pin, release, adapters, timeout, receipt_dir=None):
    """Invoke trusted offline product adapters, measuring total local elapsed time."""
    integer(timeout, 1, 60, "adapter timeout")
    check(len(adapters) <= len(wire.PRODUCTS), "too many adapters")
    evidence = []
    execution = {}
    for product, filename, expected in adapters:
        check(product in wire.PRODUCTS and product not in execution, "unknown or duplicate adapter product")
        payload = wire.canonical(request(suite, suite_pin, release, product))
        check(len(payload) <= wire.MAX_JSON, "request exceeds the JSON byte budget")
        path = Path(filename).resolve(strict=True)
        check(path.is_file() and wire.DIGEST.fullmatch(expected)
              and wire._digest_file(path) == expected, "adapter file digest mismatch")
        start = time.monotonic_ns()
        with tempfile.TemporaryDirectory(prefix="fnd129-replay-") as scratch:
            response = wire._execute(path, payload, scratch, product, timeout,
                                     env={"PATH": os.defpath, "HOME": scratch, "TMPDIR": scratch})
        elapsed = (time.monotonic_ns() - start + 999_999) // 1_000_000
        check(wire._digest_file(path) == expected, "adapter digest changed during replay")
        check(isinstance(response, dict) and response.get("product") == product,
              "response does not match invoked product")
        evidence.append((response, digest(response)))
        execution[product] = {"adapterSha256": expected, "runnerElapsedMillis": elapsed}
    report = evaluate(suite, suite_pin, release, evidence)
    if receipt_dir is not None:
        output = Path(receipt_dir)
        output.mkdir()  # Never overwrite a previous evidence run.
        for receipt, _ in evidence:
            (output / f"{receipt['product']}.json").write_bytes(wire.canonical(receipt) + b"\n")
    report["execution"] = execution
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    subparsers = parser.add_subparsers(dest="command", required=True)
    make = subparsers.add_parser("request")
    make.add_argument("--product", choices=sorted(wire.PRODUCTS), required=True)
    verify = subparsers.add_parser("compare")
    verify.add_argument("--receipt", action="append", nargs=2, metavar=("PATH", "SHA256"), default=[])
    run = subparsers.add_parser("run")
    run.add_argument("--adapter", action="append", nargs=3, metavar=("PRODUCT", "PATH", "SHA256"), required=True)
    run.add_argument("--timeout", type=int, default=30)
    run.add_argument("--receipt-dir", type=Path, help="new directory for verified receipt bytes")
    args = parser.parse_args()
    try:
        suite = wire.read(args.suite)
        if args.command == "request":
            result = request(suite, args.suite_sha256, args.release_sha, args.product)
            code = 0
        elif args.command == "run":
            result = run_adapters(suite, args.suite_sha256, args.release_sha, args.adapter,
                                  args.timeout, args.receipt_dir)
            code = 0 if result["status"] == "pass" else 1
        else:
            check(len(args.receipt) <= len(wire.PRODUCTS), "too many receipts")
            result = evaluate(suite, args.suite_sha256, args.release_sha,
                              [(wire.read(path), sha) for path, sha in args.receipt])
            code = 0 if result["status"] == "pass" else 1
        print(wire.canonical(result).decode("ascii"))
        return code
    except (OSError, ValueError, TypeError, OverflowError) as error:
        print(f"Invalid cumulative posture evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
