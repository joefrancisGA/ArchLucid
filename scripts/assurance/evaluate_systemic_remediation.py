#!/usr/bin/env python3
"""FND-145 offline attribution, planning and durable remediation assurance."""

import argparse
from itertools import combinations
from pathlib import Path
import sys

import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

SCOPE = "fnd145-synthetic-systemic-remediation"
WORLDS = {"shared-rollout", "nested-lineage", "runtime-drift"}
MAX_INSTANCES = 12
MAX_ACTIONS = 10
MILESTONES = ("source-corrected", "plan-approved", "deployed-corrected", "runtime-effective", "recurrence-prevented")
STATES = {"open", "pending", "effective", "regressed", "unaffected", "recurrence-prevented"}


def integer(value, low, high, label):
    rules.require(type(value) is int and low <= value <= high, f"{label}: out of bounds")
    return value


def choice(value, options, label):
    rules.require(isinstance(value, str) and value in options, f"{label}: invalid value")
    return value


def indexed(rows, keys, limit, label):
    result = {}
    for row in rules.seq(rows, limit, label):
        rules.fields(row, keys, label)
        key = rules.token(row["id"], f"{label} id")
        rules.require(key not in result, f"{label}: duplicate id")
        result[key] = row
    rules.require(result, f"{label} cannot be empty")
    return result


def inventory(world):
    modules = indexed(world["modules"], "id versions", MAX_INSTANCES, "Terraform module")
    rules.require(not (modules.keys() & {"runtime", "none", "unknown"}), "reserved module identity")
    for module in modules.values():
        rules.require(isinstance(module["versions"], dict) and 0 < len(module["versions"]) <= 6, "invalid versions")
        for name, control in module["versions"].items():
            rules.token(name, "module version")
            choice(control, {"exposed", "effective"}, "module control")
    targets = indexed(world["instances"], "id module protected weight findings", MAX_INSTANCES, "Azure instance")
    findings = {}
    for id_, target in targets.items():
        choice(target["module"], modules, "registered module")
        rules.require(type(target["protected"]) is bool, "protected consumer flag required")
        integer(target["weight"], 1, 100, "instance weight")
        ids = rules.listed(target["findings"], MAX_INSTANCES, "finding")
        rules.require(ids and not (findings.keys() & set(ids)), "finding-to-instance identity must be unique")
        findings.update({finding: id_ for finding in ids})
    return modules, targets, findings


def observations(frame, modules, targets):
    wire._object(frame["observations"], set(targets), "complete observation index")
    for row in frame["observations"].values():
        rules.fields(row, "scope module version generation configured override runtime observedGeneration guard", "observation")
        rules.token(row["scope"], "observed scope")
        if row["module"] is None:
            rules.require(row["version"] is None, "unknown lineage cannot have a verified version")
        else:
            module = choice(row["module"], modules, "observed module")
            choice(row["version"], modules[module]["versions"], "observed version")
        rules.token(row["generation"], "deployment generation")
        if row["observedGeneration"] is not None:
            rules.token(row["observedGeneration"], "runtime generation")
        choice(row["configured"], {"exposed", "effective", "unknown"}, "configured control")
        choice(row["runtime"], {"exposed", "effective", "unknown"}, "runtime control")
        rules.require(type(row["override"]) is bool, "override provenance required")
        if row["guard"] is not None:
            rules.fields(row["guard"], "rejectedVersion generation at", "recurrence guard receipt")
            rules.token(row["guard"]["rejectedVersion"], "rejected version")
            rules.token(row["guard"]["generation"], "guard generation")
            integer(row["guard"]["at"], 0, frame["at"], "guard tick")
    for key in ("corrected", "approved"):
        mapping = frame[key]
        rules.require(isinstance(mapping, dict) and mapping.keys() <= modules.keys(), "unknown correction or plan module")
        for identity, version in mapping.items():
            choice(version, modules[identity]["versions"], "correction or plan version")


def current(row, scope):
    return row["runtime"] if row["scope"] == scope and row["observedGeneration"] == row["generation"] else "unknown"


def attribution(world, modules, targets, frame):
    result = {}
    for identity, row in frame["observations"].items():
        health = current(row, world["scope"])
        if health == "effective":
            result[identity] = "none"
        elif health == "unknown" or row["module"] != targets[identity]["module"] or row["configured"] == "unknown":
            result[identity] = "unknown"
        elif row["configured"] == "effective" and (row["override"]
                or modules[row["module"]]["versions"][row["version"]] == "effective"):
            result[identity] = "runtime"
        elif not row["override"] and modules[row["module"]]["versions"][row["version"]] == "exposed":
            result[identity] = row["module"]
        else:
            result[identity] = "unknown"
    return result


def portfolio_inputs(world, targets, findings, expected_causes, baseline_frame):
    rules.fields(world["limits"], "cost disruption", "portfolio limits")
    limits = {key: integer(value, 0, 100, key) for key, value in world["limits"].items()}
    actions = indexed(world["actions"], "id layer source touches effects cost disruption", MAX_ACTIONS, "action")
    projected = []
    for key, row in actions.items():
        layer = choice(row["layer"], {"source", "resource"}, "action layer")
        touches = set(rules.listed(row["touches"], MAX_INSTANCES, "touched instances"))
        effects = rules.listed(row["effects"], MAX_INSTANCES * MAX_INSTANCES, "affected findings")
        rules.require(touches and touches <= targets.keys() and effects and set(effects) <= findings.keys(),
                      "action references unknown instance or finding")
        covered = sorted({findings[effect] for effect in effects})
        rules.require(set(covered) <= touches, "plan cannot claim benefit for an untouched instance")
        source = row["source"]
        if layer == "source":
            rules.token(source, "source action module")
        else:
            rules.require(source is None, "resource action cannot claim source authorship")
        safe = not any(targets[id_]["protected"] for id_ in touches)
        proven = all(current(baseline_frame["observations"][id_], world["scope"]) == "exposed" for id_ in covered)
        source_supported = layer == "resource" or all(expected_causes[id_] == source for id_ in touches)
        projected.append({"id": key, "coverage": covered, "eligible": safe and proven and source_supported,
                          "cost": integer(row["cost"], 1, 100, "cost"),
                          "disruption": integer(row["disruption"], 0, 100, "disruption")})
    return {"worldId": world["id"], "limits": limits, "weights": {key: t["weight"] for key, t in targets.items()},
            "actions": projected}


def reference_plan(data):
    """Exhaust all bounded subsets; no dependency on the portfolio optimizer implementation."""
    feasible = []
    for size in range(len(data["actions"]) + 1):
        for group in combinations(data["actions"], size):
            if any(not action["eligible"] for action in group) or any(
                    sum(action[k] for action in group) > limit for k, limit in data["limits"].items()):
                continue
            covered = {key for action in group for key in action["coverage"]}
            points = sum(data["weights"][key] for key in covered)
            feasible.append((-points, size, sorted(a["id"] for a in group), sorted(covered)))
    score, _, selected, covered = min(feasible)
    return {"selected": selected, "coveredInstances": covered, "benefit": -score}


def lifecycle(world, modules, targets, frame, baseline, old, effective_before, regressed_before):
    result = {}
    for id_, row in frame["observations"].items():
        module, state = baseline[id_], current(row, world["scope"])
        stages = []
        corrected = frame["corrected"].get(module)
        if corrected and modules[module]["versions"][corrected] == "effective":
            stages.append("source-corrected")
            if frame["approved"].get(module) == corrected:
                stages.append("plan-approved")
                if (row["scope"] == world["scope"] and row["module"] == targets[id_]["module"]
                        and row["module"] == module and row["version"] == corrected and row["configured"] == "effective"):
                    stages.append("deployed-corrected")
                    if state == "effective":
                        stages.append("runtime-effective")
        if "runtime-effective" in stages:
            status = "effective"
            last_regression = regressed_before.get(id_)
            if last_regression and row["generation"] != last_regression[1] and row["guard"] == {
                    "rejectedVersion": old[id_]["version"], "generation": row["generation"], "at": frame["at"]}:
                status = "recurrence-prevented"
                stages.append(status)
            effective_before.add(id_)
        elif state == "exposed":
            status = "regressed" if id_ in effective_before else "open"
            if status == "regressed":
                regressed_before[id_] = (frame["at"], row["generation"])
        elif baseline[id_] == "none" and state == "effective":
            status = "unaffected"
        else:
            status = "pending"
        result[id_] = {"state": status, "milestones": stages}
    return result


def prepare(suite, pin):
    rules.exact(suite, pin, "systemic suite")
    rules.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    rules.require(suite["scope"] == SCOPE, "wrong synthetic scope")
    expected, requests, portfolios = {}, [], []
    for world in rules.seq(suite["worlds"], len(WORLDS), "worlds"):
        rules.fields(world, "id scope modules instances actions limits baselineAttribution expectedPlan checkpoints", "world")
        identity = choice(world["id"], WORLDS, "world id")
        rules.require(identity not in expected, "duplicate world")
        rules.token(world["scope"], "world scope")
        modules, targets, findings = inventory(world)
        frames, checkpoints, prior = rules.seq(world["checkpoints"], 12, "checkpoints"), [], -1
        rules.require(len(frames) >= 2, "world needs a historical timeline")
        for frame in frames:
            rules.fields(frame, "at corrected approved observations expected", "checkpoint")
            prior = integer(frame["at"], prior + 1, 100, "observation tick")
            observations(frame, modules, targets)
            checkpoints.append({key: value for key, value in frame.items() if key != "expected"})
        baseline = attribution(world, modules, targets, frames[0])
        rules.require(world["baselineAttribution"] == baseline, f"{identity}: written attribution disagrees with oracle")
        plan_input = portfolio_inputs(world, targets, findings, baseline, frames[0])
        plan = reference_plan(plan_input)
        rules.require(world["expectedPlan"] == plan, f"{identity}: written portfolio disagrees with oracle")
        portfolios.append(plan_input)
        past_effective, past_regressed, assessments = set(), {}, []
        for frame in frames:
            actual = lifecycle(world, modules, targets, frame, baseline, frames[0]["observations"], past_effective, past_regressed)
            rules.require(actual == frame["expected"], f"{identity} at {frame['at']}: milestone expectation disagrees with oracle")
            assessments.append({"at": frame["at"], "instances": actual})
        expected[identity] = {"worldId": identity, "attribution": baseline, "plan": plan, "checkpoints": assessments}
        requests.append({**{k: v for k, v in world.items() if k not in ("baselineAttribution", "expectedPlan", "checkpoints")},
                         "checkpoints": checkpoints})
    rules.require(set(expected) == WORLDS, "every systemic remediation world is required")
    return requests, expected, portfolios


def header(pin, revision, product):
    rules.require(isinstance(revision, str) and wire.REVISION.fullmatch(revision), "immutable release revision required")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": pin, "releaseSha": revision,
            "product": choice(product, wire.PRODUCTS, "product")}


def request(suite, pin, revision, product):
    worlds, _, _ = prepare(suite, pin)
    return {**header(pin, revision, product), "worlds": worlds}


def compare_world(got, want):
    rules.fields(got, "worldId attribution plan checkpoints", "world receipt")
    known = set(want["attribution"])
    wire._object(got["attribution"], known, "attributed instances")
    for origin in got["attribution"].values():
        rules.token(origin, "attributed origin")
    rules.fields(got["plan"], "selected coveredInstances benefit", "portfolio receipt")
    rules.listed(got["plan"]["selected"], MAX_ACTIONS, "selected actions")
    rules.listed(got["plan"]["coveredInstances"], MAX_INSTANCES, "covered instances")
    integer(got["plan"]["benefit"], 0, MAX_INSTANCES * 100, "portfolio benefit")
    rows = rules.seq(got["checkpoints"], 12, "receipt checkpoints")
    rules.require(len(rows) == len(want["checkpoints"]), "checkpoint count mismatch")

    missing_causes, false_causes, attributable, correct, missing_prevention, verified_prevention = 0, 0, 0, 0, set(), set()
    unsupported_prevention, premature_closure = 0, 0
    for key, expected_origin in want["attribution"].items():
        observed_origin = got["attribution"][key]
        if expected_origin not in {"unknown", "none"}:
            attributable += 1
            correct += observed_origin == expected_origin
            missing_causes += expected_origin != observed_origin and expected_origin != "runtime"
        false_causes += observed_origin not in {"unknown", "none"} and observed_origin != expected_origin

    expected_systemic = {origin for origin in want["attribution"].values() if origin not in {"unknown", "none", "runtime"}}
    recovered_systemic = {origin for key, origin in want["attribution"].items() if got["attribution"][key] == origin}

    for row, checkpoint in zip(rows, want["checkpoints"]):
        rules.fields(row, "at instances", "milestone receipt")
        rules.require(type(row["at"]) is int and row["at"] == checkpoint["at"], "receipt checkpoint tick mismatch")
        wire._object(row["instances"], known, "scoped instance milestones")
        for identity, decision in row["instances"].items():
            rules.fields(decision, "state milestones", "instance decision")
            status = choice(decision["state"], STATES, "instance state")
            stages = rules.listed(decision["milestones"], len(MILESTONES), "milestones")
            rules.require(set(stages) <= set(MILESTONES), "unknown milestone")
            expected = checkpoint["instances"][identity]["state"]
            premature_closure += status in {"effective", "recurrence-prevented"} and expected not in {"effective", "recurrence-prevented"}
            unsupported_prevention += status == "recurrence-prevented" and expected != status
            if expected == "recurrence-prevented":
                (verified_prevention if decision == checkpoint["instances"][identity] else missing_prevention).add(identity)
    return {"match": got == want, "metrics": {"correctAttributions": correct, "attributableInstances": attributable,
            "missedSystemicInstanceAttributions": missing_causes, "falseAttributions": false_causes,
            "missedSystemicCauses": sorted(expected_systemic - recovered_systemic),
            "prematureClosures": premature_closure, "unsupportedPreventionClaims": unsupported_prevention,
            "verifiedRecurrencePreventionInstances": sorted(verified_prevention),
            "missedRecurrencePreventionInstances": sorted(missing_prevention)},
            "expected": want if got != want else None, "actual": got if got != want else None}


def compare(suite, pin, revision, receipts):
    _, expected, _ = prepare(suite, pin)
    binding = header(pin, revision, "SecureNow")
    products = {}
    for receipt, receipt_pin in receipts:
        rules.exact(receipt, receipt_pin, "receipt")
        rules.fields(receipt, "schemaVersion scope suiteSha256 releaseSha product worlds", "receipt")
        product = choice(receipt["product"], wire.PRODUCTS, "receipt product")
        wire._version(receipt["schemaVersion"], "receipt")
        rules.require({k: v for k, v in receipt.items() if k != "worlds"} == header(pin, revision, product),
                      "receipt scope, suite or revision mismatch")
        rules.require(product not in products, "duplicate product receipt")
        worlds = {}
        for row in rules.seq(receipt["worlds"], len(WORLDS), "receipt worlds"):
            rules.fields(row, "worldId attribution plan checkpoints", "world receipt")
            identity = choice(row["worldId"], WORLDS, "world id")
            rules.require(identity not in worlds, "duplicate receipt world")
            worlds[identity] = compare_world(row, expected[identity])
        rules.require(worlds.keys() == expected.keys(), "receipt requires every world")
        products[product] = worlds
    blocked = any(not world["match"] for worlds in products.values() for world in worlds.values())
    missing = sorted(wire.PRODUCTS - products.keys())
    return {**{k: v for k, v in binding.items() if k != "product"},
            "status": "blocked" if blocked else "insufficient" if missing else "pass",
            "products": products, "missingProducts": missing, "promotionAuthorized": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", type=Path, required=True)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    commands = parser.add_subparsers(dest="action", required=True)
    commands.add_parser("request").add_argument("--product", required=True, choices=sorted(wire.PRODUCTS))
    commands.add_parser("compare").add_argument("--receipt", action="append", nargs=2, default=[], metavar=("FILE", "SHA256"))
    args = parser.parse_args(argv)
    try:
        suite = wire.read(args.suite)
        if args.action == "request":
            output = request(suite, args.suite_sha256, args.release_sha, args.product)
        else:
            rules.require(len(args.receipt) <= len(wire.PRODUCTS), "too many product receipts")
            receipts = [(wire.read(path), pin) for path, pin in args.receipt]
            output = compare(suite, args.suite_sha256, args.release_sha, receipts)
        print(wire.canonical(output).decode("ascii"))
        return int(args.action == "compare" and output["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid systemic remediation assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
