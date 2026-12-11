"""Reference free-tier assessment isolation and quota packages (FND-054).

Public-IP and architecture assessment metering plus anti-abuse controls linked to
FND-053 onboarding posture. Does not enforce live quotas or billing meters.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_FREE_TIER_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000540054")
_ROOT = Path(__file__).resolve().parents[2]
_ONBOARDING_MODULE = _ROOT / "scripts" / "integration" / "fnd053_customer_onboarding_connector_permissions.py"


def _load_onboarding_module():
    spec = importlib.util.spec_from_file_location(
        "fnd053_customer_onboarding_connector_permissions", _ONBOARDING_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_free_tier_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-054 document."""
    quotas = document.get("isolationQuotas") or []
    assessment_kinds = {"public_ip_assessment", "architecture_assessment"}

    return {
        "quotaCount": len(quotas),
        "assessmentQuotaCount": sum(
            1
            for row in quotas
            if isinstance(row, dict) and row.get("quotaKind") in assessment_kinds
        ),
        "antiAbuseQuotaCount": sum(
            1
            for row in quotas
            if isinstance(row, dict) and row.get("quotaKind") == "anti_abuse_throttle"
        ),
    }


def standard_isolation_quotas() -> list[dict]:
    """Reference free-tier quotas for offline fixtures."""
    return [
        {
            "quotaId": "ft:public-ip-assessment",
            "quotaKind": "public_ip_assessment",
            "limitDescription": "Isolated sandbox per anonymous session; no cross-tenant graph reuse",
        },
        {
            "quotaId": "ft:architecture-assessment",
            "quotaKind": "architecture_assessment",
            "limitDescription": "Bounded architecture assessment runs per rolling day",
        },
        {
            "quotaId": "ft:metering-cap",
            "quotaKind": "metering_cap",
            "limitDescription": "Token and compute metering cap before upgrade prompt",
        },
        {
            "quotaId": "ft:anti-abuse-throttle",
            "quotaKind": "anti_abuse_throttle",
            "limitDescription": "Rate limit and anomaly throttle on assessment ingress",
        },
    ]


def derive_free_tier_verdict(*, onboarding_verdict: str | None) -> dict:
    """Select free-tier posture from connector onboarding verdict."""
    if onboarding_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Connector onboarding blocked; free-tier isolation planning cannot proceed.",
        }

    if onboarding_verdict == "onboarding_gap":
        return {
            "verdict": "free_tier_gap",
            "rationale": "Onboarding gap; assessment quotas remain advisory until connector permissions are plan-ready.",
        }

    if onboarding_verdict == "onboarding_plan_ready":
        return {
            "verdict": "free_tier_plan_ready",
            "rationale": "Onboarding plan ready; public-IP assessment isolation may proceed to owner implementation review.",
        }

    return {
        "verdict": "free_tier_gap",
        "rationale": "Onboarding posture unknown; treat free-tier quotas as gap until onboarding evidence exists.",
    }


def enrich_free_tier_assessment_isolation_quotas(
    document: dict,
    *,
    onboarding_document: dict | None = None,
) -> dict:
    """Populate isolation quotas and free-tier verdict."""
    if not isinstance(document, dict):
        raise ValueError("Free-tier document is required")

    enriched = dict(document)
    onboarding_posture = None

    if onboarding_document is not None:
        onboarding_posture = (onboarding_document.get("onboardingVerdict") or {}).get("verdict")

    enriched["isolationQuotas"] = standard_isolation_quotas()
    enriched["freeTierVerdict"] = derive_free_tier_verdict(onboarding_verdict=onboarding_posture)
    enriched["summary"] = summarize_free_tier_document(enriched)
    enriched["freeTierAssessmentIsolationQuotasPlanningOnly"] = True

    return enriched


def build_free_tier_assessment_isolation_quotas_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    customer_onboarding_connector_permissions_document_id: str | None = None,
    free_tier_assessment_isolation_quotas_document_id: str | None = None,
    warnings: list[str] | None = None,
    onboarding_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-054 free-tier document."""
    warnings = warnings or []
    document_id = free_tier_assessment_isolation_quotas_document_id or str(
        uuid.uuid5(_FREE_TIER_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "freeTierAssessmentIsolationQuotasDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "isolationQuotas": [],
        "freeTierVerdict": {
            "verdict": "blocked",
            "rationale": "pending free-tier evaluation",
        },
        "summary": {
            "quotaCount": 0,
            "assessmentQuotaCount": 0,
            "antiAbuseQuotaCount": 0,
        },
        "freeTierAssessmentIsolationQuotasPlanningOnly": True,
        "warnings": warnings,
    }

    if customer_onboarding_connector_permissions_document_id:
        document["customerOnboardingConnectorPermissionsDocumentId"] = (
            customer_onboarding_connector_permissions_document_id
        )

    return enrich_free_tier_assessment_isolation_quotas(document, onboarding_document=onboarding_document)


def build_sample_offline_fixture_free_tier_assessment_isolation_quotas(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture free-tier tied to FND-053 onboarding_gap."""
    onboarding_mod = _load_onboarding_module()
    onboarding_document = onboarding_mod.build_sample_offline_fixture_customer_onboarding_connector_permissions(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_free_tier_assessment_isolation_quotas"]

    return build_free_tier_assessment_isolation_quotas_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        customer_onboarding_connector_permissions_document_id=onboarding_document[
            "customerOnboardingConnectorPermissionsDocumentId"
        ],
        warnings=warnings,
        onboarding_document=onboarding_document,
    )