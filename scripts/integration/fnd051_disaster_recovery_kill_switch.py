"""Reference disaster recovery and kill-switch packages (FND-051).

Fail-safe stop, rollback, emergency disable, and operator recovery controls
linked to FND-050 observability SLO posture. Does not execute live failover or
kill-switch automation.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_RECOVERY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000510051")
_ROOT = Path(__file__).resolve().parents[2]
_OBSERVABILITY_MODULE = _ROOT / "scripts" / "integration" / "fnd050_observability_slo_framework.py"


def _load_observability_module():
    spec = importlib.util.spec_from_file_location(
        "fnd050_observability_slo_framework", _OBSERVABILITY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_disaster_recovery_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-051 document."""
    controls = document.get("recoveryControls") or []
    kill_switch_kinds = {"fail_safe_stop", "emergency_disable"}

    return {
        "controlCount": len(controls),
        "killSwitchControlCount": sum(
            1
            for row in controls
            if isinstance(row, dict) and row.get("controlKind") in kill_switch_kinds
        ),
        "operatorRecoveryControlCount": sum(
            1
            for row in controls
            if isinstance(row, dict) and row.get("controlKind") == "operator_recovery"
        ),
    }


def standard_recovery_controls() -> list[dict]:
    """Reference recovery and kill-switch controls for offline fixtures."""
    return [
        {
            "controlId": "dr:fail-safe-stop",
            "controlKind": "fail_safe_stop",
            "scope": "remediation_pipeline",
        },
        {
            "controlId": "dr:rollback-last-change",
            "controlKind": "rollback",
            "scope": "workspace",
        },
        {
            "controlId": "dr:emergency-disable",
            "controlKind": "emergency_disable",
            "scope": "tenant",
        },
        {
            "controlId": "dr:operator-recovery",
            "controlKind": "operator_recovery",
            "scope": "workspace",
        },
    ]


def derive_disaster_recovery_verdict(*, observability_verdict: str | None) -> dict:
    """Select disaster-recovery posture from observability SLO verdict."""
    if observability_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Observability SLO planning blocked; disaster recovery controls cannot proceed.",
        }

    if observability_verdict == "observability_gap":
        return {
            "verdict": "recovery_gap",
            "rationale": "Observability gap; kill-switch and rollback controls remain advisory until SLO posture is framework-ready.",
        }

    if observability_verdict == "slo_framework_ready":
        return {
            "verdict": "recovery_plan_ready",
            "rationale": "SLO framework ready; fail-safe stop and operator recovery plans may proceed to owner implementation review.",
        }

    return {
        "verdict": "recovery_gap",
        "rationale": "Observability posture unknown; treat disaster recovery as gap until SLO evidence exists.",
    }


def enrich_disaster_recovery_kill_switch(
    document: dict,
    *,
    observability_document: dict | None = None,
) -> dict:
    """Populate recovery controls and disaster-recovery verdict."""
    if not isinstance(document, dict):
        raise ValueError("Disaster recovery document is required")

    enriched = dict(document)
    observability_posture = None

    if observability_document is not None:
        observability_posture = (observability_document.get("observabilityVerdict") or {}).get("verdict")

    enriched["recoveryControls"] = standard_recovery_controls()
    enriched["disasterRecoveryVerdict"] = derive_disaster_recovery_verdict(
        observability_verdict=observability_posture
    )
    enriched["summary"] = summarize_disaster_recovery_document(enriched)
    enriched["disasterRecoveryKillSwitchPlanningOnly"] = True

    return enriched


def build_disaster_recovery_kill_switch_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    observability_slo_framework_document_id: str | None = None,
    disaster_recovery_kill_switch_document_id: str | None = None,
    warnings: list[str] | None = None,
    observability_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-051 disaster recovery document."""
    warnings = warnings or []
    document_id = disaster_recovery_kill_switch_document_id or str(
        uuid.uuid5(_RECOVERY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "disasterRecoveryKillSwitchDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "recoveryControls": [],
        "disasterRecoveryVerdict": {
            "verdict": "blocked",
            "rationale": "pending disaster recovery evaluation",
        },
        "summary": {
            "controlCount": 0,
            "killSwitchControlCount": 0,
            "operatorRecoveryControlCount": 0,
        },
        "disasterRecoveryKillSwitchPlanningOnly": True,
        "warnings": warnings,
    }

    if observability_slo_framework_document_id:
        document["observabilitySloFrameworkDocumentId"] = observability_slo_framework_document_id

    return enrich_disaster_recovery_kill_switch(document, observability_document=observability_document)


def build_sample_offline_fixture_disaster_recovery_kill_switch(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture recovery tied to FND-050 observability_gap."""
    observability_mod = _load_observability_module()
    observability_document = observability_mod.build_sample_offline_fixture_observability_slo_framework(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_disaster_recovery_kill_switch"]

    return build_disaster_recovery_kill_switch_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        observability_slo_framework_document_id=observability_document["observabilitySloFrameworkDocumentId"],
        warnings=warnings,
        observability_document=observability_document,
    )