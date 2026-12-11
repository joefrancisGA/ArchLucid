"""Reference customer ROI and operational savings metrics packages (FND-056)."""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ROI_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000560056")
_ROOT = Path(__file__).resolve().parents[2]
_ENTITLEMENTS_MODULE = _ROOT / "scripts" / "integration" / "fnd055_subscription_entitlements_packaging.py"


def _load_entitlements_module():
    spec = importlib.util.spec_from_file_location(
        "fnd055_subscription_entitlements_packaging", _ENTITLEMENTS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_roi_document(document: dict) -> dict:
    metrics = document.get("roiMetrics") or []

    return {
        "metricCount": len(metrics),
        "hoursSavedMetricCount": sum(
            1 for row in metrics if isinstance(row, dict) and row.get("metricKind") == "hours_saved"
        ),
        "economicOutcomeMetricCount": sum(
            1 for row in metrics if isinstance(row, dict) and row.get("metricKind") == "economic_outcome"
        ),
    }


def standard_roi_metrics() -> list[dict]:
    return [
        {
            "metricId": "roi:hours-saved-review",
            "metricKind": "hours_saved",
            "verificationLevel": "owner_attested",
        },
        {
            "metricId": "roi:avoided-exposure",
            "metricKind": "avoided_exposure",
            "verificationLevel": "evidence_linked",
        },
        {
            "metricId": "roi:economic-outcome",
            "metricKind": "economic_outcome",
            "verificationLevel": "pilot_scoped",
        },
    ]


def derive_roi_metrics_verdict(*, entitlements_verdict: str | None) -> dict:
    if entitlements_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Entitlements planning blocked; ROI metrics cannot proceed.",
        }

    if entitlements_verdict == "entitlements_gap":
        return {
            "verdict": "roi_metrics_gap",
            "rationale": "Entitlements gap; ROI metrics remain advisory until packaging is plan-ready.",
        }

    if entitlements_verdict == "entitlements_plan_ready":
        return {
            "verdict": "roi_metrics_ready",
            "rationale": "Entitlements plan ready; verified savings metrics may proceed to owner review.",
        }

    return {
        "verdict": "roi_metrics_gap",
        "rationale": "Entitlements unknown; treat ROI metrics as gap until packaging evidence exists.",
    }


def enrich_customer_roi_operational_savings_metrics(
    document: dict,
    *,
    entitlements_document: dict | None = None,
) -> dict:
    if not isinstance(document, dict):
        raise ValueError("ROI document is required")

    enriched = dict(document)
    posture = None

    if entitlements_document is not None:
        posture = (entitlements_document.get("entitlementsVerdict") or {}).get("verdict")

    enriched["roiMetrics"] = standard_roi_metrics()
    enriched["roiMetricsVerdict"] = derive_roi_metrics_verdict(entitlements_verdict=posture)
    enriched["summary"] = summarize_roi_document(enriched)
    enriched["customerRoiOperationalSavingsPlanningOnly"] = True

    return enriched


def build_customer_roi_operational_savings_metrics_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    subscription_entitlements_packaging_document_id: str | None = None,
    customer_roi_operational_savings_metrics_document_id: str | None = None,
    warnings: list[str] | None = None,
    entitlements_document: dict | None = None,
) -> dict:
    warnings = warnings or []
    document_id = customer_roi_operational_savings_metrics_document_id or str(
        uuid.uuid5(_ROI_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "customerRoiOperationalSavingsMetricsDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "roiMetrics": [],
        "roiMetricsVerdict": {"verdict": "blocked", "rationale": "pending ROI evaluation"},
        "summary": {"metricCount": 0, "hoursSavedMetricCount": 0, "economicOutcomeMetricCount": 0},
        "customerRoiOperationalSavingsPlanningOnly": True,
        "warnings": warnings,
    }

    if subscription_entitlements_packaging_document_id:
        document["subscriptionEntitlementsPackagingDocumentId"] = subscription_entitlements_packaging_document_id

    return enrich_customer_roi_operational_savings_metrics(document, entitlements_document=entitlements_document)


def build_sample_offline_fixture_customer_roi_operational_savings_metrics(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    ent_mod = _load_entitlements_module()
    entitlements_document = ent_mod.build_sample_offline_fixture_subscription_entitlements_packaging(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_customer_roi_operational_savings_metrics"]

    return build_customer_roi_operational_savings_metrics_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        subscription_entitlements_packaging_document_id=entitlements_document[
            "subscriptionEntitlementsPackagingDocumentId"
        ],
        warnings=warnings,
        entitlements_document=entitlements_document,
    )