#!/usr/bin/env python3
"""Verify a pinned FND-081 bundle as a required preflight or as a non-authorizing shadow."""

import argparse
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import sys

import evaluate_engine_promotion as gate
import paired_engine_evaluation as paired

APPROVAL_FIELDS = (
    "targetReleaseSha baselineReleaseSha policySha256 cohortSha256 runSha256 "
    "observationsSha256 approvedAtUtc expiresAtUtc"
)
MAX_APPROVAL_AGE = timedelta(days=7)


def timestamp(value):
    gate.require(isinstance(value, str) and value.endswith("Z"), "expected UTC approval timestamp")
    return datetime.fromisoformat(value[:-1] + "+00:00")


def verify(bundle, approval, target, now, *, shadow=False):
    gate.schema(approval, APPROVAL_FIELDS, "protected release approval pins")
    gate.require(target == gate.hex_pin(approval["targetReleaseSha"], paired.REVISION, "approved release"),
                 "release approval does not select this candidate")
    issued, expires = map(timestamp, (approval["approvedAtUtc"], approval["expiresAtUtc"]))
    gate.require(issued <= now < expires <= issued + MAX_APPROVAL_AGE, "release approval is not current")

    policy = paired.read(bundle / "policy.json")
    cohort = paired.read(bundle / "cohort.json")
    run = paired.read(bundle / "paired-run.json")
    policy_pin, cohort_pin, run_pin = [approval[key] for key in ("policySha256", "cohortSha256", "runSha256")]
    report = gate.evaluate(policy, policy_pin, cohort, cohort_pin, run, run_pin, target)
    gate.require(set(report["candidateEnginePins"]) == paired.PRODUCTS, "release requires both products")
    shadow_identity = {}
    if shadow:
        rollback = gate.hex_pin(approval["baselineReleaseSha"], paired.REVISION, "approved rollback release")
        gate.require(report["baselineReleaseSha"] == rollback, "approval does not select the observed rollback release")
        shadow_identity = {"candidateReleaseSha": target, "rollbackReleaseSha": rollback,
                           "rollbackIdentityVerified": False}
    if report["decision"] != "pass":
        return report["decision"], {
            **shadow_identity,
            "advisorySha256": gate.digest(report),
            "reasonCodes": sorted({reason["code"] for reason in report["reasons"]}),
        }

    plan = gate.rehearsal(report, gate.digest(report), target, approval["baselineReleaseSha"],
                          policy_pin, cohort_pin, run_pin)
    restoration = gate.validate_restoration(plan, paired.read(bundle / "observations.json"),
                                            approval["observationsSha256"])
    return "pass", restoration


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--candidate", required=True)
    parser.add_argument("--bundle", required=True, type=Path)
    parser.add_argument("--receipt", required=True, type=Path)
    parser.add_argument("--shadow", action="store_true", help="write a separate advisory receipt without authorizing promotion")
    args = parser.parse_args()
    decision = "invalid"
    evidence = {}
    candidate = args.candidate if paired.REVISION.fullmatch(args.candidate) else None
    try:
        approval = paired.decode(os.environ.get("FND081_APPROVAL_PINS", "").encode("utf-8"), "approval pins")
        decision, evidence = verify(args.bundle, approval, candidate, datetime.now(timezone.utc), shadow=args.shadow)
    except (OSError, ValueError, TypeError, AttributeError, RecursionError, OverflowError):
        # Do not include errors which might echo private release evidence or pins.
        pass
    try:
        with args.receipt.open("x", encoding="utf-8") as handle:
            receipt = {"schemaVersion": 1, "kind": "fnd081-release-preflight", "targetReleaseSha": candidate,
                       "decision": decision, "evidence": evidence}
            if args.shadow:
                receipt.update(kind="fnd081-release-shadow", promotionAuthorized=False)
            json.dump(receipt, handle, indent=2, sort_keys=True)
            handle.write("\n")
    except OSError:
        print("FND-081 could not write its release preflight receipt.", file=sys.stderr)
        return 2
    mode = "shadow" if args.shadow else "preflight"
    print(f"FND-081 engine promotion {mode}: {decision}")
    return 0 if decision == "pass" else 1 if decision in {"block", "insufficient"} else 2


if __name__ == "__main__":
    sys.exit(main())
