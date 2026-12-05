"""Provision distinct, synthetic seals through normal draft intake and finalization."""

import uuid


DRAFTS = "/v1/architecture/draft"
ANSWERS = {
    "l0.actor.additional-kinds": "No other actors beyond the internal operations analyst.",
    "l0.pillar.cloud-target": "Azure",
    "l0.pillar.cost": "Keep the sandbox workload within USD 100 per month.",
    "l0.pillar.operations": "The reconciliation team owns the service and monitors failed receipt writes.",
    "l0.pillar.performance": "Support 10 synthetic receipts per second with a p95 under 500 ms.",
    "l0.pillar.reliability": "Restore the service in four hours with at most one hour of lost receipts.",
    "l0.pillar.security": "Internal users only and no PII. SQL is reachable only over a private endpoint.",
    "l0.pillar.sustainability": "Expire synthetic receipt data after 30 days. Scale idle compute down.",
}


def provision_pair(request, error):
    """Return target and wrong-review run IDs only when public export preflight passes."""
    request("PUT", "/v1/user/preferences/working-career-rehearsal-door", {"door": "rehearsal"}, expected=204)
    target, control = [
        _provision_review(request, purpose, error) for purpose in ("receipt reconciliation", "invoice reconciliation")
    ]
    if any(target[key] == control[key] for key in ("runId", "manifestId", "manifestHash")):
        raise error("expected separate reviews and independent sealed records")
    # The eligibility read does not download a ZIP or create a RunExported event.
    # In particular this must fail closed on Career evidence or measurement blockers.
    request("GET", f"/v1/architecture/review/{target['runId']}/exports")
    return target["runId"], control["runId"]


def provision_denial_review(request, error):
    """Create a seal through draft intake, without preempting the browser export attempt."""
    request("PUT", "/v1/user/preferences/working-career-rehearsal-door", {"door": "rehearsal"}, expected=204)
    return _provision_review(request, "receipt reconciliation", error)["runId"]


def _provision_review(request, purpose, error):
    intent = (
        f"Design a synthetic Azure API for {purpose}. An internal analyst records reconciliation events "
        "through the API, which stores them in a private Azure SQL database."
    )
    outcome = f"The internal analyst can retrieve a persisted synthetic event for {purpose}."
    draft = request("POST", DRAFTS, {"freeTextIntent": intent, "systemName": f"ZIP E2E {purpose}"}, expected=201)
    path = f"{DRAFTS}/{uuid.UUID(draft['draftId'])}"
    request("PATCH", path, {
        "expectedUpdatedUtc": draft["updatedUtc"],
        "businessOutcome": outcome,
        "focusedPilotModeEnabled": False,
        "actorSet": {"actors": [{
            "label": "Internal operations analyst", "kind": "Human", "trustOrigin": "Internal",
            "contract": "Sync", "origin": "Asserted", "confidence": 100,
        }]},
        "structuredBrief": {
            "confirmedConstraints": ["Azure SQL is private and the workload uses only synthetic data."],
            "confirmedRequiredCapabilities": ["Persist and retrieve synthetic reconciliation events."],
        },
    })
    if not request("POST", path + "/admit").get("admitted"):
        raise error(f"draft admission did not accept the synthetic {purpose} review")
    selection = request("GET", path + "/questions")["selection"]
    for question in selection["pendingMustQuestions"]:
        key = question["questionKey"]
        if key not in ANSWERS:
            raise error(f"no synthetic answer defined for required intake question {key}")
        request("POST", path + "/answer", {"questionKey": key, "answer": ANSWERS[key]})
    # Use the application's optimistic-concurrency token rather than overwriting draft changes.
    draft = request("GET", path)
    submitted = request("POST", path + "/submit", {"expectedUpdatedUtc": draft["updatedUtc"]})
    run_id = str(uuid.UUID(submitted["runId"]))
    request("POST", f"/v1/architecture/review/{run_id}/finalize")
    summary = request("GET", f"/v1/authority/reviews/{run_id}/buyer-summary")
    manifest_id = str(uuid.UUID(summary["run"]["goldenManifestId"]))
    seal = request("GET", f"/v1/authority/signed-review-records/{manifest_id}/summary")
    if str(uuid.UUID(seal["runId"])) != run_id or str(uuid.UUID(seal["manifestId"])) != manifest_id:
        raise error("published seal does not belong to the fixture review")
    manifest_hash = seal.get("manifestHash", "").strip().lower()
    if not manifest_hash:
        raise error("published seal does not have a manifest hash")
    print(f"sealed-export-fixture: {purpose} sealed through draft intake", flush=True)
    return {"runId": run_id, "manifestId": manifest_id, "manifestHash": manifest_hash}
