"""Reference event bus and workflow durability packages (FND-049).

Outbox, retry, idempotency, ordering, and dead-letter planning linked to FND-048
secrets governance. Does not provision message brokers or run workflow engines.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_DURABILITY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000490049")
_ROOT = Path(__file__).resolve().parents[2]
_SECRETS_MODULE = _ROOT / "scripts" / "integration" / "fnd048_secure_secrets_connector_credentials.py"


def _load_secrets_module():
    spec = importlib.util.spec_from_file_location(
        "fnd048_secure_secrets_connector_credentials", _SECRETS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_workflow_durability_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-049 document."""
    policies = document.get("durabilityPolicies") or []
    guarantees = document.get("messagingGuarantees") or []

    return {
        "policyCount": len(policies),
        "guaranteeCount": len(guarantees),
        "outboxPolicyCount": sum(
            1
            for row in policies
            if isinstance(row, dict) and row.get("pattern") == "transactional_outbox"
        ),
    }


def standard_durability_policies() -> list[dict]:
    """Reference durability patterns for offline fixtures."""
    return [
        {
            "policyId": "dur:outbox-remediation",
            "pattern": "transactional_outbox",
            "maxDeliveryAttempts": 5,
            "idempotencyKeyRequired": True,
        },
        {
            "policyId": "dur:retry-evidence",
            "pattern": "at_least_once_retry",
            "maxDeliveryAttempts": 8,
            "idempotencyKeyRequired": True,
        },
        {
            "policyId": "dur:ordered-tenant",
            "pattern": "ordered_partition",
            "maxDeliveryAttempts": 3,
            "idempotencyKeyRequired": False,
        },
        {
            "policyId": "dur:dlq-quarantine",
            "pattern": "dead_letter_quarantine",
            "maxDeliveryAttempts": 1,
            "idempotencyKeyRequired": True,
        },
    ]


def standard_messaging_guarantees() -> list[dict]:
    """Ordering scopes for durable workflow kinds."""
    return [
        {
            "guaranteeId": "msg:remediation",
            "workflowKind": "remediation_orchestration",
            "orderingScope": "per_tenant",
        },
        {
            "guaranteeId": "msg:evidence",
            "workflowKind": "evidence_ingest",
            "orderingScope": "per_workspace",
        },
    ]


def derive_durability_verdict(*, secrets_governance_verdict: str | None) -> dict:
    """Select workflow durability posture from secrets governance verdict."""
    if secrets_governance_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Secrets governance blocked; workflow durability planning cannot proceed.",
        }

    if secrets_governance_verdict == "governance_gap":
        return {
            "verdict": "durability_gap",
            "rationale": "Credential governance gap; outbox and retry policies remain advisory until secrets posture is ready.",
        }

    if secrets_governance_verdict == "governance_ready":
        return {
            "verdict": "durability_plan_ready",
            "rationale": "Secrets governance ready; transactional outbox and retry policies may proceed to owner implementation review.",
        }

    return {
        "verdict": "durability_gap",
        "rationale": "Secrets posture unknown; treat workflow durability as gap until governance evidence exists.",
    }


def enrich_event_bus_workflow_durability(
    document: dict,
    *,
    secrets_document: dict | None = None,
) -> dict:
    """Populate policies, guarantees, and durability verdict."""
    if not isinstance(document, dict):
        raise ValueError("Workflow durability document is required")

    enriched = dict(document)
    governance_verdict = None

    if secrets_document is not None:
        governance_verdict = (secrets_document.get("secretsGovernanceVerdict") or {}).get("verdict")

    enriched["durabilityPolicies"] = standard_durability_policies()
    enriched["messagingGuarantees"] = standard_messaging_guarantees()
    enriched["durabilityVerdict"] = derive_durability_verdict(secrets_governance_verdict=governance_verdict)
    enriched["summary"] = summarize_workflow_durability_document(enriched)
    enriched["workflowDurabilityPlanningOnly"] = True

    return enriched


def build_event_bus_workflow_durability_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    secrets_connector_credentials_document_id: str | None = None,
    workflow_durability_document_id: str | None = None,
    warnings: list[str] | None = None,
    secrets_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-049 workflow durability document."""
    warnings = warnings or []
    document_id = workflow_durability_document_id or str(
        uuid.uuid5(_DURABILITY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "workflowDurabilityDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "durabilityPolicies": [],
        "messagingGuarantees": [],
        "durabilityVerdict": {
            "verdict": "blocked",
            "rationale": "pending workflow durability evaluation",
        },
        "summary": {
            "policyCount": 0,
            "guaranteeCount": 0,
            "outboxPolicyCount": 0,
        },
        "workflowDurabilityPlanningOnly": True,
        "warnings": warnings,
    }

    if secrets_connector_credentials_document_id:
        document["secretsConnectorCredentialsDocumentId"] = secrets_connector_credentials_document_id

    return enrich_event_bus_workflow_durability(document, secrets_document=secrets_document)


def build_sample_offline_fixture_event_bus_workflow_durability(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture durability tied to FND-048 governance_gap."""
    secrets_mod = _load_secrets_module()
    secrets_document = secrets_mod.build_sample_offline_fixture_secure_secrets_connector_credentials(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_event_bus_workflow_durability"]

    return build_event_bus_workflow_durability_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        secrets_connector_credentials_document_id=secrets_document["secretsConnectorCredentialsDocumentId"],
        warnings=warnings,
        secrets_document=secrets_document,
    )