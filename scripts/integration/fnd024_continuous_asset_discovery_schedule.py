"""Reference continuous asset discovery schedule documents (FND-024).

Defines read-only exchange policies for freshness SLAs, triggers, backpressure,
and cost caps. Does not run a production scheduler or cloud discovery jobs.
"""
from __future__ import annotations

import uuid

_SCHEDULE_NAMESPACE = uuid.UUID("b0e4f5a8-1a37-4024-d053-000000240024")


def summarize_discovery_schedule_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-024 document."""
    if not isinstance(document, dict):
        raise ValueError("Discovery schedule document is required")

    triggers = document.get("triggers") or []
    lanes = document.get("discoveryLanes") or []

    return {
        "slaCount": len(document.get("freshnessSlas") or []),
        "triggerCount": len(triggers),
        "enabledTriggerCount": sum(1 for trigger in triggers if isinstance(trigger, dict) and trigger.get("enabled") is True),
        "discoveryLaneCount": len(lanes),
        "enabledDiscoveryLaneCount": sum(1 for lane in lanes if isinstance(lane, dict) and lane.get("enabled") is True),
    }


def build_continuous_asset_discovery_schedule_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    freshness_slas: list[dict],
    triggers: list[dict],
    backpressure_policy: dict,
    cost_caps: dict,
    discovery_lanes: list[dict] | None = None,
    graph_document_id: str | None = None,
    schedule_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-024 discovery schedule exchange document."""
    if not freshness_slas:
        raise ValueError("At least one freshness SLA is required")

    if not triggers:
        raise ValueError("At least one trigger is required")

    _validate_backpressure(backpressure_policy)
    _validate_cost_caps(cost_caps)
    discovery_lanes = discovery_lanes or []
    warnings = warnings or []
    document_id = schedule_document_id or str(
        uuid.uuid5(_SCHEDULE_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "scheduleDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "freshnessSlas": freshness_slas,
        "triggers": triggers,
        "backpressurePolicy": backpressure_policy,
        "costCaps": cost_caps,
        "discoveryLanes": discovery_lanes,
        "readOnly": True,
        "warnings": warnings,
    }

    if graph_document_id:
        document["graphDocumentId"] = graph_document_id

    document["summary"] = summarize_discovery_schedule_document(document)

    return document


def _validate_backpressure(policy: dict) -> None:
    if not isinstance(policy, dict):
        raise ValueError("Backpressure policy is required")

    if policy.get("maxConcurrentRuns", 0) < 1:
        raise ValueError("maxConcurrentRuns must be at least 1")

    if policy.get("queueDepthCap", -1) < 0:
        raise ValueError("queueDepthCap must be non-negative")


def _validate_cost_caps(caps: dict) -> None:
    if not isinstance(caps, dict):
        raise ValueError("Cost caps are required")

    if caps.get("maxApiCallsPerHour", -1) < 0:
        raise ValueError("maxApiCallsPerHour must be non-negative")

    if caps.get("maxResourceHoursPerDay", -1) < 0:
        raise ValueError("maxResourceHoursPerDay must be non-negative")


def build_sample_offline_fixture_schedule_document(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T04:00:00Z",
) -> dict:
    """Fixture schedule for declared-graph offline discovery lanes (no live cloud calls)."""
    return build_continuous_asset_discovery_schedule_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        graph_document_id=declared_topology_graph["graphDocumentId"],
        evaluated_at=evaluated_at,
        freshness_slas=[
            {
                "slaId": "sla:topology-graph",
                "targetKind": "topology_graph",
                "maxAgeSeconds": 86400,
                "priority": "high",
            },
            {
                "slaId": "sla:inventory-snapshot",
                "targetKind": "inventory_snapshot",
                "maxAgeSeconds": 43200,
                "priority": "medium",
            },
        ],
        triggers=[
            {
                "triggerId": "trigger:nightly-cron",
                "triggerKind": "cron",
                "enabled": True,
                "cronExpression": "0 2 * * *",
            },
            {
                "triggerId": "trigger:inventory-event",
                "triggerKind": "event",
                "enabled": True,
                "eventType": "securenow.inventory.capture.completed",
            },
            {
                "triggerId": "trigger:manual-operator",
                "triggerKind": "manual",
                "enabled": False,
            },
        ],
        backpressure_policy={
            "maxConcurrentRuns": 2,
            "queueDepthCap": 16,
            "deferralStrategy": "defer_to_next_window",
        },
        cost_caps={
            "maxApiCallsPerHour": 5000,
            "maxResourceHoursPerDay": 4.0,
        },
        discovery_lanes=[
            {
                "laneId": "lane:azure-declared-fixture",
                "provider": "offline_fixture",
                "scopeRef": "fixture:declared-topology-graph",
                "enabled": True,
            }
        ],
        warnings=["offline_fixture_lane_only"],
    )