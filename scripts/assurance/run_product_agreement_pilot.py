#!/usr/bin/env python3
"""FND-082 offline shared-miss control using unmodified FND-078 product receipts."""

import argparse
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

import paired_engine_evaluation as pair
import run_paired_product_engines as product
import sample_engine_agreements as sampler
from verify_divergent_findings import reachability_assertion_id

FIXTURE = Path(__file__).with_name("agreement-pilots") / "securenow-two-hop.json"
REVISIONS = {
    "legacy-a": "fd78d06a9da3750a9f2d2799862c975e927d95e2",
    "legacy-b": "1118f429d56e6cdcc06f5a0acf70289a69233e81",
    "corrected": "6604b63a24def3d3e33a19f997f63e6a0db5f5da",
}
FAMILY = "securenow-intended-reachability"
SCOPES = ("complete-route", "complete-isolated", "truncated")
QUERY = {"start": "source", "target": "archive", "maxHops": 2}
# Calculated from the authored two-hop path using the native identity contract,
# before running the adapters. A corrected receipt must independently match it.
ARCHIVE_ID = "84ad760391dfa9245db2b7094c61c5fc894564c6b9c03e043327361f99e684a1"
REGISTERED_MANIFEST_SHA256 = "e891e98daf17ef73dedafc3ed5a4639e8d634011db863882d7a9e57b393ea073"


def require(condition, message):
    if not condition:
        raise pair.EvaluationError(message)


def registered_inputs():
    fixture = pair.read(FIXTURE)
    partitions = pair.validate_fixture(fixture)
    require(fixture["product"] == "SecureNow"
            and set(partitions) == {(FAMILY, scope) for scope in SCOPES}, "unexpected product pilot scope")
    assertion = reachability_assertion_id(QUERY)
    reference = fixture["evidence"]["verificationFacts"]
    source = {"id": "hand-enumerated-toy-archive", "revision": sampler.digest(reference),
              "locator": "securenow-two-hop.json#/evidence/verificationFacts"}
    targets, entries = [], []
    for scope in SCOPES:
        target = {"family": FAMILY, "scopeKey": scope, "identity": ARCHIVE_ID,
                  "assertionId": assertion, "valueType": "boolean", "checkId": "graph-" + scope}
        targets.append({**target, "severity": "critical", "form": "positive_boolean_finding"})
        entries.append({**target, "version": "1", "oracle": "bounded_reachability",
                        "factId": "archive-reference", "source": source})
    fixture_pin = sampler.digest(fixture)
    checks = {"schemaVersion": 1, "fixtureSha256": fixture_pin, "checks": entries}
    manifest = {
        "schemaVersion": 1, "policyVersion": "offline-common-mode-pilot/1", "dataClass": "reviewed_synthetic",
        "fixtureSha256": fixture_pin, "checkBundleSha256": sampler.digest(checks),
        "selectionSeedSha256": pair.sha(b"fnd082-toy-archive-v1"),
        "samplesPerFrame": {level: 3 if level == "critical" else 0 for level in sampler.SEVERITIES},
        "verificationLimits": {"checks": 3, "work": 64, "deadlineMs": 1500}, "targets": targets,
    }
    pin = sampler.digest(manifest)
    require(pin == REGISTERED_MANIFEST_SHA256, "pilot input drifted from the registered manifest pin")
    sampler.prepare(manifest, pin, fixture, checks, partitions)
    return fixture, checks, manifest, pin


def run_comparison(folder, fixture, checks, manifest, pin, builds, adapters, names):
    folder.mkdir()
    plan = {"schemaVersion": 1, "fixtureSha256": manifest["fixtureSha256"]}
    plan.update({role: builds[name]["engine"] for role, name in zip(pair.ROLES, names)})
    launchers = {role: adapters[name] for role, name in zip(pair.ROLES, names)}
    comparison = pair.run_pair(fixture, plan, launchers, retain_receipts=folder / "receipts")
    require(comparison == pair.run_pair(fixture, plan, launchers, order=pair.ROLES[::-1]),
            "reversing executable order changed the comparison")
    receipts = tuple(pair.read(folder / "receipts" / (role + ".json")) for role in pair.ROLES)
    report = sampler.sample(fixture, plan, *receipts, checks, manifest, pin, original=comparison)
    for name, value in (("plan", plan), ("comparison", comparison), ("agreement", report)):
        product.save(folder / (name + ".json"), value)
    return report, receipts


def check_legacy(report, receipts):
    for receipt in receipts:
        require(not receipt["findings"], "unexpected observation in the legacy pair")
    rows = {row["target"]["scopeKey"]: row for row in report["sampledResults"]}
    require(len(report["sampledResults"]) == 2 and set(rows) == set(SCOPES[:2]),
            "expected two sampled complete scopes")
    for scope, outcome, observed in (("complete-route", "shared_false_negative", True),
                                      ("complete-isolated", "confirmed_correct", False)):
        row = rows[scope]
        require(row["outcome"] == outcome and row["frame"] == "shared_silence"
                and row["sharedValue"] is False and row["proof"]["expected"] is observed
                and row["proof"]["oracle"] == "bounded_reachability", "unexpected independent verdict")
    excluded = report["excludedTargets"]
    require(len(excluded) == 1 and excluded[0]["target"]["scopeKey"] == "truncated"
            and excluded[0]["state"] == "unknown" and excluded[0]["reason"] == "paired_coverage_incomplete",
            "partial engine coverage entered the truth denominator")
    labels = report["fnd081LabelCandidates"]
    require(len(labels) == 1 and labels[0]["label"]["scopeKey"] == "complete-route"
            and labels[0]["requiresIndependentCohortApproval"] is True and report["promotionAuthorized"] is False,
            "unexpected label candidate or release approval")


def check_corrected(report, receipts):
    added = [row for row in receipts[1]["findings"] if row["scopeKey"] == "complete-route"]
    require(len(added) == 1 and added[0]["identity"] == ARCHIVE_ID
            and added[0]["semantics"]["terminal"] == QUERY["target"]
            and added[0]["semantics"]["hopCount"] == QUERY["maxHops"]
            and added[0]["semantics"]["insufficientEvidence"] is False,
            "corrected binary did not recover the pre-registered native finding")
    rows = report["sampledResults"]
    require(len(rows) == 1 and rows[0]["target"]["scopeKey"] == "complete-isolated"
            and rows[0]["outcome"] == "confirmed_correct", "corrected pair lost the correct-silence control")
    exclusions = {row["target"]["scopeKey"]: row for row in report["excludedTargets"]}
    require(set(exclusions) == {"complete-route", "truncated"}
            and exclusions["complete-route"]["state"] == "outside_agreement"
            and exclusions["complete-route"]["reason"] == "divergent_finding"
            and exclusions["truncated"]["state"] == "unknown"
            and not report["fnd081LabelCandidates"],
            "corrected disagreement or incomplete coverage was treated as a shared miss")


def run(repo, output):
    fixture, checks, manifest, pin = registered_inputs()
    output.mkdir(exist_ok=False)
    # Freeze the registered inputs before running or reading any engine output.
    for name, value in (("fixture", fixture), ("checks", checks), ("manifest", manifest)):
        product.save(output / (name + ".json"), value)
    (output / "manifest.sha256").write_text(pin + "\n", encoding="utf-8")
    builds, adapters = {}, {}
    with TemporaryDirectory(prefix="fnd082-product-pilot-") as temp:
        for name, revision in REVISIONS.items():
            folder = Path(temp) / name
            folder.mkdir()
            adapters[name], binary_pin, source_pin = product.build(repo, folder, "SecureNow", revision)
            builds[name] = {"binarySha256": binary_pin, "sourceSha256": source_pin,
                            "engine": {"id": FAMILY, "revision": revision, "model": None, "promptVersion": None,
                                       "adapterSha256": pair.sha(adapters[name].read_bytes())}}
        legacy = run_comparison(output / "legacy", fixture, checks, manifest, pin,
                                builds, adapters, ("legacy-a", "legacy-b"))
        check_legacy(*legacy)
        corrected = run_comparison(output / "corrected-control", fixture, checks, manifest, pin,
                                   builds, adapters, ("legacy-a", "corrected"))
        check_corrected(*corrected)
    product.save(output / "build.json", {"sdk": product.SDK, "engines": builds, "reverseExecutionIdentical": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=product.ROOT,
                        help="Git checkout with the three pinned source snapshots available locally")
    parser.add_argument("--output", type=Path, required=True, help="new directory for offline pilot evidence")
    args = parser.parse_args()
    try:
        run(args.repo.resolve(), args.output.resolve())
    except (OSError, ValueError, subprocess.TimeoutExpired) as error:
        parser.exit(1, f"product agreement pilot failed: {error}\n")
    print("SecureNow: shared miss confirmed, correct silence verified, truncated scope unknown, "
          "corrected receipt recovered the pre-registered finding")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
