"""Reference human-in-the-loop approval console documents (FND-031).

Assembles impact summaries, explainability blocks, and approval evidence with
separation-of-duty checks against FND-029 executor envelopes. Does not ship a
product UI or enforce approvals in production.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_CONSOLE_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000310031")
_ROOT = Path(__file__).resolve().parents[2]
_EXECUTOR_MODULE = _ROOT / "scripts" / "integration" / "fnd029_sandboxed_remediation_executor.py"
_CONTROLLER_MODULE = _ROOT / "scripts" / "integration" / "fnd030_autonomous_controller_state_machine.py"


def _load_module(path: Path, module_name: str):
    spec = importlib.util.spec_from_file_location(module_name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_console_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-031 document."""
    if not isinstance(document, dict):
        raise ValueError("Console document is required")

    impact_summaries = document.get("impactSummaries") or []
    sod_rows = document.get("sodVerifications") or []

    return {
        "impactSummaryCount": len(impact_summaries),
        "explainabilityBlockCount": len(document.get("explainabilityBlocks") or []),
        "evidenceBundleCount": len(document.get("approvalEvidenceBundles") or []),
        "passedSodVerificationCount": sum(
            1 for row in sod_rows if isinstance(row, dict) and row.get("verificationStatus") == "passed"
        ),
        "failedSodVerificationCount": sum(
            1 for row in sod_rows if isinstance(row, dict) and str(row.get("verificationStatus", "")).startswith("failed_")
        ),
        "completeImpactSummaryCount": sum(
            1 for row in impact_summaries if isinstance(row, dict) and row.get("coverageStatus") == "complete"
        ),
    }


def _blocks_by_intent(explainability_blocks: list[dict]) -> dict[str, list[dict]]:
    grouped: dict[str, list[dict]] = {}

    for row in explainability_blocks:
        if not isinstance(row, dict):
            continue

        intent_id = row.get("linkedIntentId")

        if intent_id:
            grouped.setdefault(intent_id, []).append(row)

    return grouped


def _bundles_by_policy(bundles: list[dict]) -> dict[str, list[dict]]:
    grouped: dict[str, list[dict]] = {}

    for row in bundles:
        if not isinstance(row, dict):
            continue

        policy_id = row.get("policyId")

        if policy_id:
            grouped.setdefault(policy_id, []).append(row)

    return grouped


def enrich_impact_summary_coverage(
    impact_summary: dict,
    *,
    explainability_blocks_by_intent: dict[str, list[dict]],
    bundles_for_intent: list[dict],
) -> dict:
    """Mark whether impact summary has explainability and approval evidence."""
    if not isinstance(impact_summary, dict):
        raise ValueError("Impact summary is required")

    enriched = dict(impact_summary)
    intent_id = enriched.get("linkedIntentId")
    blocks = explainability_blocks_by_intent.get(intent_id or "", [])
    has_explainability = len(blocks) > 0 and any(
        row.get("rationale") and row.get("evidenceCitationIds") for row in blocks if isinstance(row, dict)
    )
    has_evidence = any(
        row.get("decision") == "approved" and row.get("evidenceArtifactRefs")
        for row in bundles_for_intent
        if isinstance(row, dict)
    )

    if has_explainability and has_evidence:
        enriched["coverageStatus"] = "complete"
    elif not has_explainability:
        enriched["coverageStatus"] = "missing_explainability"
    else:
        enriched["coverageStatus"] = "missing_evidence"

    return enriched


def verify_separation_of_duty(
    *,
    policy_id: str,
    linked_intent_id: str | None,
    requester_principal_id: str | None,
    approval_bundles: list[dict],
    required_roles: set[str] | None = None,
) -> dict:
    """Verify SoD and evidence for one approval policy."""
    reasons: list[str] = []
    approved_rows = [row for row in approval_bundles if isinstance(row, dict) and row.get("decision") == "approved"]

    if not approved_rows:
        return {
            "verificationId": "sod:%s:%s" % (policy_id, linked_intent_id or "global"),
            "policyId": policy_id,
            "linkedIntentId": linked_intent_id,
            "verificationStatus": "failed_missing_evidence",
            "reasons": ["no_approved_evidence_bundle"],
        }

    for row in approved_rows:
        if not row.get("evidenceArtifactRefs"):
            reasons.append("missing_evidence_artifacts:%s" % row.get("bundleId"))

        if requester_principal_id and row.get("approverPrincipalId") == requester_principal_id:
            reasons.append("requester_self_approved")

    if required_roles:
        covered = {row.get("approverRole") for row in approved_rows}
        missing_roles = required_roles - covered

        if missing_roles:
            reasons.append("missing_approver_roles:%s" % ",".join(sorted(missing_roles)))

    if any(reason == "requester_self_approved" for reason in reasons):
        status = "failed_requester_self_approved"
    elif any(reason.startswith("missing_approver_roles") for reason in reasons):
        status = "failed_missing_approver_role"
    elif reasons:
        status = "failed_missing_evidence"
    else:
        status = "passed"

    return {
        "verificationId": "sod:%s:%s" % (policy_id, linked_intent_id or "global"),
        "policyId": policy_id,
        "linkedIntentId": linked_intent_id,
        "verificationStatus": status,
        "reasons": reasons,
    }


def enrich_approval_console_document(
    document: dict,
    *,
    executor_document: dict | None = None,
    requester_principal_id: str | None = None,
) -> dict:
    """Refresh impact coverage and SoD verification rows."""
    if not isinstance(document, dict):
        raise ValueError("Console document is required")

    enriched = dict(document)
    explainability_by_intent = _blocks_by_intent(enriched.get("explainabilityBlocks") or [])
    bundles = enriched.get("approvalEvidenceBundles") or []

    enriched["impactSummaries"] = [
        enrich_impact_summary_coverage(
            row,
            explainability_blocks_by_intent=explainability_by_intent,
            bundles_for_intent=[
                bundle for bundle in bundles if isinstance(bundle, dict) and bundle.get("linkedIntentId") == row.get("linkedIntentId")
            ],
        )
        for row in enriched.get("impactSummaries") or []
        if isinstance(row, dict)
    ]

    policies_by_id: dict[str, dict] = {}

    if executor_document is not None:
        for row in executor_document.get("approvalPolicies") or []:
            if isinstance(row, dict) and row.get("policyId"):
                policies_by_id[row["policyId"]] = row

    requester_principal_id = requester_principal_id or executor_document.get("requesterPrincipalId") if executor_document else None
    sod_rows: list[dict] = []

    for intent in executor_document.get("executionIntents") or [] if executor_document else []:
        if not isinstance(intent, dict):
            continue

        intent_id = intent.get("intentId")

        for policy_id in intent.get("approvalPolicyIds") or []:
            policy = policies_by_id.get(policy_id)
            required_roles = set(policy.get("requiredApproverRoles") or []) if policy else None
            intent_bundles = [
                row for row in bundles if isinstance(row, dict) and row.get("linkedIntentId") == intent_id and row.get("policyId") == policy_id
            ]
            sod_rows.append(
                verify_separation_of_duty(
                    policy_id=policy_id,
                    linked_intent_id=intent_id,
                    requester_principal_id=requester_principal_id,
                    approval_bundles=intent_bundles,
                    required_roles=required_roles,
                )
            )

    if sod_rows:
        enriched["sodVerifications"] = sod_rows

    enriched["summary"] = summarize_console_document(enriched)
    enriched["advisoryOnly"] = True

    return enriched


def build_human_in_the_loop_approval_console_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    impact_summaries: list[dict],
    explainability_blocks: list[dict],
    approval_evidence_bundles: list[dict] | None = None,
    sod_verifications: list[dict] | None = None,
    executor_document_id: str | None = None,
    controller_document_id: str | None = None,
    console_document_id: str | None = None,
    executor_document: dict | None = None,
    requester_principal_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-031 human-in-the-loop approval console document."""
    if not impact_summaries:
        raise ValueError("At least one impact summary is required")

    if not explainability_blocks:
        raise ValueError("At least one explainability block is required")

    warnings = warnings or []
    approval_evidence_bundles = approval_evidence_bundles or []
    sod_verifications = sod_verifications or []
    document_id = console_document_id or str(
        uuid.uuid5(_CONSOLE_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "consoleDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "impactSummaries": impact_summaries,
        "explainabilityBlocks": explainability_blocks,
        "approvalEvidenceBundles": approval_evidence_bundles,
        "sodVerifications": sod_verifications,
        "advisoryOnly": True,
        "warnings": warnings,
    }

    if executor_document_id:
        document["executorDocumentId"] = executor_document_id

    if controller_document_id:
        document["controllerDocumentId"] = controller_document_id

    return enrich_approval_console_document(
        document,
        executor_document=executor_document,
        requester_principal_id=requester_principal_id,
    )


def build_sample_offline_fixture_approval_console(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T11:00:00Z",
) -> dict:
    """Offline fixture console aligned with FND-029/030 samples."""
    executor_mod = _load_module(_EXECUTOR_MODULE, "fnd029_sandboxed_remediation_executor")
    controller_mod = _load_module(_CONTROLLER_MODULE, "fnd030_autonomous_controller_state_machine")
    executor_document = executor_mod.build_sample_offline_fixture_executor(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    controller_document = controller_mod.build_sample_offline_fixture_controller(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )

    return build_human_in_the_loop_approval_console_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        executor_document_id=executor_document["executorDocumentId"],
        controller_document_id=controller_document["controllerDocumentId"],
        executor_document=executor_document,
        requester_principal_id=executor_document.get("requesterPrincipalId"),
        impact_summaries=[
            {
                "summaryId": "impact:ready-public-access-off",
                "linkedIntentId": "intent:ready-public-access-off",
                "linkedPlanStepId": "step:disable-public-blob",
                "impactTier": "medium",
                "headline": "Disable anonymous blob access on declared storage account",
                "rollbackHint": "Re-enable only under break-glass with recorded approval",
                "affectedTargetRefs": ["resource:storage:declared"],
                "coverageStatus": "complete",
            },
            {
                "summaryId": "impact:blocked-binding",
                "linkedIntentId": "intent:blocked-binding",
                "linkedPlanStepId": "step:bind-private-endpoint",
                "impactTier": "high",
                "headline": "Attach private endpoint (blocked binding — missing subnet parameter)",
                "affectedTargetRefs": ["resource:storage:declared", "node:storage:declared"],
                "coverageStatus": "missing_explainability",
            },
        ],
        explainability_blocks=[
            {
                "blockId": "explain:ready-public-access-off",
                "linkedIntentId": "intent:ready-public-access-off",
                "rationale": "Public blob access increases exfiltration risk; template binding is valid.",
                "evidenceCitationIds": ["evidence:fnd028:bind:public-access-off", "citation:topology:declared-storage"],
                "limitations": ["offline_fixture_only", "no_live_change_preview"],
            },
        ],
        approval_evidence_bundles=[
            {
                "bundleId": "evidence:ready-approved",
                "policyId": "policy:security-ops",
                "linkedIntentId": "intent:ready-public-access-off",
                "approverPrincipalId": "principal:sec-ops-a",
                "approverRole": "role:security-ops",
                "decision": "approved",
                "decidedAt": "2026-12-11T10:55:00Z",
                "evidenceArtifactRefs": ["artifact:approval-ticket:SN-10031"],
                "separationOfDutyGroup": "sod:remediation",
            },
            {
                "bundleId": "evidence:ready-change-mgr",
                "policyId": "policy:security-ops",
                "linkedIntentId": "intent:ready-public-access-off",
                "approverPrincipalId": "principal:change-mgr-b",
                "approverRole": "role:change-manager",
                "decision": "approved",
                "decidedAt": "2026-12-11T10:56:00Z",
                "evidenceArtifactRefs": ["artifact:change-record:CHG-4421"],
                "separationOfDutyGroup": "sod:remediation",
            },
            {
                "bundleId": "evidence:blocked-deferred",
                "policyId": "policy:security-ops",
                "linkedIntentId": "intent:blocked-binding",
                "approverPrincipalId": "principal:sec-ops-a",
                "approverRole": "role:security-ops",
                "decision": "deferred",
                "decidedAt": "2026-12-11T10:57:00Z",
                "evidenceArtifactRefs": ["artifact:note:missing-subnet-parameter"],
                "separationOfDutyGroup": "sod:remediation",
            },
        ],
        warnings=["offline_fixture_approval_console_only"],
    )