"""Reference subscription entitlements and packaging packages (FND-055).

Feature gates, metering boundaries, billing tiers, and upgrade paths linked to
FND-054 free-tier posture. Does not configure Stripe or live entitlement enforcement.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ENTITLEMENTS_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000550055")
_ROOT = Path(__file__).resolve().parents[2]
_FREE_TIER_MODULE = _ROOT / "scripts" / "integration" / "fnd054_free_tier_assessment_isolation_quotas.py"


def _load_free_tier_module():
    spec = importlib.util.spec_from_file_location(
        "fnd054_free_tier_assessment_isolation_quotas", _FREE_TIER_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_entitlements_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-055 document."""
    gates = document.get("entitlementGates") or []

    return {
        "gateCount": len(gates),
        "featureGateCount": sum(
            1
            for row in gates
            if isinstance(row, dict) and row.get("gateKind") == "feature_gate"
        ),
        "upgradePathCount": sum(
            1
            for row in gates
            if isinstance(row, dict) and row.get("gateKind") == "upgrade_path"
        ),
    }


def standard_entitlement_gates() -> list[dict]:
    """Reference entitlement gates for offline fixtures."""
    return [
        {
            "gateId": "ent:feature-review-export",
            "gateKind": "feature_gate",
            "billingBoundary": "pilot",
        },
        {
            "gateId": "ent:metering-llm",
            "gateKind": "metering_boundary",
            "billingBoundary": "operate",
        },
        {
            "gateId": "ent:tier-operate",
            "gateKind": "billing_tier",
            "billingBoundary": "operate",
        },
        {
            "gateId": "ent:upgrade-free-to-pilot",
            "gateKind": "upgrade_path",
            "billingBoundary": "free_tier",
        },
    ]


def derive_entitlements_verdict(*, free_tier_verdict: str | None) -> dict:
    """Select entitlements posture from free-tier verdict."""
    if free_tier_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Free-tier planning blocked; subscription entitlements cannot proceed.",
        }

    if free_tier_verdict == "free_tier_gap":
        return {
            "verdict": "entitlements_gap",
            "rationale": "Free-tier gap; feature gates remain advisory until isolation quotas are plan-ready.",
        }

    if free_tier_verdict == "free_tier_plan_ready":
        return {
            "verdict": "entitlements_plan_ready",
            "rationale": "Free-tier plan ready; packaging boundaries may proceed to owner implementation review.",
        }

    return {
        "verdict": "entitlements_gap",
        "rationale": "Free-tier posture unknown; treat entitlements as gap until free-tier evidence exists.",
    }


def enrich_subscription_entitlements_packaging(
    document: dict,
    *,
    free_tier_document: dict | None = None,
) -> dict:
    """Populate entitlement gates and entitlements verdict."""
    if not isinstance(document, dict):
        raise ValueError("Entitlements document is required")

    enriched = dict(document)
    free_tier_posture = None

    if free_tier_document is not None:
        free_tier_posture = (free_tier_document.get("freeTierVerdict") or {}).get("verdict")

    enriched["entitlementGates"] = standard_entitlement_gates()
    enriched["entitlementsVerdict"] = derive_entitlements_verdict(free_tier_verdict=free_tier_posture)
    enriched["summary"] = summarize_entitlements_document(enriched)
    enriched["subscriptionEntitlementsPackagingPlanningOnly"] = True

    return enriched


def build_subscription_entitlements_packaging_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    free_tier_assessment_isolation_quotas_document_id: str | None = None,
    subscription_entitlements_packaging_document_id: str | None = None,
    warnings: list[str] | None = None,
    free_tier_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-055 entitlements document."""
    warnings = warnings or []
    document_id = subscription_entitlements_packaging_document_id or str(
        uuid.uuid5(_ENTITLEMENTS_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "subscriptionEntitlementsPackagingDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "entitlementGates": [],
        "entitlementsVerdict": {
            "verdict": "blocked",
            "rationale": "pending entitlements evaluation",
        },
        "summary": {
            "gateCount": 0,
            "featureGateCount": 0,
            "upgradePathCount": 0,
        },
        "subscriptionEntitlementsPackagingPlanningOnly": True,
        "warnings": warnings,
    }

    if free_tier_assessment_isolation_quotas_document_id:
        document["freeTierAssessmentIsolationQuotasDocumentId"] = (
            free_tier_assessment_isolation_quotas_document_id
        )

    return enrich_subscription_entitlements_packaging(document, free_tier_document=free_tier_document)


def build_sample_offline_fixture_subscription_entitlements_packaging(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture entitlements tied to FND-054 free_tier_gap."""
    free_tier_mod = _load_free_tier_module()
    free_tier_document = free_tier_mod.build_sample_offline_fixture_free_tier_assessment_isolation_quotas(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_subscription_entitlements_packaging"]

    return build_subscription_entitlements_packaging_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        free_tier_assessment_isolation_quotas_document_id=free_tier_document[
            "freeTierAssessmentIsolationQuotasDocumentId"
        ],
        warnings=warnings,
        free_tier_document=free_tier_document,
    )