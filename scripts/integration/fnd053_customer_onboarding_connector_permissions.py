"""Reference customer onboarding and connector permission packages (FND-053).

Least-privilege read-only bootstrap, consent capture, and scope validation linked
to FND-052 residency governance. Does not provision live connectors or OAuth flows.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ONBOARDING_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000530053")
_ROOT = Path(__file__).resolve().parents[2]
_RESIDENCY_MODULE = _ROOT / "scripts" / "integration" / "fnd052_data_residency_privacy_governance.py"


def _load_residency_module():
    spec = importlib.util.spec_from_file_location(
        "fnd052_data_residency_privacy_governance", _RESIDENCY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_onboarding_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-053 document."""
    permissions = document.get("connectorPermissions") or []

    return {
        "permissionCount": len(permissions),
        "readOnlyBootstrapCount": sum(
            1
            for row in permissions
            if isinstance(row, dict) and row.get("permissionKind") == "read_only_bootstrap"
        ),
        "consentPermissionCount": sum(
            1
            for row in permissions
            if isinstance(row, dict) and row.get("permissionKind") == "consent_capture"
        ),
    }


def standard_connector_permissions() -> list[dict]:
    """Reference connector permission patterns for offline fixtures."""
    return [
        {
            "permissionId": "onb:read-only-bootstrap",
            "permissionKind": "read_only_bootstrap",
            "accessMode": "read_only",
        },
        {
            "permissionId": "onb:metadata-discovery",
            "permissionKind": "scope_validation",
            "accessMode": "read_metadata",
        },
        {
            "permissionId": "onb:consent-capture",
            "permissionKind": "consent_capture",
            "accessMode": "delegated_consent",
        },
        {
            "permissionId": "onb:least-privilege",
            "permissionKind": "least_privilege_enforcement",
            "accessMode": "read_only",
        },
    ]


def derive_onboarding_verdict(*, residency_privacy_verdict: str | None) -> dict:
    """Select onboarding posture from residency governance verdict."""
    if residency_privacy_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Residency governance blocked; connector onboarding cannot proceed.",
        }

    if residency_privacy_verdict == "residency_gap":
        return {
            "verdict": "onboarding_gap",
            "rationale": "Residency gap; read-only bootstrap and consent remain advisory until residency posture is governance-ready.",
        }

    if residency_privacy_verdict == "residency_governance_ready":
        return {
            "verdict": "onboarding_plan_ready",
            "rationale": "Residency governance ready; least-privilege bootstrap may proceed to owner implementation review.",
        }

    return {
        "verdict": "onboarding_gap",
        "rationale": "Residency posture unknown; treat connector onboarding as gap until residency evidence exists.",
    }


def enrich_customer_onboarding_connector_permissions(
    document: dict,
    *,
    residency_document: dict | None = None,
) -> dict:
    """Populate connector permissions and onboarding verdict."""
    if not isinstance(document, dict):
        raise ValueError("Onboarding document is required")

    enriched = dict(document)
    residency_posture = None

    if residency_document is not None:
        residency_posture = (residency_document.get("residencyPrivacyVerdict") or {}).get("verdict")

    enriched["connectorPermissions"] = standard_connector_permissions()
    enriched["onboardingVerdict"] = derive_onboarding_verdict(residency_privacy_verdict=residency_posture)
    enriched["summary"] = summarize_onboarding_document(enriched)
    enriched["customerOnboardingConnectorPermissionsPlanningOnly"] = True

    return enriched


def build_customer_onboarding_connector_permissions_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    data_residency_privacy_governance_document_id: str | None = None,
    customer_onboarding_connector_permissions_document_id: str | None = None,
    warnings: list[str] | None = None,
    residency_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-053 onboarding document."""
    warnings = warnings or []
    document_id = customer_onboarding_connector_permissions_document_id or str(
        uuid.uuid5(_ONBOARDING_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "customerOnboardingConnectorPermissionsDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "connectorPermissions": [],
        "onboardingVerdict": {
            "verdict": "blocked",
            "rationale": "pending onboarding evaluation",
        },
        "summary": {
            "permissionCount": 0,
            "readOnlyBootstrapCount": 0,
            "consentPermissionCount": 0,
        },
        "customerOnboardingConnectorPermissionsPlanningOnly": True,
        "warnings": warnings,
    }

    if data_residency_privacy_governance_document_id:
        document["dataResidencyPrivacyGovernanceDocumentId"] = data_residency_privacy_governance_document_id

    return enrich_customer_onboarding_connector_permissions(document, residency_document=residency_document)


def build_sample_offline_fixture_customer_onboarding_connector_permissions(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture onboarding tied to FND-052 residency_gap."""
    residency_mod = _load_residency_module()
    residency_document = residency_mod.build_sample_offline_fixture_data_residency_privacy_governance(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_customer_onboarding_connector_permissions"]

    return build_customer_onboarding_connector_permissions_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        data_residency_privacy_governance_document_id=residency_document[
            "dataResidencyPrivacyGovernanceDocumentId"
        ],
        warnings=warnings,
        residency_document=residency_document,
    )