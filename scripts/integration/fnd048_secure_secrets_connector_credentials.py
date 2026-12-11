"""Reference secure secrets and connector credential packages (FND-048).

Scoped TTL policies, vault isolation tiers, and redaction posture linked to
FND-047 isolation verification. Does not provision vaults or issue live tokens.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_SECRETS_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000480048")
_SHORT_LIVED_TTL_MINUTES = 60
_ROOT = Path(__file__).resolve().parents[2]
_ISOLATION_MODULE = _ROOT / "scripts" / "integration" / "fnd047_multi_tenant_isolation_verification.py"


def _load_isolation_module():
    spec = importlib.util.spec_from_file_location(
        "fnd047_multi_tenant_isolation_verification", _ISOLATION_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_secrets_connector_credentials_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-048 document."""
    policies = document.get("credentialPolicies") or []
    bindings = document.get("connectorCredentialBindings") or []

    return {
        "policyCount": len(policies),
        "bindingCount": len(bindings),
        "shortLivedPolicyCount": sum(
            1
            for row in policies
            if isinstance(row, dict)
            and int(row.get("maxTtlMinutes", 0)) <= _SHORT_LIVED_TTL_MINUTES
        ),
    }


def standard_credential_policies() -> list[dict]:
    """Reference credential TTL and rotation policies for offline fixtures."""
    return [
        {
            "policyId": "pol:connector-runtime",
            "scope": "connector_runtime",
            "maxTtlMinutes": 45,
            "rotationRequired": True,
        },
        {
            "policyId": "pol:evidence-ingest",
            "scope": "evidence_ingest",
            "maxTtlMinutes": 30,
            "rotationRequired": True,
        },
        {
            "policyId": "pol:operator-action",
            "scope": "operator_action",
            "maxTtlMinutes": 15,
            "rotationRequired": False,
        },
    ]


def standard_connector_credential_bindings() -> list[dict]:
    """Connector secret bindings with vault isolation tiers."""
    return [
        {
            "bindingId": "bind:azure-connector",
            "connectorId": "connector:azure-inventory",
            "secretKind": "oauth_client_secret",
            "vaultIsolationTier": "tenant_dedicated",
        },
        {
            "bindingId": "bind:evidence-webhook",
            "connectorId": "connector:evidence-webhook",
            "secretKind": "api_key",
            "vaultIsolationTier": "workspace_shared",
        },
    ]


def derive_secrets_governance_verdict(*, verification_verdict: str | None) -> dict:
    """Select secrets governance posture from isolation verification verdict."""
    if verification_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Isolation verification blocked; secrets governance cannot proceed.",
        }

    if verification_verdict == "verification_gap":
        return {
            "verdict": "governance_gap",
            "rationale": "Isolation verification gap; credential policies remain advisory until verification plan is ready.",
        }

    if verification_verdict == "verification_plan_ready":
        return {
            "verdict": "governance_ready",
            "rationale": "Isolation verification plan ready; scoped short-lived credential policies may proceed to owner review.",
        }

    return {
        "verdict": "governance_gap",
        "rationale": "Isolation posture unknown; treat secrets governance as gap until verification evidence exists.",
    }


def enrich_secure_secrets_connector_credentials(
    document: dict,
    *,
    isolation_document: dict | None = None,
) -> dict:
    """Populate policies, bindings, and secrets governance verdict."""
    if not isinstance(document, dict):
        raise ValueError("Secrets connector credentials document is required")

    enriched = dict(document)
    verification_verdict = None

    if isolation_document is not None:
        verification_verdict = (isolation_document.get("verificationVerdict") or {}).get("verdict")

    enriched["credentialPolicies"] = standard_credential_policies()
    enriched["connectorCredentialBindings"] = standard_connector_credential_bindings()
    enriched["secretsGovernanceVerdict"] = derive_secrets_governance_verdict(
        verification_verdict=verification_verdict
    )
    enriched["summary"] = summarize_secrets_connector_credentials_document(enriched)
    enriched["scopedCredentialPlanningOnly"] = True

    return enriched


def build_secure_secrets_connector_credentials_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    isolation_verification_document_id: str | None = None,
    secrets_connector_credentials_document_id: str | None = None,
    warnings: list[str] | None = None,
    isolation_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-048 secrets and connector credentials document."""
    warnings = warnings or []
    document_id = secrets_connector_credentials_document_id or str(
        uuid.uuid5(_SECRETS_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "secretsConnectorCredentialsDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "credentialPolicies": [],
        "connectorCredentialBindings": [],
        "secretsGovernanceVerdict": {
            "verdict": "blocked",
            "rationale": "pending secrets governance evaluation",
        },
        "summary": {
            "policyCount": 0,
            "bindingCount": 0,
            "shortLivedPolicyCount": 0,
        },
        "scopedCredentialPlanningOnly": True,
        "warnings": warnings,
    }

    if isolation_verification_document_id:
        document["isolationVerificationDocumentId"] = isolation_verification_document_id

    return enrich_secure_secrets_connector_credentials(document, isolation_document=isolation_document)


def build_sample_offline_fixture_secure_secrets_connector_credentials(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture secrets governance tied to FND-047 verification_gap."""
    isolation_mod = _load_isolation_module()
    isolation_document = isolation_mod.build_sample_offline_fixture_multi_tenant_isolation_verification(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_secure_secrets_connector_credentials"]

    return build_secure_secrets_connector_credentials_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        isolation_verification_document_id=isolation_document["isolationVerificationDocumentId"],
        warnings=warnings,
        isolation_document=isolation_document,
    )