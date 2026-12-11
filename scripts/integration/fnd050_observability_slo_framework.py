"""Reference observability and SLO framework packages (FND-050).

Latency, remediation throughput, error, queue depth, and safety-incident SLO
targets linked to FND-049 workflow durability. Does not provision dashboards or
alerting integrations.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_OBSERVABILITY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000500050")
_ROOT = Path(__file__).resolve().parents[2]
_DURABILITY_MODULE = _ROOT / "scripts" / "integration" / "fnd049_event_bus_workflow_durability.py"


def _load_durability_module():
    spec = importlib.util.spec_from_file_location(
        "fnd049_event_bus_workflow_durability", _DURABILITY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_observability_slo_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-050 document."""
    targets = document.get("sloTargets") or []

    return {
        "sloCount": len(targets),
        "latencySloCount": sum(
            1
            for row in targets
            if isinstance(row, dict) and row.get("metricKind") == "api_latency_p95"
        ),
        "safetySloCount": sum(
            1
            for row in targets
            if isinstance(row, dict) and row.get("metricKind") == "safety_incidents"
        ),
    }


def standard_slo_targets() -> list[dict]:
    """Reference SLO targets for offline fixtures."""
    return [
        {
            "sloId": "slo:api-latency-p95",
            "metricKind": "api_latency_p95",
            "objective": "99% of requests < 800ms over rolling window",
            "measurementWindow": "rolling_28d",
        },
        {
            "sloId": "slo:remediation-throughput",
            "metricKind": "remediation_throughput",
            "objective": "95% of remediation workflows complete within SLA",
            "measurementWindow": "rolling_7d",
        },
        {
            "sloId": "slo:error-rate",
            "metricKind": "error_rate",
            "objective": "Error budget burn < 2% per calendar month",
            "measurementWindow": "calendar_month",
        },
        {
            "sloId": "slo:queue-depth",
            "metricKind": "queue_depth",
            "objective": "Dead-letter and retry queues remain below escalation threshold",
            "measurementWindow": "rolling_7d",
        },
        {
            "sloId": "slo:safety-incidents",
            "metricKind": "safety_incidents",
            "objective": "Zero unchecked safety incidents per tenant per month",
            "measurementWindow": "calendar_month",
        },
    ]


def derive_observability_verdict(*, durability_verdict: str | None) -> dict:
    """Select observability posture from workflow durability verdict."""
    if durability_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Workflow durability blocked; observability SLO planning cannot proceed.",
        }

    if durability_verdict == "durability_gap":
        return {
            "verdict": "observability_gap",
            "rationale": "Durability gap; SLO targets remain advisory until messaging posture is plan-ready.",
        }

    if durability_verdict == "durability_plan_ready":
        return {
            "verdict": "slo_framework_ready",
            "rationale": "Durability plan ready; latency and queue-depth SLOs may proceed to owner implementation review.",
        }

    return {
        "verdict": "observability_gap",
        "rationale": "Workflow durability unknown; treat observability SLOs as gap until durability evidence exists.",
    }


def enrich_observability_slo_framework(
    document: dict,
    *,
    durability_document: dict | None = None,
) -> dict:
    """Populate SLO targets and observability verdict."""
    if not isinstance(document, dict):
        raise ValueError("Observability SLO document is required")

    enriched = dict(document)
    durability_posture = None

    if durability_document is not None:
        durability_posture = (durability_document.get("durabilityVerdict") or {}).get("verdict")

    enriched["sloTargets"] = standard_slo_targets()
    enriched["observabilityVerdict"] = derive_observability_verdict(durability_verdict=durability_posture)
    enriched["summary"] = summarize_observability_slo_document(enriched)
    enriched["observabilitySloFrameworkPlanningOnly"] = True

    return enriched


def build_observability_slo_framework_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    event_bus_workflow_durability_document_id: str | None = None,
    observability_slo_framework_document_id: str | None = None,
    warnings: list[str] | None = None,
    durability_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-050 observability SLO document."""
    warnings = warnings or []
    document_id = observability_slo_framework_document_id or str(
        uuid.uuid5(_OBSERVABILITY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "observabilitySloFrameworkDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "sloTargets": [],
        "observabilityVerdict": {
            "verdict": "blocked",
            "rationale": "pending observability evaluation",
        },
        "summary": {
            "sloCount": 0,
            "latencySloCount": 0,
            "safetySloCount": 0,
        },
        "observabilitySloFrameworkPlanningOnly": True,
        "warnings": warnings,
    }

    if event_bus_workflow_durability_document_id:
        document["eventBusWorkflowDurabilityDocumentId"] = event_bus_workflow_durability_document_id

    return enrich_observability_slo_framework(document, durability_document=durability_document)


def build_sample_offline_fixture_observability_slo_framework(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture observability tied to FND-049 durability_gap."""
    durability_mod = _load_durability_module()
    durability_document = durability_mod.build_sample_offline_fixture_event_bus_workflow_durability(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_observability_slo_framework"]

    return build_observability_slo_framework_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        event_bus_workflow_durability_document_id=durability_document["workflowDurabilityDocumentId"],
        warnings=warnings,
        durability_document=durability_document,
    )