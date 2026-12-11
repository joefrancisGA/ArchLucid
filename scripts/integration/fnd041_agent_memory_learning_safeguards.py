"""Reference agent memory and learning safeguard envelopes (FND-041).

Evidence-backed updates, feedback review queues, drift and poisoning controls
linked to FND-040 routing posture. Does not persist or mutate agent memory.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_MEMORY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000410041")
_ROOT = Path(__file__).resolve().parents[2]
_ROUTING_MODULE = _ROOT / "scripts" / "integration" / "fnd040_multi_model_routing_fallbacks.py"


def _load_routing_module():
    spec = importlib.util.spec_from_file_location(
        "fnd040_multi_model_routing_fallbacks", _ROUTING_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_memory_safeguards_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-041 document."""
    drift = document.get("driftControls") or []
    poisoning = document.get("poisoningControls") or []
    queues = document.get("feedbackReviewQueues") or []

    pending = sum(
        int(row.get("pendingCount", 0))
        for row in queues
        if isinstance(row, dict)
    )

    return {
        "memoryStoreCount": len(document.get("memoryStores") or []),
        "pendingFeedbackCount": pending,
        "enabledDriftControlCount": sum(
            1 for row in drift if isinstance(row, dict) and row.get("status") == "enabled"
        ),
        "quarantineControlCount": sum(
            1
            for row in poisoning
            if isinstance(row, dict) and row.get("untrustedSourceAction") == "quarantine"
        ),
    }


def standard_memory_stores() -> list[dict]:
    """Canonical memory store declarations for offline fixtures."""
    return [
        {
            "storeId": "store:session-scratch",
            "scope": "session_scratch",
            "retentionDays": 14,
            "tenantScoped": True,
        },
        {
            "storeId": "store:workspace-long-term",
            "scope": "workspace_long_term",
            "retentionDays": 180,
            "tenantScoped": True,
        },
        {
            "storeId": "store:operator-feedback",
            "scope": "operator_feedback",
            "retentionDays": 365,
            "tenantScoped": True,
        },
    ]


def standard_update_policies(*, strict_review: bool) -> list[dict]:
    """Evidence-backed update policies; strict mode enables human review gates."""
    return [
        {
            "policyId": "policy:evidence-backed-write",
            "requiresEvidenceCitation": True,
            "requiresHumanReview": strict_review,
            "allowUnattributedRetrieval": False,
        },
        {
            "policyId": "policy:feedback-ingest",
            "requiresEvidenceCitation": True,
            "requiresHumanReview": True,
            "allowUnattributedRetrieval": False,
        },
    ]


def standard_feedback_review_queues(*, pending_count: int) -> list[dict]:
    """Feedback queues awaiting human review when routing is degraded."""
    return [
        {
            "queueId": "queue:operator-feedback",
            "pendingCount": pending_count,
            "slaHours": 48,
        }
    ]


def standard_drift_controls(*, routing_verdict: str | None) -> list[dict]:
    """Drift controls tighten when routing leaves primary path."""
    drift_status = "enabled"

    if routing_verdict in {"fallback_active", "fail_closed"}:
        drift_status = "degraded"

    return [
        {
            "controlId": "drift:policy-alignment",
            "status": drift_status,
            "maxPolicyDriftScore": 0.12,
        },
        {
            "controlId": "drift:tool-scope",
            "status": "enabled",
            "maxPolicyDriftScore": 0.08,
        },
    ]


def standard_poisoning_controls() -> list[dict]:
    """Poisoning controls quarantine untrusted sources by default."""
    return [
        {
            "controlId": "poison:connector-payload",
            "untrustedSourceAction": "quarantine",
            "failClosed": True,
        },
        {
            "controlId": "poison:retrieval-chunk",
            "untrustedSourceAction": "human_review",
            "failClosed": True,
        },
    ]


def derive_memory_learning_verdict(
    *,
    routing_verdict: str | None,
    drift_controls: list[dict],
) -> dict:
    """Select memory learning posture from routing and drift control health."""
    if routing_verdict == "fail_closed":
        return {
            "verdict": "blocked",
            "rationale": "Routing fail-closed; memory learning blocked until routes recover.",
        }

    degraded_drift = any(
        isinstance(row, dict) and row.get("status") == "degraded" for row in drift_controls
    )

    if routing_verdict == "fallback_active" or degraded_drift:
        return {
            "verdict": "human_review_required",
            "rationale": "Fallback routing or degraded drift control requires human review before learning commits.",
        }

    if routing_verdict == "primary_available":
        return {
            "verdict": "learning_allowed",
            "rationale": "Primary route available and drift controls enabled within thresholds.",
        }

    return {
        "verdict": "quarantine_active",
        "rationale": "Routing posture unknown; quarantine untrusted memory updates.",
    }


def enrich_agent_memory_learning_safeguards(
    document: dict,
    *,
    routing_document: dict | None = None,
) -> dict:
    """Populate stores, policies, controls, and learning verdict."""
    if not isinstance(document, dict):
        raise ValueError("Memory safeguards document is required")

    enriched = dict(document)
    routing_verdict = None

    if routing_document is not None:
        routing_verdict = (routing_document.get("routingDecision") or {}).get("verdict")

    strict_review = routing_verdict in {"fallback_active", "fail_closed"}
    pending = 3 if routing_verdict == "fallback_active" else 0
    drift_controls = standard_drift_controls(routing_verdict=routing_verdict)

    enriched["memoryStores"] = standard_memory_stores()
    enriched["updatePolicies"] = standard_update_policies(strict_review=strict_review)
    enriched["feedbackReviewQueues"] = standard_feedback_review_queues(pending_count=pending)
    enriched["driftControls"] = drift_controls
    enriched["poisoningControls"] = standard_poisoning_controls()
    enriched["memoryLearningVerdict"] = derive_memory_learning_verdict(
        routing_verdict=routing_verdict,
        drift_controls=drift_controls,
    )
    enriched["summary"] = summarize_memory_safeguards_document(enriched)
    enriched["evidenceGatedLearningOnly"] = True

    return enriched


def build_agent_memory_learning_safeguards_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    routing_document_id: str | None = None,
    memory_safeguards_document_id: str | None = None,
    warnings: list[str] | None = None,
    routing_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-041 agent memory safeguards document."""
    warnings = warnings or []
    document_id = memory_safeguards_document_id or str(
        uuid.uuid5(_MEMORY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "memorySafeguardsDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "memoryStores": [],
        "updatePolicies": [],
        "feedbackReviewQueues": [],
        "driftControls": [],
        "poisoningControls": [],
        "memoryLearningVerdict": {
            "verdict": "blocked",
            "rationale": "pending memory safeguards evaluation",
        },
        "summary": {
            "memoryStoreCount": 0,
            "pendingFeedbackCount": 0,
            "enabledDriftControlCount": 0,
            "quarantineControlCount": 0,
        },
        "evidenceGatedLearningOnly": True,
        "warnings": warnings,
    }

    if routing_document_id:
        document["routingDocumentId"] = routing_document_id

    return enrich_agent_memory_learning_safeguards(document, routing_document=routing_document)


def build_sample_offline_fixture_agent_memory_learning_safeguards(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture memory safeguards tied to FND-040 fallback_active routing."""
    routing_mod = _load_routing_module()
    routing_document = routing_mod.build_sample_offline_fixture_multi_model_routing(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_agent_memory_learning_safeguards"]

    return build_agent_memory_learning_safeguards_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        routing_document_id=routing_document["routingDocumentId"],
        warnings=warnings,
        routing_document=routing_document,
    )