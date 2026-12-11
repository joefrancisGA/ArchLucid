"""Reference change conflict and concurrency evaluations (FND-033).

Detects stale baselines and concurrent pending edits for remediation scopes.
Does not lock resources, merge production state, or cancel live workflows.
"""
from __future__ import annotations

import importlib.util
import uuid
from collections import defaultdict
from pathlib import Path

_MANAGER_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000330033")
_ROOT = Path(__file__).resolve().parents[2]
_POLICY_MODULE = _ROOT / "scripts" / "integration" / "fnd032_policy_as_code_autonomy_tiers.py"


def _load_policy_module():
    spec = importlib.util.spec_from_file_location("fnd032_policy_as_code_autonomy_tiers", _POLICY_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_manager_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-033 document."""
    if not isinstance(document, dict):
        raise ValueError("Manager document is required")

    intents = document.get("changeIntents") or []
    findings = document.get("conflictFindings") or []
    recommendations = document.get("resolutionRecommendations") or []

    return {
        "pendingIntentCount": sum(
            1 for row in intents if isinstance(row, dict) and row.get("status") == "pending"
        ),
        "conflictFindingCount": len(findings),
        "staleBaselineCount": sum(
            1 for row in findings if isinstance(row, dict) and row.get("conflictKind") == "stale_baseline"
        ),
        "concurrentEditCount": sum(
            1 for row in findings if isinstance(row, dict) and row.get("conflictKind") == "concurrent_edit"
        ),
        "recommendationCount": len(recommendations),
    }


def _finding_id(kind: str, scope: str, intent_ids: list[str]) -> str:
    joined = ",".join(sorted(intent_ids))
    return "finding:%s:%s:%s" % (kind, scope, joined)


def _recommendation_id(action_kind: str, target_ids: list[str]) -> str:
    joined = ",".join(sorted(target_ids))
    return "reco:%s:%s" % (action_kind, joined)


def evaluate_stale_baselines(
    change_intents: list[dict],
    *,
    current_head_revision: int,
) -> list[dict]:
    """Return stale-baseline findings for pending intents behind the document head."""
    findings: list[dict] = []

    for intent in change_intents:
        if not isinstance(intent, dict) or intent.get("status") != "pending":
            continue

        base_revision = intent.get("baseRevision")

        if not isinstance(base_revision, int) or base_revision >= current_head_revision:
            continue

        intent_id = intent.get("intentId")
        scope = intent.get("resourceScope") or "unknown"

        if not intent_id:
            raise ValueError("Pending intent requires intentId")

        findings.append(
            {
                "findingId": _finding_id("stale_baseline", scope, [intent_id]),
                "conflictKind": "stale_baseline",
                "severity": "high",
                "affectedIntentIds": [intent_id],
                "resourceScope": scope,
                "reasons": [
                    "base_revision:%s" % base_revision,
                    "current_head_revision:%s" % current_head_revision,
                ],
            }
        )

    return findings


def evaluate_concurrent_edits(change_intents: list[dict]) -> list[dict]:
    """Return concurrent-edit findings when multiple pending intents share a scope."""
    pending_by_scope: dict[str, list[dict]] = defaultdict(list)

    for intent in change_intents:
        if not isinstance(intent, dict) or intent.get("status") != "pending":
            continue

        scope = intent.get("resourceScope")

        if not scope:
            raise ValueError("Pending intent requires resourceScope")

        pending_by_scope[scope].append(intent)

    findings: list[dict] = []

    for scope, group in pending_by_scope.items():
        if len(group) < 2:
            continue

        intent_ids = [row["intentId"] for row in group if row.get("intentId")]

        if len(intent_ids) < 2:
            continue

        findings.append(
            {
                "findingId": _finding_id("concurrent_edit", scope, intent_ids),
                "conflictKind": "concurrent_edit",
                "severity": "high",
                "affectedIntentIds": intent_ids,
                "resourceScope": scope,
                "reasons": ["multiple_pending_intents:%s" % len(intent_ids)],
            }
        )

    return findings


def build_resolution_recommendations(conflict_findings: list[dict]) -> list[dict]:
    """Map conflict findings to advisory merge, cancel, or refresh actions."""
    recommendations: list[dict] = []

    for finding in conflict_findings:
        if not isinstance(finding, dict):
            continue

        kind = finding.get("conflictKind")
        intent_ids = finding.get("affectedIntentIds") or []
        finding_id = finding.get("findingId")

        if not intent_ids:
            continue

        if kind == "stale_baseline":
            recommendations.append(
                {
                    "recommendationId": _recommendation_id("refresh_baseline", intent_ids),
                    "actionKind": "refresh_baseline",
                    "targetIntentIds": intent_ids,
                    "relatedFindingIds": [finding_id] if finding_id else [],
                    "rationale": "Rebase pending intent onto current head before merge or execution.",
                }
            )
            continue

        if kind == "concurrent_edit":
            merge_targets = list(intent_ids)
            cancel_target = intent_ids[-1]

            recommendations.append(
                {
                    "recommendationId": _recommendation_id("merge", merge_targets),
                    "actionKind": "merge",
                    "targetIntentIds": merge_targets,
                    "relatedFindingIds": [finding_id] if finding_id else [],
                    "rationale": "Merge compatible concurrent edits after three-way review.",
                }
            )
            recommendations.append(
                {
                    "recommendationId": _recommendation_id("cancel", [cancel_target]),
                    "actionKind": "cancel",
                    "targetIntentIds": [cancel_target],
                    "relatedFindingIds": [finding_id] if finding_id else [],
                    "rationale": "Cancel lower-precedence concurrent intent when merge is unsafe.",
                }
            )

    return recommendations


def enrich_conflict_analysis(document: dict) -> dict:
    """Evaluate findings and recommendations for a manager document."""
    if not isinstance(document, dict):
        raise ValueError("Manager document is required")

    enriched = dict(document)
    intents = enriched.get("changeIntents") or []
    head = enriched.get("currentHeadRevision")

    if not isinstance(head, int):
        raise ValueError("currentHeadRevision is required")

    stale_findings = evaluate_stale_baselines(intents, current_head_revision=head)
    concurrent_findings = evaluate_concurrent_edits(intents)
    findings = stale_findings + concurrent_findings
    enriched["conflictFindings"] = findings
    enriched["resolutionRecommendations"] = build_resolution_recommendations(findings)
    enriched["summary"] = summarize_manager_document(enriched)
    enriched["advisoryOnly"] = True

    return enriched


def build_change_conflict_concurrency_manager_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    current_head_revision: int,
    change_intents: list[dict],
    policy_document_id: str | None = None,
    controller_document_id: str | None = None,
    remediation_plan_document_id: str | None = None,
    manager_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-033 change conflict and concurrency manager document."""
    if not change_intents:
        raise ValueError("At least one change intent is required")

    warnings = warnings or []
    document_id = manager_document_id or str(
        uuid.uuid5(_MANAGER_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "managerDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "currentHeadRevision": current_head_revision,
        "changeIntents": change_intents,
        "conflictFindings": [],
        "resolutionRecommendations": [],
        "warnings": warnings,
    }

    if policy_document_id:
        document["policyDocumentId"] = policy_document_id

    if controller_document_id:
        document["controllerDocumentId"] = controller_document_id

    if remediation_plan_document_id:
        document["remediationPlanDocumentId"] = remediation_plan_document_id

    return enrich_conflict_analysis(document)


def build_sample_offline_fixture_conflict_manager(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture with concurrent and stale-baseline intents tied to FND-032 policy sample."""
    policy_mod = _load_policy_module()
    policy_document = policy_mod.build_sample_offline_fixture_autonomy_policy(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    controller_document_id = policy_document.get("controllerDocumentId")
    plan_scope = "remediation-plan:%s" % (
        controller_document_id or policy_document["projectId"]
    )
    current_head_revision = 7
    warnings = ["offline_fixture_conflict_manager_only"]

    if policy_document.get("assignedAutonomyTier") not in {"stage", "approve", "deploy"}:
        warnings.append("policy_tier_below_stage_may_block_execution")

    change_intents = [
        {
            "intentId": "intent:primary",
            "resourceScope": plan_scope,
            "baseRevision": 7,
            "proposedRevision": 8,
            "actorId": "actor:controller-primary",
            "submittedAt": evaluated_at,
            "status": "pending",
        },
        {
            "intentId": "intent:secondary",
            "resourceScope": plan_scope,
            "baseRevision": 7,
            "proposedRevision": 9,
            "actorId": "actor:controller-secondary",
            "submittedAt": evaluated_at,
            "status": "pending",
        },
        {
            "intentId": "intent:stale",
            "resourceScope": plan_scope,
            "baseRevision": 4,
            "proposedRevision": 5,
            "actorId": "actor:legacy-batch",
            "submittedAt": evaluated_at,
            "status": "pending",
        },
    ]

    return build_change_conflict_concurrency_manager_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        current_head_revision=current_head_revision,
        change_intents=change_intents,
        policy_document_id=policy_document["policyDocumentId"],
        controller_document_id=controller_document_id,
        remediation_plan_document_id=controller_document_id,
        warnings=warnings,
    )