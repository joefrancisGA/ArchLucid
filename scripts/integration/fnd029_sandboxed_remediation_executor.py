"""Reference sandboxed remediation executor envelopes (FND-029).

Validates approval gates, network sandbox profiles, and execution intent
readiness. Does not provision sandboxes, enforce network policy, or apply
remediation changes.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_EXECUTOR_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000290029")
_ROOT = Path(__file__).resolve().parents[2]
_PACK_MODULE = _ROOT / "scripts" / "integration" / "fnd028_remediation_template_policy_pack.py"


def _load_template_pack_module():
    spec = importlib.util.spec_from_file_location("fnd028_remediation_template_policy_pack", _PACK_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_executor_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-029 document."""
    if not isinstance(document, dict):
        raise ValueError("Executor document is required")

    intents = document.get("executionIntents") or []
    ready_count = sum(
        1 for row in intents if isinstance(row, dict) and row.get("gateStatus") == "ready_for_sandbox"
    )
    blocked_count = sum(
        1
        for row in intents
        if isinstance(row, dict)
        and str(row.get("gateStatus", "")).startswith("blocked_")
    )
    denied_count = sum(1 for row in intents if isinstance(row, dict) and row.get("gateStatus") == "denied")

    return {
        "profileCount": len(document.get("sandboxProfiles") or []),
        "intentCount": len(intents),
        "readyIntentCount": ready_count,
        "blockedIntentCount": blocked_count,
        "deniedIntentCount": denied_count,
    }


def _policy_satisfied(policy: dict, approval_records: list[dict], requester_principal_id: str | None) -> tuple[bool, list[str]]:
    """Return whether a policy has enough valid approvals and SoD holds."""
    if not isinstance(policy, dict):
        raise ValueError("Approval policy is required")

    policy_id = policy.get("policyId")
    reasons: list[str] = []
    approved = [
        row
        for row in approval_records
        if isinstance(row, dict) and row.get("policyId") == policy_id and row.get("decision") == "approved"
    ]
    denied = [
        row
        for row in approval_records
        if isinstance(row, dict) and row.get("policyId") == policy_id and row.get("decision") == "denied"
    ]

    if denied:
        reasons.append("approval_denied:%s" % policy_id)
        return False, reasons

    required_roles = set(policy.get("requiredApproverRoles") or [])
    covered_roles = {row.get("approverRole") for row in approved if row.get("approverRole") in required_roles}
    missing_roles = required_roles - covered_roles

    if missing_roles:
        reasons.append("missing_approver_roles:%s" % ",".join(sorted(missing_roles)))

    min_approvals = int(policy.get("minApprovals") or 1)

    if len(approved) < min_approvals:
        reasons.append("insufficient_approvals:%s" % policy_id)

    if requester_principal_id:
        for row in approved:
            if row.get("approverPrincipalId") == requester_principal_id:
                reasons.append("separation_of_duty_requester_approved:%s" % policy_id)

    satisfied = not reasons
    return satisfied, reasons


def _network_profile_allows_staging(profile: dict | None) -> tuple[bool, list[str]]:
    """Offline check: staging sandboxes must deny public ingress."""
    if profile is None:
        return False, ["unknown_sandbox_profile"]

    restrictions = profile.get("networkRestrictions") or {}

    if restrictions.get("denyPublicIngress") is not True:
        return False, ["public_ingress_not_denied"]

    return True, []


def _binding_is_valid(binding_id: str, template_pack_document: dict | None) -> bool:
    if template_pack_document is None:
        return True

    for row in template_pack_document.get("templateBindings") or []:
        if isinstance(row, dict) and row.get("bindingId") == binding_id:
            return row.get("validationStatus") == "valid"

    return False


def evaluate_execution_intent_gate(
    intent: dict,
    *,
    profiles_by_id: dict[str, dict],
    policies_by_id: dict[str, dict],
    approval_records: list[dict],
    requester_principal_id: str | None,
    template_pack_document: dict | None,
) -> dict:
    """Evaluate one execution intent and return enriched gate status."""
    if not isinstance(intent, dict):
        raise ValueError("Execution intent is required")

    enriched = dict(intent)
    reasons: list[str] = []
    profile = profiles_by_id.get(enriched.get("sandboxProfileId"))
    network_ok, network_reasons = _network_profile_allows_staging(profile)

    if not network_ok:
        enriched["gateStatus"] = "blocked_network_policy"
        enriched["gateReasons"] = network_reasons
        return enriched

    binding_id = enriched.get("templateBindingId")

    if template_pack_document is not None and not _binding_is_valid(binding_id, template_pack_document):
        enriched["gateStatus"] = "blocked_invalid_binding"
        enriched["gateReasons"] = ["template_binding_not_valid"]
        return enriched

    policy_ids = enriched.get("approvalPolicyIds") or []

    for policy_id in policy_ids:
        policy = policies_by_id.get(policy_id)

        if policy is None:
            reasons.append("unknown_approval_policy:%s" % policy_id)
            continue

        satisfied, policy_reasons = _policy_satisfied(policy, approval_records, requester_principal_id)

        if not satisfied:
            reasons.extend(policy_reasons)

    if reasons:
        if any(reason.startswith("approval_denied") for reason in reasons):
            enriched["gateStatus"] = "denied"
        else:
            enriched["gateStatus"] = "blocked_missing_approval"

        enriched["gateReasons"] = reasons
        return enriched

    enriched["gateStatus"] = "ready_for_sandbox"
    enriched["gateReasons"] = []
    return enriched


def enrich_execution_intents(document: dict, *, template_pack_document: dict | None = None) -> dict:
    """Evaluate all intents and refresh summary."""
    if not isinstance(document, dict):
        raise ValueError("Executor document is required")

    enriched = dict(document)
    profiles_by_id = {
        row["profileId"]: row
        for row in enriched.get("sandboxProfiles") or []
        if isinstance(row, dict) and row.get("profileId")
    }
    policies_by_id = {
        row["policyId"]: row
        for row in enriched.get("approvalPolicies") or []
        if isinstance(row, dict) and row.get("policyId")
    }
    approval_records = enriched.get("approvalRecords") or []
    requester_principal_id = enriched.get("requesterPrincipalId")
    enriched["executionIntents"] = [
        evaluate_execution_intent_gate(
            row,
            profiles_by_id=profiles_by_id,
            policies_by_id=policies_by_id,
            approval_records=approval_records,
            requester_principal_id=requester_principal_id,
            template_pack_document=template_pack_document,
        )
        for row in enriched.get("executionIntents") or []
    ]
    enriched["summary"] = summarize_executor_document(enriched)
    enriched["sandboxOnly"] = True
    enriched["liveExecution"] = False

    return enriched


def build_sandboxed_remediation_executor_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    sandbox_profiles: list[dict],
    approval_policies: list[dict],
    execution_intents: list[dict],
    approval_records: list[dict] | None = None,
    requester_principal_id: str | None = None,
    template_pack_document_id: str | None = None,
    remediation_plan_document_id: str | None = None,
    executor_document_id: str | None = None,
    template_pack_document: dict | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-029 sandbox remediation executor envelope."""
    if not sandbox_profiles:
        raise ValueError("At least one sandbox profile is required")

    if not approval_policies:
        raise ValueError("At least one approval policy is required")

    if not execution_intents:
        raise ValueError("At least one execution intent is required")

    warnings = warnings or []
    approval_records = approval_records or []
    document_id = executor_document_id or str(
        uuid.uuid5(_EXECUTOR_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "executorDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "sandboxProfiles": sandbox_profiles,
        "approvalPolicies": approval_policies,
        "executionIntents": execution_intents,
        "approvalRecords": approval_records,
        "sandboxOnly": True,
        "liveExecution": False,
        "warnings": warnings,
    }

    if requester_principal_id:
        document["requesterPrincipalId"] = requester_principal_id

    if template_pack_document_id:
        document["templatePackDocumentId"] = template_pack_document_id

    if remediation_plan_document_id:
        document["remediationPlanDocumentId"] = remediation_plan_document_id

    return enrich_execution_intents(document, template_pack_document=template_pack_document)


def build_sample_offline_fixture_executor(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T09:00:00Z",
) -> dict:
    """Offline fixture executor aligned with FND-028 sample bindings."""
    pack_mod = _load_template_pack_module()
    template_pack = pack_mod.build_sample_offline_fixture_template_pack(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )

    return build_sandboxed_remediation_executor_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        requester_principal_id="principal:requester-architect",
        template_pack_document_id=template_pack["templatePackDocumentId"],
        template_pack_document=template_pack,
        sandbox_profiles=[
            {
                "profileId": "profile:staging-restricted",
                "title": "Staging subnet with no public ingress",
                "isolationLevel": "staging_subnet",
                "networkRestrictions": {
                    "denyPublicIngress": True,
                    "denyInternetEgress": True,
                    "allowedEgressCidrs": ["10.0.0.0/8"],
                },
                "maxDurationMinutes": 60,
            },
            {
                "profileId": "profile:unsafe-staging",
                "title": "Unsafe profile missing ingress deny",
                "isolationLevel": "staging_subnet",
                "networkRestrictions": {
                    "denyPublicIngress": False,
                    "denyInternetEgress": True,
                },
                "maxDurationMinutes": 30,
            },
        ],
        approval_policies=[
            {
                "policyId": "policy:security-ops",
                "title": "Security operations dual control",
                "requiredApproverRoles": ["role:security-ops", "role:change-manager"],
                "minApprovals": 2,
                "separationOfDutyGroup": "sod:remediation",
                "forbiddenRequesterRoles": ["role:security-ops"],
            },
        ],
        execution_intents=[
            {
                "intentId": "intent:ready-public-access-off",
                "templateBindingId": "bind:public-access-off",
                "linkedPlanStepId": "step:disable-public-blob",
                "sandboxProfileId": "profile:staging-restricted",
                "approvalPolicyIds": ["policy:security-ops"],
                "gateStatus": "blocked_missing_approval",
            },
            {
                "intentId": "intent:blocked-binding",
                "templateBindingId": "bind:private-endpoint-missing-param",
                "linkedPlanStepId": "step:bind-private-endpoint",
                "sandboxProfileId": "profile:staging-restricted",
                "approvalPolicyIds": ["policy:security-ops"],
                "gateStatus": "blocked_missing_approval",
            },
            {
                "intentId": "intent:blocked-network",
                "templateBindingId": "bind:public-access-off",
                "sandboxProfileId": "profile:unsafe-staging",
                "approvalPolicyIds": ["policy:security-ops"],
                "gateStatus": "blocked_missing_approval",
            },
        ],
        approval_records=[
            {
                "recordId": "approval:sec-ops-1",
                "policyId": "policy:security-ops",
                "approverPrincipalId": "principal:sec-ops-a",
                "approverRole": "role:security-ops",
                "decision": "approved",
                "decidedAt": "2026-12-11T08:55:00Z",
            },
            {
                "recordId": "approval:change-mgr-1",
                "policyId": "policy:security-ops",
                "approverPrincipalId": "principal:change-mgr-b",
                "approverRole": "role:change-manager",
                "decision": "approved",
                "decidedAt": "2026-12-11T08:56:00Z",
            },
        ],
        warnings=["offline_fixture_executor_only"],
    )