"""Reference multi-tenant isolation verification packages (FND-047).

Cross-tenant test matrix and boundary assertions linked to FND-046 optimizer
posture. Does not execute live cross-tenant probes or production audits.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ISOLATION_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000470047")
_ROOT = Path(__file__).resolve().parents[2]
_ALTERNATIVES_MODULE = _ROOT / "scripts" / "integration" / "fnd046_architecture_alternatives_optimizer.py"
_CROSS_TENANT_SCOPES = frozenset({"cross_tenant_data", "cross_tenant_authz"})


def _load_alternatives_module():
    spec = importlib.util.spec_from_file_location(
        "fnd046_architecture_alternatives_optimizer", _ALTERNATIVES_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_isolation_verification_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-047 document."""
    test_cases = document.get("isolationTestCases") or []
    assertions = document.get("boundaryAssertions") or []

    return {
        "testCaseCount": len(test_cases),
        "boundaryAssertionCount": len(assertions),
        "crossTenantCaseCount": sum(
            1
            for row in test_cases
            if isinstance(row, dict) and row.get("scope") in _CROSS_TENANT_SCOPES
        ),
    }


def standard_isolation_test_cases() -> list[dict]:
    """Reference isolation verification cases for offline fixtures."""
    return [
        {
            "testCaseId": "iso:cross-tenant-read",
            "scope": "cross_tenant_data",
            "expectedOutcome": "deny",
        },
        {
            "testCaseId": "iso:cross-tenant-role",
            "scope": "cross_tenant_authz",
            "expectedOutcome": "deny",
        },
        {
            "testCaseId": "iso:connector-token-audience",
            "scope": "connector_credential_scope",
            "expectedOutcome": "no_leak",
        },
        {
            "testCaseId": "iso:kms-tenant-envelope",
            "scope": "cryptographic_boundary",
            "expectedOutcome": "audited_only",
        },
    ]


def standard_boundary_assertions() -> list[dict]:
    """Cryptographic and scope boundary assertions for tenant isolation."""
    return [
        {
            "assertionId": "bnd:tenant-id-scope",
            "boundaryKind": "tenant_id_scope",
            "controlReference": "INV-tenant-isolation-data-plane",
        },
        {
            "assertionId": "bnd:tls-in-transit",
            "boundaryKind": "encryption_in_transit",
            "controlReference": "INV-encryption-in-transit",
        },
        {
            "assertionId": "bnd:token-audience",
            "boundaryKind": "token_audience_binding",
            "controlReference": "INV-connector-token-audience",
        },
    ]


def derive_verification_verdict(*, optimizer_verdict: str | None) -> dict:
    """Select isolation verification posture from architecture optimizer verdict."""
    if optimizer_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Architecture alternatives optimizer blocked; isolation verification cannot proceed.",
        }

    if optimizer_verdict == "frontier_incomplete":
        return {
            "verdict": "verification_gap",
            "rationale": "Pareto frontier incomplete; isolation verification plan remains gap until architecture tradeoffs stabilize.",
        }

    if optimizer_verdict == "frontier_ready":
        return {
            "verdict": "verification_plan_ready",
            "rationale": "Stable alternatives frontier; cross-tenant and boundary verification plan is ready for owner execution.",
        }

    return {
        "verdict": "verification_gap",
        "rationale": "Optimizer posture unknown; treat isolation verification as gap until frontier evidence exists.",
    }


def enrich_multi_tenant_isolation_verification(
    document: dict,
    *,
    alternatives_document: dict | None = None,
) -> dict:
    """Populate test cases, boundary assertions, and verification verdict."""
    if not isinstance(document, dict):
        raise ValueError("Isolation verification document is required")

    enriched = dict(document)
    optimizer_verdict = None

    if alternatives_document is not None:
        optimizer_verdict = (alternatives_document.get("optimizerVerdict") or {}).get("verdict")

    enriched["isolationTestCases"] = standard_isolation_test_cases()
    enriched["boundaryAssertions"] = standard_boundary_assertions()
    enriched["verificationVerdict"] = derive_verification_verdict(optimizer_verdict=optimizer_verdict)
    enriched["summary"] = summarize_isolation_verification_document(enriched)
    enriched["tenantIsolationVerificationPlanningOnly"] = True

    return enriched


def build_multi_tenant_isolation_verification_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    architecture_alternatives_document_id: str | None = None,
    isolation_verification_document_id: str | None = None,
    warnings: list[str] | None = None,
    alternatives_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-047 isolation verification document."""
    warnings = warnings or []
    document_id = isolation_verification_document_id or str(
        uuid.uuid5(_ISOLATION_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "isolationVerificationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "isolationTestCases": [],
        "boundaryAssertions": [],
        "verificationVerdict": {
            "verdict": "blocked",
            "rationale": "pending isolation verification planning",
        },
        "summary": {
            "testCaseCount": 0,
            "boundaryAssertionCount": 0,
            "crossTenantCaseCount": 0,
        },
        "tenantIsolationVerificationPlanningOnly": True,
        "warnings": warnings,
    }

    if architecture_alternatives_document_id:
        document["architectureAlternativesDocumentId"] = architecture_alternatives_document_id

    return enrich_multi_tenant_isolation_verification(document, alternatives_document=alternatives_document)


def build_sample_offline_fixture_multi_tenant_isolation_verification(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture isolation verification tied to FND-046 frontier_incomplete."""
    alternatives_mod = _load_alternatives_module()
    alternatives_document = alternatives_mod.build_sample_offline_fixture_architecture_alternatives_optimizer(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_multi_tenant_isolation_verification"]

    return build_multi_tenant_isolation_verification_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        architecture_alternatives_document_id=alternatives_document["architectureAlternativesDocumentId"],
        warnings=warnings,
        alternatives_document=alternatives_document,
    )