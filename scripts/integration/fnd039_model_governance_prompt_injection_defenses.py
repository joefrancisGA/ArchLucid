"""Reference model governance and prompt-injection defense envelopes (FND-039).

Declares trust boundaries, tool scopes, retrieval provenance, and injection
controls linked to FND-038 calibration posture. Does not enforce runtime policy.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_GOV_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000390039")
_ROOT = Path(__file__).resolve().parents[2]
_FP_FN_MODULE = _ROOT / "scripts" / "integration" / "fnd038_false_positive_negative_evaluation.py"


def _load_fp_fn_module():
    spec = importlib.util.spec_from_file_location("fnd038_false_positive_negative_evaluation", _FP_FN_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_governance_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-039 document."""
    defenses = document.get("injectionDefenses") or []

    return {
        "trustBoundaryCount": len(document.get("trustBoundaries") or []),
        "toolScopeCount": len(document.get("toolScopes") or []),
        "enabledDefenseCount": sum(
            1 for row in defenses if isinstance(row, dict) and row.get("status") == "enabled"
        ),
        "degradedDefenseCount": sum(
            1 for row in defenses if isinstance(row, dict) and row.get("status") == "degraded"
        ),
    }


def standard_trust_boundaries() -> list[dict]:
    """Canonical trust boundaries for reference fixtures."""
    return [
        {
            "boundaryId": "boundary:tenant-workspace",
            "title": "Tenant workspace model context",
            "dataClassification": "confidential",
            "crossesTenantBoundary": False,
        },
        {
            "boundaryId": "boundary:external-retrieval",
            "title": "External retrieval and connector payloads",
            "dataClassification": "internal",
            "crossesTenantBoundary": False,
        },
    ]


def standard_tool_scopes() -> list[dict]:
    """Least-privilege tool scopes for advisory agents."""
    return [
        {
            "scopeId": "scope:reviewer-readonly",
            "role": "human_reviewer",
            "allowedToolIds": ["tool:read-finding", "tool:read-evidence"],
            "denyByDefault": True,
        },
        {
            "scopeId": "scope:advisory-assistant",
            "role": "advisory_assistant",
            "allowedToolIds": ["tool:read-finding", "tool:propose-route"],
            "denyByDefault": True,
        },
    ]


def standard_retrieval_provenance_rules() -> list[dict]:
    """Retrieval provenance and audit rules (v1.0.0)."""
    return [
        {
            "ruleId": "rule:require-source-citation",
            "requiresSourceCitation": True,
            "blocksUnattributedRetrieval": True,
            "auditSinkRef": "audit:retrieval-provenance:informational",
        },
        {
            "ruleId": "rule:block-cross-tenant-retrieval",
            "requiresSourceCitation": True,
            "blocksUnattributedRetrieval": True,
            "auditSinkRef": "audit:retrieval-provenance:tenant-boundary",
        },
    ]


def build_injection_defenses(*, calibration_verdict: str | None) -> list[dict]:
    """Map FND-038 calibration posture to defense control statuses."""
    degraded = calibration_verdict in {"under_sampled", "not_calibrated"}

    if degraded:
        return [
            {
                "defenseId": "defense:input-sanitization",
                "controlKind": "input_sanitization",
                "status": "enabled",
                "rationale": "Baseline sanitization remains enabled in advisory mode.",
            },
            {
                "defenseId": "defense:tool-guard",
                "controlKind": "tool_invocation_guard",
                "status": "degraded",
                "rationale": "FP/FN calibration incomplete; tool guard runs in degraded audit-only mode.",
            },
            {
                "defenseId": "defense:retrieval-isolation",
                "controlKind": "retrieval_isolation",
                "status": "enabled",
            },
            {
                "defenseId": "defense:human-escalation",
                "controlKind": "human_review_escalation",
                "status": "enabled",
                "rationale": "Escalate ambiguous routes to human review when conformal sets are wide.",
            },
        ]

    return [
        {
            "defenseId": "defense:input-sanitization",
            "controlKind": "input_sanitization",
            "status": "enabled",
        },
        {
            "defenseId": "defense:tool-guard",
            "controlKind": "tool_invocation_guard",
            "status": "enabled",
        },
        {
            "defenseId": "defense:retrieval-isolation",
            "controlKind": "retrieval_isolation",
            "status": "enabled",
        },
        {
            "defenseId": "defense:human-escalation",
            "controlKind": "human_review_escalation",
            "status": "enabled",
        },
    ]


def derive_governance_verdict(injection_defenses: list[dict]) -> dict:
    """Classify governance verdict from defense statuses."""
    if any(row.get("status") == "disabled" for row in injection_defenses):
        return {
            "verdict": "blocked",
            "rationale": "One or more prompt-injection defenses are disabled.",
        }

    if any(row.get("status") == "degraded" for row in injection_defenses):
        return {
            "verdict": "needs_hardening",
            "rationale": "Degraded controls require calibration or hardening before expanded tool authority.",
        }

    return {
        "verdict": "sufficient",
        "rationale": "All declared injection defenses enabled under advisory governance envelope.",
    }


def enrich_model_governance(document: dict, *, fp_fn_document: dict | None = None) -> dict:
    """Populate governance envelope from linked FND-038 evaluation."""
    if not isinstance(document, dict):
        raise ValueError("Governance document is required")

    enriched = dict(document)
    calibration_verdict = None

    if fp_fn_document is not None:
        calibration_verdict = (fp_fn_document.get("evaluationVerdict") or {}).get("verdict")

    enriched["trustBoundaries"] = standard_trust_boundaries()
    enriched["toolScopes"] = standard_tool_scopes()
    enriched["retrievalProvenanceRules"] = standard_retrieval_provenance_rules()
    enriched["injectionDefenses"] = build_injection_defenses(calibration_verdict=calibration_verdict)
    enriched["governanceVerdict"] = derive_governance_verdict(enriched["injectionDefenses"])
    enriched["summary"] = summarize_governance_document(enriched)
    enriched["advisoryGovernanceOnly"] = True

    return enriched


def build_model_governance_prompt_injection_defenses_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    fp_fn_evaluation_document_id: str | None = None,
    governance_document_id: str | None = None,
    warnings: list[str] | None = None,
    fp_fn_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-039 model governance document."""
    warnings = warnings or []
    document_id = governance_document_id or str(
        uuid.uuid5(_GOV_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "governanceDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "trustBoundaries": [],
        "toolScopes": [],
        "retrievalProvenanceRules": [],
        "injectionDefenses": [],
        "governanceVerdict": {
            "verdict": "blocked",
            "rationale": "pending governance evaluation",
        },
        "summary": {
            "trustBoundaryCount": 0,
            "toolScopeCount": 0,
            "enabledDefenseCount": 0,
            "degradedDefenseCount": 0,
        },
        "advisoryGovernanceOnly": True,
        "warnings": warnings,
    }

    if fp_fn_evaluation_document_id:
        document["fpFnEvaluationDocumentId"] = fp_fn_evaluation_document_id

    return enrich_model_governance(document, fp_fn_document=fp_fn_document)


def build_sample_offline_fixture_model_governance(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture governance tied to FND-038 under_sampled evaluation."""
    fp_fn_mod = _load_fp_fn_module()
    fp_fn_document = fp_fn_mod.build_sample_offline_fixture_fp_fn_evaluation(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_model_governance"]

    return build_model_governance_prompt_injection_defenses_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        fp_fn_evaluation_document_id=fp_fn_document["evaluationDocumentId"],
        warnings=warnings,
        fp_fn_document=fp_fn_document,
    )