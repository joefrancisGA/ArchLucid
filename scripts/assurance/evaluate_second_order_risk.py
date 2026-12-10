#!/usr/bin/env python3
"""FND-150 offline second-order risk and post-change receipt assurance."""

import argparse
from pathlib import Path
import sys

import evaluate_operational_impact as operations
import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

SCOPE = "fnd150-synthetic-second-order-risk"
EXPORT_SCOPE = "fnd147-second-order-architecture-run-export"
MODES = ("full", "incremental")
FAMILIES = {"shared-identity", "control-plane", "redundancy", "privilege-concentration",
            "compound-remediation", "transient-rollout"}
NOMINAL = "nominal"
MAX_NODES = operations.MAX_NODES
MAX_FRAMES = 6
MAX_FAULTS = 6
ACTIONS = {"eligible", "hold", "block"}
OBSERVED = {"present", "absent", "effective", "ineffective", "unknown"}
TICKS_FRESH = 2


def choice(value, options, label):
    rules.require(isinstance(value, str) and value in options, label + ": invalid value")
    return value


def number(value, low, high, label):
    rules.require(type(value) is int and low <= value <= high, label + ": out of bounds")
    return value


def frame_inputs(world, frame, fault):
    """Projection to the already existing FND-123 availability contract."""
    state = frame["state"]
    faults = world["faults"]
    return {"nodes": [{"id": key, "state": state["states"].get(key, "available"),
                       "critical": key in world["critical"], "requires": state["requires"].get(key, [])}
                      for key in world["nodes"]],
            "removed": [] if fault == NOMINAL else faults[fault],
            "protected": [], "maxCriticalOutages": world["maxOutages"],
            "preflight": True, "rollback": True, "approval": True}


def native_reference(case_id, inputs):
    return operations.reference({"id": case_id, "scenario": "uncertainty", "inputs": inputs, "expected": None})


def frame_reference(world, frame):
    values = {}
    for fault in [NOMINAL, *world["faults"]]:
        core = native_reference(fault, frame_inputs(world, frame, fault))["services"]
        if not frame["state"]["complete"]:
            core = dict.fromkeys(core, "unknown")
        values[fault] = core
    normal = values[NOMINAL]
    impact = {}
    for key, snapshot in values.items():
        down, unknown = [], []
        for service in world["critical"]:
            if key != NOMINAL and normal[service] == "unavailable":
                continue
            if snapshot[service] == "unavailable" and (key == NOMINAL or normal[service] == "available"):
                down.append(service)
            elif snapshot[service] != "available":
                unknown.append(service)
        impact[key] = {"down": sorted(down), "unknown": sorted(unknown)}

    grants = sorted(f"{principal}/{resource}" for principal, resource, access in frame["state"]["grants"]
                    if access == "privileged")
    concentration = sorted({principal for principal, _, access in frame["state"]["grants"]
                            if access == "privileged"
                            and sum(g.startswith(principal + "/") for g in grants) >= 2})
    return {"complete": frame["state"]["complete"], "privilegedGrants": grants, "privilegeConcentration": concentration, "faults": impact,
            "sharedFailure": sorted(k for k, row in impact.items() if k != NOMINAL and len(row["down"]) >= 2)}


def observed_reference(world, frame):
    reports = {}
    for key in frame["checks"]:
        results = {receipt["result"] for receipt in world["evidence"]
                   if receipt["frame"] == frame["id"] and receipt["check"] == key
                   and receipt["generation"] == frame["generation"] and receipt["scope"] == world["scope"]
                   and receipt["authorized"] and frame["at"] <= receipt["at"] <= frame["assessedAt"]
                   and frame["assessedAt"] - receipt["at"] <= TICKS_FRESH}
        reports[key] = results.pop() if len(results) == 1 else "unknown"
    return reports


def claims(impact):
    return {f"fault/{fault}/{service}" for fault, row in impact["faults"].items() for service in row["down"]} | {
        f"shared/{fault}" for fault in impact["sharedFailure"]} | {
        f"privilege/{principal}" for principal in impact["privilegeConcentration"]} | {
        f"grant/{grant}" for grant in impact["privilegedGrants"]}


def could_be_unobserved(claim, assessment):
    family, *parts = claim.split("/")
    if family in {"privilege", "grant"}:
        return not assessment["complete"]
    row = assessment["faults"][parts[0]]
    if family == "fault":
        return parts[1] in row["unknown"]
    return len(row["down"]) + len(row["unknown"]) >= 2


def change_summary(base, impact, max_outages):
    prior, next_ = claims(base), claims(impact)
    introduced = {claim for claim in next_ - prior if not could_be_unobserved(claim, base)}
    removed = {claim for claim in prior - next_ if not could_be_unobserved(claim, impact)}
    gate = "eligible"
    if any(c.startswith("privilege/") for c in introduced) or any(
        len(row["down"]) > max_outages and set(row["down"]) - set(base["faults"][fault]["down"])
        for fault, row in impact["faults"].items()
    ):
        gate = "block"
    elif not impact["complete"] or (prior ^ next_) - introduced - removed or any(
            row["unknown"] for row in impact["faults"].values()):
        gate = "hold"
    return {"introduced": sorted(introduced), "removed": sorted(removed),
            "retained": sorted(prior & next_), "unresolved": sorted((prior ^ next_) - introduced - removed)}, gate


def post_gate(prediction_gate, observed, checks):
    if prediction_gate == "block" or "ineffective" in observed.values() or any(
        checks[k]["kind"] == "dependency" and checks[k]["anticipated"] == "absent" and state == "present"
        for k, state in observed.items()
    ):
        return "block"
    if prediction_gate == "hold" or any(state != checks[k]["anticipated"] for k, state in observed.items()):
        return "hold"
    return "eligible" if observed else "not-checked"


def validate_world(world):
    rules.fields(world, "id scope nodes critical faults maxOutages frames evidence", "world")
    identity = choice(world["id"], FAMILIES, "scenario family")
    rules.token(world["scope"], "scope")
    nodes = set(rules.listed(world["nodes"], MAX_NODES, "node"))
    critical = set(rules.listed(world["critical"], MAX_NODES, "critical service"))
    rules.require(critical and critical <= nodes, "need scoped critical services")
    number(world["maxOutages"], 0, len(critical), "outage limit")
    faults = world["faults"]
    rules.require(isinstance(faults, dict) and 0 < len(faults) <= MAX_FAULTS and NOMINAL not in faults, "invalid faults")
    for key, targets in faults.items():
        rules.token(key, "fault")
        removed = set(rules.listed(targets, MAX_NODES, "fault targets"))
        rules.require(removed and removed <= nodes - critical, "fault must name known dependencies")
    frames = rules.seq(world["frames"], MAX_FRAMES, "frames")
    rules.require(len(frames) >= 2, "baseline and proposal required")
    by_name, previous = {}, -1
    for frame in frames:
        rules.fields(frame, "id at assessedAt generation state checks expected", "frame")
        name = rules.token(frame["id"], "frame ID")
        rules.require(name not in by_name, "duplicate frame ID")
        at = number(frame["at"], previous + 1, 63, "frame time")
        number(frame["assessedAt"], at, 63, "assessment time")
        rules.token(frame["generation"], "deployment generation")
        checks, state = frame["checks"], frame["state"]
        rules.require(isinstance(checks, dict) and len(checks) <= MAX_NODES, "invalid post-change checks")
        for check, spec in checks.items():
            rules.token(check, "check")
            rules.fields(spec, "kind anticipated", "check hypothesis")
            kind = choice(spec["kind"], {"dependency", "control"}, "check kind")
            choice(spec["anticipated"], {"present", "absent"} if kind == "dependency" else {"effective"},
                   "anticipated check result")
        rules.fields(state, "complete states requires grants", "topology")
        rules.require(type(state["complete"]) is bool, "explicit topology completeness required")
        for key in ("states", "requires"):
            rules.require(isinstance(state[key], dict) and state[key].keys() <= nodes, "unknown topology node")
        for value in state["states"].values():
            choice(value, operations.STATES, "node state")
        for groups in state["requires"].values():
            for group in rules.seq(groups, MAX_NODES, "dependency groups"):
                members = rules.listed(group, MAX_NODES, "dependency alternative")
                rules.require(members and set(members) <= nodes, "unmapped dependency")
        grants = set()
        for grant in rules.seq(state["grants"], 32, "grant statements"):
            rules.require(isinstance(grant, list) and len(grant) == 3, "malformed grant")
            principal, target, access = grant
            choice(principal, nodes - critical, "grant principal")
            choice(target, critical, "grant target")
            choice(access, {"privileged", "limited"}, "grant level")
            rules.require((principal, target) not in grants, "each principal/target requires one effective grant")
            grants.add((principal, target))
        by_name[name], previous = frame, at
    rules.require(frames[0]["id"] == "baseline" and not frames[0]["checks"], "first frame is baseline")
    for row in rules.seq(world["evidence"], 32, "post-change evidence"):
        rules.fields(row, "frame check generation scope at authorized result", "evidence")
        target = by_name[choice(row["frame"], by_name, "evidence frame")]
        check = choice(row["check"], target["checks"], "evidence check")
        choice(row["result"], {"present", "absent"} if target["checks"][check]["kind"] == "dependency"
               else {"effective", "ineffective"}, "evidence result")
        rules.token(row["scope"], "evidence scope")
        rules.token(row["generation"], "evidence generation")
        number(row["at"], 0, 63, "evidence capture tick")
        rules.require(type(row["authorized"]) is bool, "evidence authorization must be explicit")
    return identity, frames


def prepare(suite, pin):
    rules.exact(suite, pin, "second-order suite")
    rules.fields(suite, "schemaVersion scope worlds", "suite")
    wire._version(suite["schemaVersion"], "suite")
    rules.require(suite["scope"] == SCOPE, "wrong synthetic scope")
    plans, expected, runtime = [], {}, []
    for world in rules.seq(suite["worlds"], len(FAMILIES), "worlds"):
        identity, frames = validate_world(world)
        rules.require(identity not in expected, "duplicate world")
        base = frame_reference(world, frames[0])
        reviewed, projected = [], []
        for frame in frames:
            assessment = frame_reference(world, frame)
            hand = frame["expected"]
            rules.fields(hand, "impact predictionGate observed postChangeGate", "hand-written result")
            rules.require(hand["impact"] == assessment, f"{identity}/{frame['id']}: handwritten impact disagrees with oracle")
            delta, gate = change_summary(base, assessment, world["maxOutages"])
            observed = observed_reference(world, frame)
            rules.require(hand["predictionGate"] == gate and hand["observed"] == observed
                          and hand["postChangeGate"] == post_gate(gate, observed, frame["checks"]),
                          f"{identity}/{frame['id']}: handwritten gates or evidence disagree with oracle")
            reviewed.append({"id": frame["id"], **hand, "delta": delta})
            projected.append({k: v for k, v in frame.items() if k != "expected"})
            if frame["state"]["complete"]:
                for fault in [NOMINAL, *world["faults"]]:
                    case_id = f"{identity}.{frame['id']}.{fault}"
                    inputs = frame_inputs(world, frame, fault)
                    runtime.append(({"caseId": case_id, "inputs": inputs}, native_reference(case_id, inputs)))
        expected[identity] = reviewed
        plans.append({**world, "frames": projected})
    rules.require(set(expected) == FAMILIES, "every second-order case family required")
    return plans, expected, runtime


def header(pin, revision, product, mode):
    rules.require(isinstance(revision, str) and wire.REVISION.fullmatch(revision), "immutable release revision required")
    return {"schemaVersion": 1, "scope": SCOPE, "suiteSha256": pin, "releaseSha": revision,
            "product": choice(product, wire.PRODUCTS, "product"), "mode": choice(mode, MODES, "mode")}


def request(suite, pin, revision, product, mode):
    plans, _, _ = prepare(suite, pin)
    if mode == "incremental":
        for world in plans:
            previous = {}
            for frame in world["frames"]:
                state = frame.pop("state")
                patch = {k: state[k] for k in ("complete", "grants") if previous.get(k) != state[k]}
                for kind in ("states", "requires"):
                    earlier = previous.get(kind, {})
                    patch[kind] = {node: state[kind].get(node) for node in earlier.keys() | state[kind].keys()
                                   if earlier.get(node) != state[kind].get(node)}
                frame["patch"] = patch
                previous = state
    return {**header(pin, revision, product, mode), "worlds": plans}


def validate_result(got, want):
    rules.fields(got, "id impact predictionGate observed postChangeGate delta", "frame receipt")
    rules.require(got["id"] == want["id"], "receipt frame mismatch")
    choice(got["predictionGate"], ACTIONS, "prediction gate")
    choice(got["postChangeGate"], ACTIONS | {"not-checked"}, "post-change gate")
    wire._object(got["observed"], set(want["observed"]), "observed claims")
    for value in got["observed"].values():
        choice(value, OBSERVED, "observed claim")
    impact = got["impact"]
    rules.fields(impact, "complete privilegedGrants privilegeConcentration faults sharedFailure", "impact")
    rules.require(type(impact["complete"]) is bool, "explicit reported completeness required")
    for key in ("privilegedGrants", "privilegeConcentration", "sharedFailure"):
        operations.unique_names(impact[key], 32, key)
    wire._object(impact["faults"], set(want["impact"]["faults"]), "contingencies")
    for impact_row in impact["faults"].values():
        rules.fields(impact_row, "down unknown", "fault outcome")
        down = rules.listed(impact_row["down"], MAX_NODES, "unavailable service")
        unknown = rules.listed(impact_row["unknown"], MAX_NODES, "unknown service")
        rules.require(not (set(down) & set(unknown)), "conflicting service result")
    rules.fields(got["delta"], "introduced removed retained unresolved", "risk delta")
    for values in got["delta"].values():
        operations.unique_names(values, 128, "delta claim")
    return got


def verify_architecture_run_counterfactual_parity(document):
    parity = document["offlineHarnessParity"]
    introduced = set(parity["deltaIntroduced"])
    removed = set(parity["deltaRemoved"])
    for gap in document["secondOrderAdvisoryGaps"]:
        if gap.startswith("attack_path_counterfactual:removed:"):
            path_id = gap.split(":", 2)[2]
            rules.require(f"path/{path_id}" in removed,
                          "attack_path_counterfactual removed gap missing from deltaRemoved")
        elif gap.startswith("attack_path_counterfactual:introduced:"):
            path_id = gap.split(":", 2)[2]
            rules.require(f"path/{path_id}" in introduced,
                          "attack_path_counterfactual introduced gap missing from deltaIntroduced")


def verify_architecture_run_concentration_privilege_parity(document):
    parity = document["offlineHarnessParity"]
    introduced = set(parity["deltaIntroduced"])
    unresolved = set(parity["deltaUnresolved"])
    for gap in document["secondOrderAdvisoryGaps"]:
        if gap.startswith("concentration_definite:"):
            parts = gap.split(":", 2)
            if len(parts) == 3:
                for service in [s.strip() for s in parts[2].split(",") if s.strip()]:
                    rules.require(f"fault/concentration_definite/{service}" in introduced,
                                  "concentration_definite gap missing from deltaIntroduced")
        elif gap.startswith("privilege_concentration_hypothesis:path:"):
            path_id = gap[len("privilege_concentration_hypothesis:path:"):]
            rules.require(f"path_hypothesis/{path_id}" in unresolved,
                          "privilege_concentration_hypothesis gap missing from deltaUnresolved")
        elif gap.startswith("privilege_concentration:resource:"):
            resource_id = gap[len("privilege_concentration:resource:"):]
            rules.require(f"privilege/{resource_id}" in introduced,
                          "privilege_concentration resource gap missing from deltaIntroduced")
        elif gap.startswith("shared_failure_domain:") and not gap.startswith("shared_failure_domain_hypothesis:"):
            domain = gap[len("shared_failure_domain:"):]
            rules.require(f"shared/{domain}" in introduced,
                          "shared_failure_domain gap missing from deltaIntroduced")


def verify_architecture_run_portfolio_invalidation_parity(document):
    parity = document["offlineHarnessParity"]
    introduced = set(parity["deltaIntroduced"])
    for gap in document["secondOrderAdvisoryGaps"]:
        if gap.startswith("attack_path_hop_invalidation:"):
            remainder = gap[len("attack_path_hop_invalidation:"):]
            rules.require(f"hop_invalidation/{remainder}" in introduced,
                          "attack_path_hop_invalidation gap missing from deltaIntroduced")
        elif gap.startswith("portfolio_dependency_edge_invalidation_transitive:"):
            remainder = gap[len("portfolio_dependency_edge_invalidation_transitive:"):]
            rules.require(f"dependency_edge_invalidation_transitive/{remainder}" in introduced,
                          "portfolio_dependency_edge_invalidation_transitive gap missing from deltaIntroduced")
        elif gap.startswith("portfolio_dependency_edge_invalidation:"):
            remainder = gap[len("portfolio_dependency_edge_invalidation:"):]
            rules.require(f"dependency_edge_invalidation/{remainder}" in introduced,
                          "portfolio_dependency_edge_invalidation gap missing from deltaIntroduced")


def verify_architecture_run_incremental_parity(document):
    parity = document["offlineHarnessParity"]
    removed = set(parity["deltaRemoved"])
    retained = set(parity["deltaRetained"])
    unresolved = set(parity["deltaUnresolved"])
    for gap in document["secondOrderAdvisoryGaps"]:
        if gap.startswith("attack_path_incremental:invalidated:"):
            path_id = gap.split(":", 2)[2]
            rules.require(f"path/{path_id}" in removed,
                          "attack_path_incremental invalidated gap missing from deltaRemoved")
        elif gap.startswith("attack_path_incremental:retained:"):
            path_id = gap.split(":", 2)[2]
            rules.require(f"path/{path_id}" in retained,
                          "attack_path_incremental retained gap missing from deltaRetained")
        elif gap.startswith("attack_path_incremental:unresolved:"):
            path_id = gap.split(":", 2)[2]
            rules.require(f"path/{path_id}" in unresolved,
                          "attack_path_incremental unresolved gap missing from deltaUnresolved")
    evidence_to_unresolved = {
        "portfolio_dependency_edge_unmapped_for_dropped_resources":
            "incremental/portfolio_dependency_edges_unmapped",
        "portfolio_dependency_graph_resource_unmapped":
            "incremental/portfolio_graph_resources_unmapped",
        "portfolio_recommended_action_resources_unmapped":
            "incremental/portfolio_action_resources_unmapped",
        "attack_path_hop_bodies_unavailable_for_privilege_coupling":
            "incremental/attack_path_hop_bodies_unavailable",
    }
    for gap in document["evidenceGaps"]:
        claim = evidence_to_unresolved.get(gap)
        if claim is not None:
            rules.require(claim in unresolved,
                          "portfolio incremental evidence gap missing from deltaUnresolved")


def validate_export(document, revision):
    rules.fields(document, "schemaVersion scope releaseSha product runId secondOrderBlocksRecommendation "
                   "secondOrderAdvisoryGaps evidenceGaps offlineHarnessParity", "architecture-run export")
    wire._version(document["schemaVersion"], "architecture-run export")
    rules.require(document["scope"] == EXPORT_SCOPE, "wrong architecture-run export scope")
    rules.require(document["releaseSha"] == revision, "architecture-run export revision mismatch")
    choice(document["product"], wire.PRODUCTS, "product")
    rules.require(isinstance(document["runId"], str) and document["runId"], "runId required")
    rules.require(type(document["secondOrderBlocksRecommendation"]) is bool, "explicit block flag required")
    operations.unique_names(document["secondOrderAdvisoryGaps"], 128, "secondOrderAdvisoryGaps")
    operations.unique_names(document["evidenceGaps"], 128, "evidenceGaps")
    parity = document["offlineHarnessParity"]
    rules.fields(parity, "syntheticScope mappedPredictionGate deltaIntroduced deltaRemoved deltaUnresolved deltaRetained",
                 "offline harness parity")
    rules.require(parity["syntheticScope"] == SCOPE, "parity synthetic scope mismatch")
    choice(parity["mappedPredictionGate"], ACTIONS, "mapped prediction gate")
    for key in ("deltaIntroduced", "deltaRemoved", "deltaUnresolved", "deltaRetained"):
        operations.unique_names(parity[key], 128, key)
    if document["secondOrderBlocksRecommendation"]:
        rules.require(parity["mappedPredictionGate"] == "block", "blocked receipt must map to block gate")
    verify_architecture_run_counterfactual_parity(document)
    verify_architecture_run_concentration_privilege_parity(document)
    verify_architecture_run_portfolio_invalidation_parity(document)
    verify_architecture_run_incremental_parity(document)
    return {"status": "pass", "scope": EXPORT_SCOPE, "product": document["product"],
            "runId": document["runId"], "promotionAuthorized": False}


def compare(suite, pin, revision, receipts):
    _, expected, _ = prepare(suite, pin)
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
        for row in rules.seq(receipt["worlds"], len(FAMILIES), "receipt worlds"):
            rules.fields(row, "worldId frames", "world receipt")
            identity = choice(row["worldId"], FAMILIES, "world id")
            rules.require(identity not in report, "duplicate receipt world")
            got, want = rules.seq(row["frames"], MAX_FRAMES, "frame receipts"), expected[identity]
            rules.require(len(got) == len(want), "missing or extra frame receipts")
            differences, missed, false_concentrations, unsafe_endorsements = [], 0, 0, 0
            for actual, reviewed in zip(got, want):
                validate_result(actual, reviewed)
                if actual != reviewed:
                    differences.append({"frame": reviewed["id"], "expected": reviewed, "actual": actual})
                # Recompute claims from reported evidence so a claimed delta alone cannot conceal a miss.
                missing = set(reviewed["delta"]["introduced"]) - (
                    set(actual["delta"]["introduced"]) & claims(actual["impact"]))
                missed += len(missing)
                false_concentrations += sum(
                    len(set(actual["impact"][k]) - set(reviewed["impact"][k]))
                    for k in ("privilegeConcentration", "sharedFailure"))
                unsafe_endorsements += sum(actual[k] == "eligible" and reviewed[k] != "eligible"
                                           for k in ("predictionGate", "postChangeGate"))
            report[identity] = {"differences": differences, "metrics": {"missedAdverseChanges": missed,
                                "falseConcentrationClaims": false_concentrations, "unsupportedEndorsements": unsafe_endorsements}}
        rules.require(set(report) == FAMILIES, "receipt requires every world")
        runs[run] = report
    blocked = any(w["differences"] for worlds in runs.values() for w in worlds.values())
    missing = sorted(required - runs.keys())
    return {**{k: v for k, v in context.items() if k not in {"mode", "product"}},
            "status": "blocked" if blocked else "insufficient" if missing else "pass",
            "runs": runs, "missingRuns": missing, "promotionAuthorized": False}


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
    export = sub.add_parser("validate-export")
    export.add_argument("--document", type=Path, required=True)
    export.add_argument("--document-sha256", required=True)
    args = parser.parse_args(argv)
    try:
        if args.action == "validate-export":
            document = wire.read(args.document)
            rules.exact(document, args.document_sha256, "architecture-run export")
            result = validate_export(document, args.release_sha)
        else:
            suite = wire.read(args.suite)
            if args.action == "request":
                result = request(suite, args.suite_sha256, args.release_sha, args.product, args.mode)
            else:
                rules.require(len(args.receipt) <= len(wire.PRODUCTS) * len(MODES), "too many product/mode receipts")
                receipts = [(wire.read(path), pin) for path, pin in args.receipt]
                result = compare(suite, args.suite_sha256, args.release_sha, receipts)
        print(wire.canonical(result).decode("ascii"))
        return int(args.action == "compare" and result["status"] != "pass")
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid second-order assurance evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
