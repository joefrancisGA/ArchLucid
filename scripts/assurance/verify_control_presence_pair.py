#!/usr/bin/env python3
"""Replay the exact synthetic ArchLucid control-presence disagreement."""

from __future__ import annotations

import argparse
from copy import deepcopy
from pathlib import Path
import sys

import paired_engine_evaluation as paired
import verify_divergent_findings as verifier

ROOT = Path(__file__).resolve().parent
CASE = "missing-security-control-status"
FAMILY = "security-baseline"
SCOPE = "unstored-status"
CONTROL = "demo-encryption"
RESOURCE = "database-node"
FACT = "reviewed-control-inventory"
QUERY = {"family": FAMILY, "scopeKey": SCOPE, "controlId": CONTROL, "resourceId": RESOURCE}


def digest(value):
    return paired.sha(paired.canonical(value))


def _inventory_fact(inventory):
    """Project only an explicit Boolean for the exact synthetic control and resource."""
    if not isinstance(inventory, dict) or type(inventory.get("schemaVersion")) is not int or (
        inventory["schemaVersion"], inventory.get("product"), inventory.get("caseId"),
        inventory.get("dataClass"), inventory.get("scopeKey"),
    ) != (1, "ArchLucid", CASE, "reviewed_synthetic", SCOPE):
        return None
    coverage = inventory.get("coverage")
    base = {"family": FAMILY, "scopeKey": SCOPE, "factId": FACT}
    if isinstance(coverage, str) and coverage in paired.STATES and coverage != "complete":
        return {**base, "status": coverage, "value": None, "references": []}
    rows = inventory.get("observations")
    if coverage != "complete" or not isinstance(rows, list) or len(rows) > 64:
        return None
    matches = [row for row in rows if isinstance(row, dict)
               and row.get("controlId") == CONTROL and row.get("resourceId") == RESOURCE]
    if len(matches) != 1:
        return None
    row = matches[0]
    reference = row.get("reference")
    if (type(row.get("present")) is not bool or not isinstance(reference, str)
            or not reference.startswith("synthetic-inventory:") or reference.strip() != reference
            or len(reference) > 160):
        return None
    return {**base, "status": "complete", "value": row["present"], "references": [reference]}


def verify_pair(fixture, plan, baseline, candidate, comparison, inventory, pins):
    originals = {
        "fixtureSha256": digest(fixture),
        "planSha256": digest(plan),
        "receiptSha256": {"baseline": digest(baseline), "candidate": digest(candidate)},
        "comparisonSha256": digest(comparison),
        "inventorySha256": digest(inventory),
    }
    if originals != pins:
        raise verifier.InputError("the exact comparison, receipt, or independent inventory pin differs")
    if (fixture.get("product"), fixture.get("caseId"), fixture["scope"].get("mode")) != (
        "ArchLucid", CASE, "synthetic"
    ):
        raise verifier.InputError("expected the pinned synthetic ArchLucid case")
    # Compare against the archived runner report. Matching these recorded digests
    # and receipts does not re-attest the historical binaries.
    replay = paired.compare(fixture, plan, baseline, candidate, loaded_adapter_hashes={
        side: plan[side]["adapterSha256"] for side in paired.ROLES
    })
    if paired.canonical(replay) != paired.canonical(comparison):
        raise verifier.InputError("original comparison does not match the validated receipts")

    result = [p for p in replay["partitions"] if (p["family"], p["scopeKey"]) == (FAMILY, SCOPE)]
    if len(result) != 1 or len(result[0]["outcomes"]) != 1:
        raise verifier.InputError("missing exact control disagreement")
    outcome = result[0]["outcomes"][0]
    if outcome["classification"] != "changed" or outcome["identity"] != CONTROL:
        raise verifier.InputError("expected the same control identity on both sides")
    native_claims = {"baseline": ("unknown", "Security control is present."),
               "candidate": ("Control status was not stored.", "Control status was not stored.")}
    for side, expected in native_claims.items():
        rows = outcome[side]
        if len(rows) != 1 or rows[0]["sourceId"] != CONTROL:
            raise verifier.InputError("expected one exact source observation")
        semantics = rows[0]["semantics"]
        if ((semantics.get("status"), semantics.get("impact")) != expected
                or semantics.get("relatedNodeIds") != ["control-node", RESOURCE]
                or "assertionId" in semantics or "asserted" in semantics):
            raise verifier.InputError("unexpected engine observation schema or scope")

    # Enrich a copy only. The candidate makes no presence assertion, so there
    # is no negative claim to infer from its wording or from receipt silence.
    fixture, plan, baseline, candidate = deepcopy((fixture, plan, baseline, candidate))
    projected = [row for row in baseline["findings"] if
                 (row["family"], row["scopeKey"], row["identity"]) == (FAMILY, SCOPE, CONTROL)]
    if len(projected) != 1 or {"verificationFacts", "projectedFromFnd078"} & fixture["evidence"].keys():
        raise verifier.InputError("unexpected pre-existing projection")
    assertion = "control-presence/v1:" + digest(QUERY)
    projected[0]["semantics"].update(assertionId=assertion, asserted=True)
    fact = _inventory_fact(inventory)
    fixture["evidence"].update(verificationFacts=[fact] if fact is not None else [],
                               projectedFromFnd078=originals)
    fixture_pin = digest(fixture)
    for document in (plan, baseline, candidate):
        document["fixtureSha256"] = fixture_pin
    bundle = {"schemaVersion": 1, "fixtureSha256": fixture_pin, "checks": [{
        "checkId": "archlucid-control-presence", "version": "synthetic-control-inventory/1",
        "family": FAMILY, "scopeKey": SCOPE, "identity": CONTROL, "assertionId": assertion,
        "valueType": "boolean", "oracle": "read_scalar", "factId": FACT,
        "source": {"id": FACT, "revision": pins["inventorySha256"],
                   "locator": "control-presence/independent-inventory.json"},
    }]}
    proof = verifier.verify(fixture, plan, baseline, candidate, bundle, digest(bundle))
    return {
        "upstreamPins": originals, "fixture": fixture, "plan": plan, "baseline": baseline,
        "candidate": candidate, "independentInventory": inventory, "checkBundle": bundle, "verification": proof,
    }


def archived_inputs():
    base = ROOT / "product-pairs"
    retained = base / "evidence" / "archlucid-control-status"
    independent = ROOT / "control-presence"
    return tuple(paired.read(p) for p in (
        base / "archlucid-control-status.json", retained / "plan.json",
        retained / "receipts" / "baseline.json", retained / "receipts" / "candidate.json",
        retained / "report.json", independent / "independent-inventory.json", independent / "pins.json",
    ))


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.parse_args()
    try:
        sys.stdout.buffer.write(paired.canonical(verify_pair(*archived_inputs())) + b"\n")
    except (paired.EvaluationError, verifier.InputError, OSError) as error:
        print(f"Control-presence replay failed: {error}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
