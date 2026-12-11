"""Reference defensive hypothesis falsification documents (FND-026).

Assembles competing vulnerability hypotheses, records falsification checks, and
recomputes uncertainty summaries. Does not run live exploit or verification engines.
"""
from __future__ import annotations

import uuid

_FALSIFICATION_NAMESPACE = uuid.UUID("d3e4f5a6-b7c8-4901-8026-000000260026")


def summarize_hypothesis_falsification_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-026 document."""
    if not isinstance(document, dict):
        raise ValueError("Hypothesis falsification document is required")

    hypotheses = document.get("hypotheses") or []
    status_counts = {
        "open": 0,
        "supported": 0,
        "falsified": 0,
        "inconclusive": 0,
    }

    for hypothesis in hypotheses:
        if not isinstance(hypothesis, dict):
            continue

        status = hypothesis.get("status")

        if status in status_counts:
            status_counts[status] += 1

    return {
        "competingSetCount": len(document.get("competingHypothesisSets") or []),
        "hypothesisCount": len(hypotheses),
        "openHypothesisCount": status_counts["open"],
        "falsifiedHypothesisCount": status_counts["falsified"],
        "supportedHypothesisCount": status_counts["supported"],
        "inconclusiveHypothesisCount": status_counts["inconclusive"],
    }


def apply_falsification_checks(document: dict) -> dict:
    """Update hypothesis statuses from falsification check results (reference rules)."""
    if not isinstance(document, dict):
        raise ValueError("Hypothesis falsification document is required")

    enriched = dict(document)
    hypotheses = [dict(row) for row in enriched.get("hypotheses") or []]
    hypotheses_by_id = {row["hypothesisId"]: row for row in hypotheses if row.get("hypothesisId")}

    for check in enriched.get("falsificationChecks") or []:
        if not isinstance(check, dict):
            continue

        hypothesis = hypotheses_by_id.get(check.get("hypothesisId"))

        if hypothesis is None:
            continue

        result = check.get("result")

        if result == "falsifies":
            hypothesis["status"] = "falsified"
            hypothesis["confidence"] = "low"
        elif result == "supports" and hypothesis.get("status") == "open":
            hypothesis["status"] = "supported"
        elif result == "inconclusive" and hypothesis.get("status") == "open":
            hypothesis["status"] = "inconclusive"

    enriched["hypotheses"] = list(hypotheses_by_id.values())
    enriched["summary"] = summarize_hypothesis_falsification_document(enriched)

    return enriched


def build_defensive_hypothesis_falsification_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    competing_hypothesis_sets: list[dict],
    hypotheses: list[dict],
    falsification_checks: list[dict] | None = None,
    graph_document_id: str | None = None,
    hypothesis_falsification_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-026 hypothesis falsification exchange document."""
    if not competing_hypothesis_sets:
        raise ValueError("At least one competing hypothesis set is required")

    if not hypotheses:
        raise ValueError("At least one hypothesis is required")

    _validate_competing_sets(competing_hypothesis_sets, hypotheses)
    warnings = warnings or []
    falsification_checks = falsification_checks or []
    document_id = hypothesis_falsification_document_id or str(
        uuid.uuid5(_FALSIFICATION_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "hypothesisFalsificationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "competingHypothesisSets": competing_hypothesis_sets,
        "hypotheses": hypotheses,
        "falsificationChecks": falsification_checks,
        "readOnly": True,
        "warnings": warnings,
    }

    if graph_document_id:
        document["graphDocumentId"] = graph_document_id

    document = apply_falsification_checks(document)

    return document


def build_sample_offline_fixture_falsification_document(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T06:00:00Z",
) -> dict:
    """Fixture competing hypotheses for declared-graph offline assessment."""
    return build_defensive_hypothesis_falsification_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        graph_document_id=declared_topology_graph["graphDocumentId"],
        evaluated_at=evaluated_at,
        competing_hypothesis_sets=[
            {
                "setId": "set:public-storage-vs-mis-tagged-private",
                "title": "Competing explanations for blob exposure risk",
                "hypothesisIds": [
                    "hyp:public-blob-container",
                    "hyp:private-blob-mis-tagged",
                ],
            }
        ],
        hypotheses=[
            {
                "hypothesisId": "hyp:public-blob-container",
                "setId": "set:public-storage-vs-mis-tagged-private",
                "statement": "Storage account allows anonymous public blob access.",
                "vulnerabilityClass": "exposed_endpoint",
                "status": "open",
                "confidence": "medium",
            },
            {
                "hypothesisId": "hyp:private-blob-mis-tagged",
                "setId": "set:public-storage-vs-mis-tagged-private",
                "statement": "Blob container is private; exposure signal is a tagging error.",
                "vulnerabilityClass": "misconfiguration",
                "status": "open",
                "confidence": "medium",
            },
        ],
        falsification_checks=[
            {
                "checkId": "check:offline-fixture-private-acl",
                "hypothesisId": "hyp:public-blob-container",
                "checkKind": "offline_fixture",
                "result": "falsifies",
                "evaluatedAt": evaluated_at,
                "evidenceRefs": ["evidence:fixture-declared-graph-storage-acl"],
            },
            {
                "checkId": "check:offline-fixture-tag-audit",
                "hypothesisId": "hyp:private-blob-mis-tagged",
                "checkKind": "counter_evidence",
                "result": "supports",
                "evaluatedAt": evaluated_at,
                "evidenceRefs": ["evidence:fixture-declared-graph-tagging"],
            },
        ],
        warnings=["offline_fixture_checks_only"],
    )


def _validate_competing_sets(competing_hypothesis_sets: list[dict], hypotheses: list[dict]) -> None:
    hypothesis_ids = {row.get("hypothesisId") for row in hypotheses if isinstance(row, dict)}
    set_ids = set()

    for competing_set in competing_hypothesis_sets:
        if not isinstance(competing_set, dict):
            raise ValueError("Competing hypothesis set is required")

        set_id = competing_set.get("setId")

        if not set_id:
            raise ValueError("setId is required on competing hypothesis sets")

        if set_id in set_ids:
            raise ValueError("Duplicate competing setId: %s" % set_id)

        set_ids.add(set_id)
        member_ids = competing_set.get("hypothesisIds") or []

        if len(member_ids) < 2:
            raise ValueError("Competing sets require at least two hypothesisIds")

        for member_id in member_ids:
            if member_id not in hypothesis_ids:
                raise ValueError("Unknown hypothesisId in competing set: %s" % member_id)