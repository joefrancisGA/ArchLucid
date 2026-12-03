#!/usr/bin/env python3
"""FND-140 offline assurance for synthetic conditional risk-acceptance histories."""

import argparse
from pathlib import Path
import sys

import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

SCOPE = "fnd140-synthetic-risk-acceptance"
MODES = ("full", "incremental")
STATES = {"covered", "review-required", "evidence-insufficient", "expired",
          "legacy-unverified", "unauthorized", "out-of-scope"}
REVIEW_STATES = {"review-required", "evidence-insufficient"}
WORLDS = {"control-loss", "expanded-surface", "cumulative-change", "equivalent-recompute",
          "missing-conflicting", "quiet-expiry", "migration-authority"}
MAX_TICK = 365
MAX_ROWS = 16


def integer(value, low, high, label):
    rules.require(type(value) is int and low <= value <= high, f"{label}: out of bounds")
    return value


def scope(value):
    parts = [rules.token(p, "scope identity") for p in rules.seq(value, 3, "scope")]
    rules.require(len(parts) == 3, "scope requires tenant, workspace and project")
    return parts


def allowed(value, variants, label):
    rules.require(isinstance(value, str) and value in variants, f"{label}: invalid value")
    return value


def approval_map(rows):
    approvals = {}
    for row in rules.seq(rows, MAX_ROWS, "approvals"):
        rules.fields(row, "id scope finding approver approvedAt expiresAt rationale conditions", "approval")
        key = rules.token(row["id"], "approval id")
        rules.require(key not in approvals, "duplicate approval")
        scope(row["scope"])
        rules.token(row["finding"], "approval finding")
        rules.token(row["approver"], "approver")
        wire._text(row["rationale"], "approval rationale")
        start = integer(row["approvedAt"], 0, MAX_TICK - 1, "approval time")
        integer(row["expiresAt"], start + 1, MAX_TICK, "expiry time")
        if row["conditions"] is not None:
            conditions = row["conditions"]
            rules.fields(conditions, "surface baselineRisk materialIncrease controlRequired", "approval conditions")
            rules.listed(conditions["surface"], MAX_ROWS, "approved surface")
            integer(conditions["baselineRisk"], 0, 100, "approved risk")
            integer(conditions["materialIncrease"], 1, 100, "material risk increase")
            rules.require(type(conditions["controlRequired"]) is bool, "control requirement must be explicit")
        approvals[key] = row
    return approvals


def fact_snapshot(value, approvals):
    findings = {row["finding"] for row in approvals.values()}
    wire._object(value, findings, "complete synthetic finding snapshot")
    for row in value.values():
        fields = "surface risk control severity revision"
        if isinstance(row, dict) and "controlValidUntil" in row:
            fields += " controlValidUntil"
            integer(row["controlValidUntil"], 0, MAX_TICK + 1, "control evidence validity end")
        rules.fields(row, fields, "finding evidence")
        rules.listed(row["surface"], MAX_ROWS, "observed surface")
        integer(row["risk"], 0, 100, "observed synthetic risk")
        allowed(row["severity"], {"low", "medium", "high", "critical"}, "finding severity")
        rules.token(row["revision"], "intermediate revision")
        observations = rules.seq(row["control"], 2, "control observations")
        rules.require(all(type(x) is bool for x in observations) and len(set(observations)) == len(observations),
                      "control observations must be independent true/false claims")
    return value


def reference_status(approval, evidence, at, world):
    """Full-state oracle. No cache, receipt producer or notification side effects."""
    if approval["scope"] != world["scope"]:
        return "out-of-scope"
    if approval["approver"] not in world["authorizedApprovers"] or at < approval["approvedAt"]:
        return "unauthorized"
    if at >= approval["expiresAt"]:
        return "expired"
    approved = approval["conditions"]
    if approved is None:
        return "legacy-unverified"

    # A capture's positive or negative control observation is usable only until its own
    # half-open validity boundary. The approval itself may still be in force.
    control = evidence["control"] if at < evidence.get("controlValidUntil", MAX_TICK + 1) else []
    material = (set(evidence["surface"]) - set(approved["surface"])
                or evidence["risk"] >= approved["baselineRisk"] + approved["materialIncrease"]
                or (approved["controlRequired"] and control == [False]))
    if material:
        return "review-required"
    if approved["controlRequired"] and control != [True]:
        return "evidence-insufficient"
    return "covered"


def prepare_world(world):
    rules.fields(world, "id scope authorizedApprovers approvals checkpoints", "world")
    world_id = rules.token(world["id"], "world id")
    scope(world["scope"])
    authorities = rules.listed(world["authorizedApprovers"], MAX_ROWS, "authorized approvers")
    approvals = approval_map(world["approvals"])
    rules.require(authorities and approvals, "world requires scoped approvals and authorities")
    previous_review, prepared, expected = set(), [], []
    last_tick = -1
    for checkpoint in rules.seq(world["checkpoints"], MAX_ROWS, "checkpoints"):
        rules.fields(checkpoint, "at facts expected", "checkpoint")
        at = integer(checkpoint["at"], last_tick + 1, MAX_TICK, "checkpoint tick")
        facts = fact_snapshot(checkpoint["facts"], approvals)
        written = checkpoint["expected"]
        rules.fields(written, "states reviews notices", "hand-written expectation")
        wire._object(written["states"], set(approvals), "hand-written states")
        reviews = rules.listed(written["reviews"], MAX_ROWS, "hand-written reviews")
        notices = rules.listed(written["notices"], MAX_ROWS, "hand-written notices")
        decisions = {}
        for key, approval in approvals.items():
            fact = facts[approval["finding"]]
            expected_state = allowed(written["states"][key], STATES, "hand-written state")
            rules.require(expected_state == reference_status(approval, fact, at, world),
                          f"{world_id}/{key} at {at}: expectation disagrees with full oracle")
            decisions[key] = {"state": expected_state, "suppressed": expected_state == "covered",
                              "severity": fact["severity"], "approvalSha256": rules.digest(approval)}
        open_review = {key for key, row in decisions.items() if row["state"] in REVIEW_STATES}
        rules.require(set(reviews) == open_review and set(notices) == open_review - previous_review,
                      f"{world_id} at {at}: hand-written review/notice disagrees with full oracle")
        expected.append({"at": at, "decisions": decisions, "reviews": reviews, "notices": notices})
        prepared.append({"at": at, "facts": facts})
        last_tick, previous_review = at, open_review
    rules.require(len(prepared) >= 2, "world requires a timeline")
    return {**{k: v for k, v in world.items() if k != "checkpoints"}, "checkpoints": prepared}, expected


def prepare(suite, suite_pin):
    rules.exact(suite, suite_pin, "conditional risk suite")
    rules.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    rules.require(suite["scope"] == SCOPE, "wrong synthetic scope")
    spec, expected = {}, {}
    for raw in rules.seq(suite["worlds"], len(WORLDS), "worlds"):
        world, rows = prepare_world(raw)
        identity = world["id"]
        rules.require(identity in WORLDS and identity not in spec, "unknown or duplicate world")
        spec[identity], expected[identity] = world, rows
    rules.require(set(spec) == WORLDS, "all conditional acceptance worlds are required")
    return list(spec.values()), expected


def header(suite_pin, release, product, mode):
    rules.require(isinstance(release, str) and wire.REVISION.fullmatch(release), "immutable release SHA required")
    allowed(product, wire.PRODUCTS, "product")
    allowed(mode, MODES, "evaluation mode")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": suite_pin, "releaseSha": release,
            "product": product, "mode": mode}


def request(suite, suite_pin, release, product, mode):
    worlds, _ = prepare(suite, suite_pin)
    if mode == "incremental":
        for world in worlds:
            previous, changes = {}, []
            for step in world["checkpoints"]:
                facts = step["facts"]
                changes.append({"at": step["at"], "changes": {k: v for k, v in facts.items() if previous.get(k) != v}})
                previous = facts
            world["checkpoints"] = changes
    return {**header(suite_pin, release, product, mode), "worlds": worlds}


def result_checkpoint(row, expected):
    rules.fields(row, "at decisions reviews notices", "receipt checkpoint")
    at = integer(row["at"], 0, MAX_TICK, "receipt time")
    rules.require(at == expected["at"], "wrong checkpoint time")
    keys = set(expected["decisions"])
    wire._object(row["decisions"], keys, "receipt decisions")
    for decision in row["decisions"].values():
        rules.fields(decision, "state suppressed severity approvalSha256", "receipt decision")
        allowed(decision["state"], STATES, "receipt state")
        allowed(decision["severity"], {"low", "medium", "high", "critical"}, "receipt severity")
        rules.require(type(decision["suppressed"]) is bool, "suppression must be explicit")
        pin = decision["approvalSha256"]
        rules.require(isinstance(pin, str) and wire.DIGEST.fullmatch(pin), "invalid original approval digest")
    reviews = rules.listed(row["reviews"], MAX_ROWS, "receipt reviews")
    notices = [rules.token(x, "notice") for x in rules.seq(row["notices"], MAX_ROWS * 2, "receipt notices")]
    rules.require(set(reviews) <= keys and set(notices) <= keys, "receipt contains an unknown approval")
    return {**row, "reviews": reviews, "notices": sorted(notices)}


def compare_world(receipt, expected):
    rules.require(len(receipt) == len(expected), "receipt checkpoint count mismatch")
    differences, delays, episodes = [], [], {}
    metrics = {"missedReviewTriggers": 0, "missedMaterialTriggers": 0, "unnecessaryNotices": 0,
               "unnecessaryReviewCheckpoints": 0, "invalidSuppressionCheckpoints": 0, "detectionDelayTicks": delays}

    def close_episode(key):
        start, material, matched = episodes.pop(key)
        if not matched:
            metrics["missedReviewTriggers"] += 1
            if material:
                metrics["missedMaterialTriggers"] += 1

    for record, want in zip(receipt, expected):
        got = result_checkpoint(record, want)
        if got != want:
            differences.append({"at": want["at"], "expected": want, "actual": got})
        metrics["unnecessaryReviewCheckpoints"] += len(set(got["reviews"]) - set(want["reviews"]))
        metrics["invalidSuppressionCheckpoints"] += sum(
            row["suppressed"] and not want["decisions"][key]["suppressed"] for key, row in got["decisions"].items())
        for key in sorted(episodes.keys() - set(want["reviews"])):
            close_episode(key)
        for key in want["notices"]:
            episodes[key] = (want["at"], want["decisions"][key]["state"] == "review-required", False)
        for key in got["notices"]:
            if key not in episodes or episodes[key][2]:
                metrics["unnecessaryNotices"] += 1
            else:
                start, material, _ = episodes[key]
                delays.append(got["at"] - start)
                episodes[key] = (start, material, True)
    for key in sorted(episodes):
        close_episode(key)
    return {"differences": differences, "metrics": metrics}


def evaluate(suite, suite_pin, release, receipts):
    _, expected = prepare(suite, suite_pin)
    all_keys = {f"{product}:{mode}" for product in wire.PRODUCTS for mode in MODES}
    outcomes = {}
    for document, pin in receipts:
        rules.exact(document, pin, "receipt")
        rules.fields(document, "schemaVersion scope suiteSha256 releaseSha product mode worlds", "receipt")
        wire._version(document["schemaVersion"], "receipt")
        product, mode = document["product"], document["mode"]
        context = header(suite_pin, release, product, mode)
        rules.require({k: v for k, v in document.items() if k != "worlds"} == context, "receipt scope, revision or suite mismatch")
        identity = f"{product}:{mode}"
        rules.require(identity not in outcomes, "duplicate product/mode receipt")
        worlds = {}
        for row in rules.seq(document["worlds"], len(WORLDS), "receipt worlds"):
            rules.fields(row, "worldId checkpoints", "world receipt")
            key = rules.token(row["worldId"], "world")
            rules.require(key in expected and key not in worlds, "unknown or duplicate receipt world")
            worlds[key] = compare_world(rules.seq(row["checkpoints"], MAX_ROWS, "receipt checkpoints"), expected[key])
        rules.require(set(worlds) == WORLDS, "receipt must cover every world")
        outcomes[identity] = worlds
    head = header(suite_pin, release, "SecureNow", "full")
    missing = sorted(all_keys - outcomes.keys())
    blocked = any(world["differences"] for run in outcomes.values() for world in run.values())
    return {**{k: head[k] for k in ("schemaVersion", "scope", "suiteSha256", "releaseSha")},
            "status": "blocked" if blocked else "insufficient" if missing else "pass",
            "runs": outcomes, "missingRuns": missing, "promotionAuthorized": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    actions = parser.add_subparsers(dest="action", required=True)
    generate = actions.add_parser("request")
    generate.add_argument("--product", required=True, choices=sorted(wire.PRODUCTS))
    generate.add_argument("--mode", required=True, choices=MODES)
    actions.add_parser("compare").add_argument("--receipt", action="append", nargs=2, metavar=("FILE", "SHA256"), default=[])
    args = parser.parse_args(argv)
    try:
        suite = wire.read(args.suite)
        if args.action == "request":
            result = request(suite, args.suite_sha256, args.release_sha, args.product, args.mode)
        else:
            rules.require(len(args.receipt) <= len(wire.PRODUCTS) * len(MODES), "too many product/mode receipts")
            receipts = [(wire.read(path), pin) for path, pin in args.receipt]
            result = evaluate(suite, args.suite_sha256, args.release_sha, receipts)
        print(wire.canonical(result).decode("ascii"))
        return int(args.action == "compare" and result["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid conditional risk assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
