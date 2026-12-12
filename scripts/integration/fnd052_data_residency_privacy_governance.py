"""Reference data residency and privacy governance packages (FND-052).

Retention, deletion, minimization, regional routing, and compliance policies
linked to FND-051 disaster recovery posture. Does not execute data deletion or
regional failover.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_RESIDENCY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000520052")
_ROOT = Path(__file__).resolve().parents[2]
_RECOVERY_MODULE = _ROOT / "scripts" / "integration" / "fnd051_disaster_recovery_kill_switch.py"


def _load_recovery_module():
    spec = importlib.util.spec_from_file_location(
        "fnd051_disaster_recovery_kill_switch", _RECOVERY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_residency_privacy_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-052 document."""
    policies = document.get("privacyPolicies") or []

    return {
        "policyCount": len(policies),
        "regionalRoutingPolicyCount": sum(
            1
            for row in policies
            if isinstance(row, dict) and row.get("policyKind") == "regional_routing"
        ),
        "retentionPolicyCount": sum(
            1
            for row in policies
            if isinstance(row, dict) and row.get("policyKind") == "retention"
        ),
    }


def standard_privacy_policies() -> list[dict]:
    """Reference privacy and residency policies for offline fixtures."""
    return [
        {
            "policyId": "priv:retention-evidence",
            "policyKind": "retention",
            "scope": "evidence_store",
        },
        {
            "policyId": "priv:deletion-dsr",
            "policyKind": "deletion",
            "scope": "tenant",
        },
        {
            "policyId": "priv:minimization-ingest",
            "policyKind": "minimization",
            "scope": "workspace",
        },
        {
            "policyId": "priv:regional-routing",
            "policyKind": "regional_routing",
            "scope": "tenant",
        },
        {
            "policyId": "priv:compliance-attestation",
            "policyKind": "compliance_attestation",
            "scope": "tenant",
        },
    ]


def derive_residency_privacy_verdict(*, disaster_recovery_verdict: str | None) -> dict:
    """Select residency posture from disaster recovery verdict."""
    if disaster_recovery_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Disaster recovery planning blocked; residency governance cannot proceed.",
        }

    if disaster_recovery_verdict == "recovery_gap":
        return {
            "verdict": "residency_gap",
            "rationale": "Recovery gap; retention and regional routing policies remain advisory until recovery posture is plan-ready.",
        }

    if disaster_recovery_verdict == "recovery_plan_ready":
        return {
            "verdict": "residency_governance_ready",
            "rationale": "Recovery plan ready; regional routing and retention policies may proceed to owner implementation review.",
        }

    return {
        "verdict": "residency_gap",
        "rationale": "Recovery posture unknown; treat residency governance as gap until recovery evidence exists.",
    }


def enrich_data_residency_privacy_governance(
    document: dict,
    *,
    recovery_document: dict | None = None,
) -> dict:
    """Populate privacy policies and residency verdict."""
    if not isinstance(document, dict):
        raise ValueError("Residency privacy document is required")

    enriched = dict(document)
    recovery_posture = None

    if recovery_document is not None:
        recovery_posture = (recovery_document.get("disasterRecoveryVerdict") or {}).get("verdict")

    enriched["privacyPolicies"] = standard_privacy_policies()
    enriched["residencyPrivacyVerdict"] = derive_residency_privacy_verdict(
        disaster_recovery_verdict=recovery_posture
    )
    enriched["summary"] = summarize_residency_privacy_document(enriched)
    enriched["dataResidencyPrivacyGovernancePlanningOnly"] = True

    return enriched


def build_data_residency_privacy_governance_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    disaster_recovery_kill_switch_document_id: str | None = None,
    data_residency_privacy_governance_document_id: str | None = None,
    warnings: list[str] | None = None,
    recovery_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-052 residency privacy document."""
    warnings = warnings or []
    document_id = data_residency_privacy_governance_document_id or str(
        uuid.uuid5(_RESIDENCY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "dataResidencyPrivacyGovernanceDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "privacyPolicies": [],
        "residencyPrivacyVerdict": {
            "verdict": "blocked",
            "rationale": "pending residency privacy evaluation",
        },
        "summary": {
            "policyCount": 0,
            "regionalRoutingPolicyCount": 0,
            "retentionPolicyCount": 0,
        },
        "dataResidencyPrivacyGovernancePlanningOnly": True,
        "warnings": warnings,
    }

    if disaster_recovery_kill_switch_document_id:
        document["disasterRecoveryKillSwitchDocumentId"] = disaster_recovery_kill_switch_document_id

    return enrich_data_residency_privacy_governance(document, recovery_document=recovery_document)


def build_sample_offline_fixture_data_residency_privacy_governance(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture residency tied to FND-051 recovery_gap."""
    recovery_mod = _load_recovery_module()
    recovery_document = recovery_mod.build_sample_offline_fixture_disaster_recovery_kill_switch(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_data_residency_privacy_governance"]

    return build_data_residency_privacy_governance_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        disaster_recovery_kill_switch_document_id=recovery_document["disasterRecoveryKillSwitchDocumentId"],
        warnings=warnings,
        recovery_document=recovery_document,
    )