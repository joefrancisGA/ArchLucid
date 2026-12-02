#!/usr/bin/env python3
"""Verify independently registered agreement targets on actual ArchLucid binaries."""

import argparse
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

import paired_engine_evaluation as pair
import run_paired_product_engines as product
import sample_engine_agreements as sampler
from run_product_agreement_pilot import require, run_comparison

FIXTURE = Path(__file__).with_name("agreement-pilots") / "archlucid-control-gap.json"
REVISIONS = product.REVISIONS
FAMILY = "security-baseline"
CONTROL_ID = "synthetic-encryption-at-rest"
SCOPES = ("unmaterialized-gap", "not-applicable", "incomplete-inspection")
EMISSION_CONTROL = "materialized-gap"
REGISTERED_MANIFEST_SHA256 = "0224fa8a96b650ddf348c4f83150dabec1d442b87671801fc03af1779208c83a"


def registered_inputs():
    fixture = pair.read(FIXTURE)
    partitions = pair.validate_fixture(fixture)
    require(fixture["product"] == "ArchLucid"
            and set(partitions) == {(FAMILY, scope) for scope in (*SCOPES, EMISSION_CONTROL)},
            "unexpected ArchLucid pilot scope")
    source = {
        "id": "authored-control-inspection",
        "revision": sampler.digest(fixture["evidence"]["verificationFacts"]),
        "locator": f"{FIXTURE.name}#/evidence/verificationFacts",
    }
    targets, checks = [], []
    for scope in SCOPES:
        target = {
            "family": FAMILY, "scopeKey": scope, "identity": CONTROL_ID,
            "assertionId": "applicable-control-missing", "valueType": "boolean",
            "checkId": "control-gap-" + scope,
        }
        targets.append({**target, "severity": "critical", "form": "positive_boolean_finding"})
        checks.append({**target, "version": "1", "oracle": "read_scalar",
                       "factId": "encryption-gap-inspection", "source": source})
    fixture_pin = sampler.digest(fixture)
    bundle = {"schemaVersion": 1, "fixtureSha256": fixture_pin, "checks": checks}
    manifest = {
        "schemaVersion": 1, "policyVersion": "offline-archlucid-control-gap/1",
        "dataClass": "reviewed_synthetic", "fixtureSha256": fixture_pin,
        "checkBundleSha256": sampler.digest(bundle), "selectionSeedSha256": pair.sha(b"fnd082-archlucid-control-gap-v1"),
        "samplesPerFrame": {level: len(SCOPES) if level == "critical" else 0 for level in sampler.SEVERITIES},
        "verificationLimits": {"checks": 3, "work": 64, "deadlineMs": 1500}, "targets": targets,
    }
    pin = sampler.digest(manifest)
    require(pin == REGISTERED_MANIFEST_SHA256, "ArchLucid pilot input drifted from the registered manifest pin")
    sampler.prepare(manifest, pin, fixture, bundle, partitions)
    return fixture, bundle, manifest, pin


def check_agreement(report, receipts):
    for receipt in receipts:
        require({(row["scopeKey"], row["status"]) for row in receipt["coverage"]}
                == {(scope, "complete") for scope in (*SCOPES, EMISSION_CONTROL)},
                "expected complete processing of each pinned graph")
        findings = receipt["findings"]
        require(len(findings) == 1 and findings[0]["scopeKey"] == EMISSION_CONTROL
                and findings[0]["identity"] == CONTROL_ID and findings[0]["sourceId"] == CONTROL_ID
                and findings[0]["semantics"]["severity"] == "Error"
                and findings[0]["semantics"]["status"] == "missing"
                and "example-db" in findings[0]["semantics"]["relatedNodeIds"],
                "expected exact native missing-control finding only in the materialized control")
    rows = {row["target"]["scopeKey"]: row for row in report["sampledResults"]}
    require(len(report["sampledResults"]) == len(SCOPES) and set(rows) == set(SCOPES)
            and not report["excludedTargets"], "expected three sampled shared-silence targets")
    for scope, outcome, expected in (
        ("unmaterialized-gap", "shared_false_negative", True),
        ("not-applicable", "confirmed_correct", False),
    ):
        row = rows[scope]
        proof = row["proof"] or {}
        require(row["frame"] == "shared_silence" and row["sharedValue"] is False
                and row["outcome"] == outcome and proof.get("oracle") == "read_scalar"
                and proof.get("expected") is expected, "unexpected independent verdict")
    unknown = rows["incomplete-inspection"]
    require(unknown["outcome"] == "unknown" and unknown["reason"] == "evidence_incomplete"
            and unknown["proof"] is None, "partial inspection produced an authoritative verdict")
    labels = report["fnd081LabelCandidates"]
    require(len(labels) == 1 and labels[0]["label"]["scopeKey"] == "unmaterialized-gap"
            and labels[0]["requiresIndependentCohortApproval"] is True
            and report["promotionAuthorized"] is False, "unexpected label or promotion approval")


def run(repo, output):
    fixture, checks, manifest, pin = registered_inputs()
    output.mkdir(exist_ok=False)
    for name, value in (("fixture", fixture), ("checks", checks), ("manifest", manifest)):
        product.save(output / (name + ".json"), value)
    (output / "manifest.sha256").write_text(pin + "\n", encoding="utf-8")
    builds, adapters = {}, {}
    with TemporaryDirectory(prefix="fnd082-archlucid-pilot-") as temp:
        for role, revision in REVISIONS.items():
            folder = Path(temp) / role
            folder.mkdir()
            adapters[role], binary_pin, source_pin = product.build(repo, folder, "ArchLucid", revision)
            builds[role] = {
                "binarySha256": binary_pin, "sourceSha256": source_pin,
                "engine": {"id": FAMILY, "revision": revision, "model": None, "promptVersion": None,
                           "adapterSha256": pair.sha(adapters[role].read_bytes())},
            }
        check_agreement(*run_comparison(output / "shared", fixture, checks, manifest, pin,
                                        builds, adapters, pair.ROLES))
    product.save(output / "build.json", {"sdk": product.SDK, "engines": builds, "reverseExecutionIdentical": True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=product.ROOT,
                        help="Git checkout with both pinned source revisions")
    parser.add_argument("--output", type=Path, required=True, help="new directory for offline pilot evidence")
    args = parser.parse_args()
    try:
        run(args.repo.resolve(), args.output.resolve())
    except (OSError, ValueError, subprocess.TimeoutExpired) as error:
        parser.exit(1, f"ArchLucid agreement pilot failed: {error}\n")
    print("ArchLucid: shared miss confirmed, correct silence verified, incomplete inspection unknown, "
          "exact native finding emitted for the materialized control")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
