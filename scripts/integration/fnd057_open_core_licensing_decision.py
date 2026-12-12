"""Reference open-core versus proprietary licensing decision packages (FND-057)."""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_LICENSING_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000570057")
_ROOT = Path(__file__).resolve().parents[2]
_ROI_MODULE = _ROOT / "scripts" / "integration" / "fnd056_customer_roi_operational_savings_metrics.py"


def _load_roi_module():
    spec = importlib.util.spec_from_file_location(
        "fnd056_customer_roi_operational_savings_metrics", _ROI_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_licensing_document(document: dict) -> dict:
    aspects = document.get("licensingAspects") or []

    return {
        "aspectCount": len(aspects),
        "contributionPolicyCount": sum(
            1
            for row in aspects
            if isinstance(row, dict) and row.get("aspectKind") == "contribution_policy"
        ),
        "licenseModelCount": sum(
            1 for row in aspects if isinstance(row, dict) and row.get("aspectKind") == "license_model"
        ),
    }


def standard_licensing_aspects() -> list[dict]:
    return [
        {
            "aspectId": "lic:contribution-policy",
            "aspectKind": "contribution_policy",
            "reviewLevel": "owner_attested",
        },
        {
            "aspectId": "lic:ip-boundary",
            "aspectKind": "ip_boundary",
            "reviewLevel": "legal_review",
        },
        {
            "aspectId": "lic:license-model",
            "aspectKind": "license_model",
            "reviewLevel": "board_ready",
        },
    ]


def derive_licensing_verdict(*, roi_metrics_verdict: str | None) -> dict:
    if roi_metrics_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "ROI metrics planning blocked; licensing decision cannot proceed.",
        }

    if roi_metrics_verdict == "roi_metrics_gap":
        return {
            "verdict": "licensing_gap",
            "rationale": "ROI metrics gap; licensing aspects remain advisory until savings evidence is plan-ready.",
        }

    if roi_metrics_verdict == "roi_metrics_ready":
        return {
            "verdict": "licensing_decision_ready",
            "rationale": "ROI metrics plan ready; open-core licensing may proceed to owner legal review.",
        }

    return {
        "verdict": "licensing_gap",
        "rationale": "ROI metrics unknown; treat licensing as gap until operational savings evidence exists.",
    }


def enrich_open_core_licensing_decision(
    document: dict,
    *,
    roi_document: dict | None = None,
) -> dict:
    if not isinstance(document, dict):
        raise ValueError("Licensing document is required")

    enriched = dict(document)
    posture = None

    if roi_document is not None:
        posture = (roi_document.get("roiMetricsVerdict") or {}).get("verdict")

    enriched["licensingAspects"] = standard_licensing_aspects()
    enriched["licensingVerdict"] = derive_licensing_verdict(roi_metrics_verdict=posture)
    enriched["summary"] = summarize_licensing_document(enriched)
    enriched["openCoreLicensingDecisionPlanningOnly"] = True

    return enriched


def build_open_core_licensing_decision_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    customer_roi_operational_savings_metrics_document_id: str | None = None,
    open_core_licensing_decision_document_id: str | None = None,
    warnings: list[str] | None = None,
    roi_document: dict | None = None,
) -> dict:
    warnings = warnings or []
    document_id = open_core_licensing_decision_document_id or str(
        uuid.uuid5(_LICENSING_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "openCoreLicensingDecisionDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "licensingAspects": [],
        "licensingVerdict": {"verdict": "blocked", "rationale": "pending licensing evaluation"},
        "summary": {"aspectCount": 0, "contributionPolicyCount": 0, "licenseModelCount": 0},
        "openCoreLicensingDecisionPlanningOnly": True,
        "warnings": warnings,
    }

    if customer_roi_operational_savings_metrics_document_id:
        document["customerRoiOperationalSavingsMetricsDocumentId"] = (
            customer_roi_operational_savings_metrics_document_id
        )

    return enrich_open_core_licensing_decision(document, roi_document=roi_document)


def build_sample_offline_fixture_open_core_licensing_decision(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    roi_mod = _load_roi_module()
    roi_document = roi_mod.build_sample_offline_fixture_customer_roi_operational_savings_metrics(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_open_core_licensing_decision"]

    return build_open_core_licensing_decision_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        customer_roi_operational_savings_metrics_document_id=roi_document[
            "customerRoiOperationalSavingsMetricsDocumentId"
        ],
        warnings=warnings,
        roi_document=roi_document,
    )