#!/usr/bin/env python3
"""Verify the recorded December 1 Hasher B attribution. Never writes a baseline."""

import base64
import hashlib
import json
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[2]
COHORT = ROOT / "tests/golden-cohort/cohort.json"
EVIDENCE = ROOT / "tests/golden-cohort/evidence/december-2026-hasher-b.json"
ANCHOR = "gc-001"
PURPOSE = "historical-drift-diagnostic-not-lock-input"
CHANGED_FIELDS = ("services", "datastores", "committedArtifactInventory")
# Match any JSON string literal used as a top-level key (supports digits/underscores/hyphens
# and escaped characters). We decode the captured token via json.loads in split_fields().
FIELD_START = re.compile(rb'^  ("(?:\\.|[^"\\])*"):\s', re.MULTILINE)


def split_fields(raw):
    """Split this recorded indented projection without changing escaped bytes."""
    doc = json.loads(raw)
    starts = list(FIELD_START.finditer(raw))
    names = [json.loads(m[1].decode("utf-8")) for m in starts]
    if not starts or not isinstance(doc, dict) or names != list(doc) or len(names) != len(set(names)):
        raise ValueError("invalid captured Hasher B top-level fields")
    ends = [m.start() for m in starts[1:]] + [len(raw)]
    if len(names) != len(starts) or len(names) != len(ends):
        raise ValueError("invalid captured Hasher B top-level fields")
    return raw[:starts[0].start()], {
        name: raw[start.start():end] for name, start, end in zip(names, starts, ends)
    }


def substitute_case(raw, case):
    if not isinstance(case, str) or not re.fullmatch(r"gc-[0-9]{3}", case):
        raise ValueError("invalid cohort case ID")
    marker = f'"GoldenCohort_{ANCHOR}"'.encode("ascii")
    if json.loads(raw).get("systemName") != f"GoldenCohort_{ANCHOR}" or raw.count(marker) != 1:
        raise ValueError("captured systemName must contain exactly one anchor")
    return raw.replace(marker, f'"GoldenCohort_{case}"'.encode("ascii"), 1)


def verify(lock, evidence):
    if (
        evidence.get("schemaVersion") != 1
        or evidence.get("purpose") != PURPOSE
        or evidence.get("anchorCaseId") != ANCHOR
    ):
        raise ValueError("unrecognized historical evidence format")
    before = base64.b64decode(evidence["novemberHasherBInputBase64"], validate=True)
    after = base64.b64decode(evidence["decemberHasherBInputBase64"], validate=True)
    before_prefix, before_fields = split_fields(before)
    after_prefix, after_fields = split_fields(after)
    if before_prefix != after_prefix or list(before_fields) != list(after_fields):
        raise ValueError("captured projections differ in field order or framing")
    changes = tuple(name for name in before_fields if before_fields[name] != after_fields[name])
    if changes != CHANGED_FIELDS:
        raise ValueError(f"unexpected changed Hasher B fields: {', '.join(changes)}")

    locked = {}
    for row in lock["items"]:
        case = row["id"]
        if case in locked:
            raise ValueError(f"duplicate locked case: {case}")
        locked[case] = row["expectedCommittedManifestSha256"]
    observed = evidence["decemberAuthorityObservations"]
    if set(locked) != {f"gc-{index:03}" for index in range(1, 21)} or set(locked) != set(observed):
        raise ValueError("expected exactly gc-001 through gc-020 on both sides")

    unavailable = 0
    for case, lock_sha in locked.items():
        if hashlib.sha256(substitute_case(before, case)).hexdigest() != lock_sha.lower():
            raise ValueError(f"{case}: November reconstruction does not match the locked SHA")
        row = observed[case]
        if hashlib.sha256(substitute_case(after, case)).hexdigest() != row["observedAuthoritySha256"].lower():
            raise ValueError(f"{case}: December reconstruction does not match the observed SHA")
        if row["legacyCategoryEvidence"] != "unavailable":
            raise ValueError(f"{case}: expected a recorded unavailable legacy category check")
        unavailable += 1
    return len(locked), changes, unavailable


def main():
    try:
        count, changes, unavailable = verify(json.loads(COHORT.read_bytes()), json.loads(EVIDENCE.read_bytes()))
    except (OSError, ValueError, KeyError, TypeError) as error:
        raise SystemExit(f"December golden-cohort attribution not verified: {error}") from error
    print(f"Verified {count}/{count} November locked hashes and {count}/{count} observed December Authority hashes.")
    print(f"Changed Hasher B fields: {', '.join(changes)}.")
    print(f"Recorded legacy category evidence: unavailable in {unavailable}/{count} December cases.")


if __name__ == "__main__":
    main()
