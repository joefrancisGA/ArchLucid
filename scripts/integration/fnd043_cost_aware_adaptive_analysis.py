"""Reference cost-aware adaptive analysis plans (FND-043).

Compute budgets, staged depth, information-gain thresholds, and stop rules
linked to FND-042 explanation posture. Does not execute analysis workloads.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ADAPTIVE_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000430043")
_ROOT = Path(__file__).resolve().parents[2]
_EXPLANATION_MODULE = _ROOT / "scripts" / "integration" / "fnd042_decision_explanation_evidence_citations.py"


def _load_explanation_module():
    spec = importlib.util.spec_from_file_location(
        "fnd042_decision_explanation_evidence_citations", _EXPLANATION_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_adaptive_analysis_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-043 document."""
    stages = document.get("analysisStages") or []

    planned = sum(
        int(row.get("estimatedTokenCost", 0))
        for row in stages
        if isinstance(row, dict)
    )

    return {
        "stageCount": len(stages),
        "stopRuleCount": len(document.get("stopRules") or []),
        "plannedTokenCost": planned,
    }


def standard_compute_budget_envelope() -> dict:
    """Reference compute envelope for advisory analysis planning."""
    return {
        "tokenBudget": 48000,
        "wallClockBudgetMs": 240000,
        "maxAnalysisStages": 3,
    }


def standard_analysis_stages(*, throttle: bool) -> list[dict]:
    """Staged analysis depth with information-gain floors."""
    if throttle:
        return [
            {
                "stageId": "stage:topology-scan",
                "depthLevel": 1,
                "estimatedTokenCost": 8000,
                "minInformationGain": 0.35,
            },
            {
                "stageId": "stage:finding-triage",
                "depthLevel": 2,
                "estimatedTokenCost": 12000,
                "minInformationGain": 0.25,
            },
        ]

    return [
        {
            "stageId": "stage:topology-scan",
            "depthLevel": 1,
            "estimatedTokenCost": 8000,
            "minInformationGain": 0.35,
        },
        {
            "stageId": "stage:finding-triage",
            "depthLevel": 2,
            "estimatedTokenCost": 12000,
            "minInformationGain": 0.25,
        },
        {
            "stageId": "stage:attack-path-expand",
            "depthLevel": 3,
            "estimatedTokenCost": 18000,
            "minInformationGain": 0.18,
        },
    ]


def standard_stop_rules(*, citation_gate_active: bool) -> list[dict]:
    """Stop rules for budget, gain, and citation gates."""
    rules = [
        {
            "ruleId": "stop:budget-exhausted",
            "triggerKind": "budget_exhausted",
            "action": "stop_early",
        },
        {
            "ruleId": "stop:low-gain",
            "triggerKind": "low_information_gain",
            "action": "throttle_depth",
        },
    ]

    if citation_gate_active:
        rules.append(
            {
                "ruleId": "stop:citation-gate",
                "triggerKind": "citation_gate_active",
                "action": "throttle_depth",
            }
        )

    return rules


def derive_analysis_control_verdict(
    *,
    explanation_verdict: str | None,
    stages: list[dict],
    budget: dict,
) -> dict:
    """Select analysis control posture from explanation and planned cost."""
    if explanation_verdict == "insufficient_evidence":
        return {
            "verdict": "blocked",
            "rationale": "Explanation insufficient; adaptive analysis planning blocked.",
        }

    planned = sum(int(row.get("estimatedTokenCost", 0)) for row in stages if isinstance(row, dict))
    token_budget = int(budget.get("tokenBudget", 0))

    if planned > token_budget:
        return {
            "verdict": "stop_early_budget",
            "rationale": "Planned token cost exceeds envelope; stop-after-current-stage rule applies.",
        }

    if explanation_verdict == "citations_required":
        return {
            "verdict": "staged_throttle",
            "rationale": "Citation gate active; depth throttled to staged scan and triage only.",
        }

    if explanation_verdict == "citations_complete":
        return {
            "verdict": "proceed_full_depth",
            "rationale": "Citations complete and planned cost within budget; full staged depth allowed.",
        }

    return {
        "verdict": "staged_throttle",
        "rationale": "Explanation posture unknown; default to throttled staged analysis.",
    }


def enrich_cost_aware_adaptive_analysis(
    document: dict,
    *,
    explanation_document: dict | None = None,
) -> dict:
    """Populate budget, stages, stop rules, and control verdict."""
    if not isinstance(document, dict):
        raise ValueError("Adaptive analysis document is required")

    enriched = dict(document)
    explanation_verdict = None

    if explanation_document is not None:
        explanation_verdict = (explanation_document.get("explanationVerdict") or {}).get("verdict")

    citation_gate = explanation_verdict in {"citations_required", "insufficient_evidence"}
    throttle = explanation_verdict != "citations_complete"
    budget = standard_compute_budget_envelope()
    stages = standard_analysis_stages(throttle=throttle)

    enriched["computeBudgetEnvelope"] = budget
    enriched["analysisStages"] = stages
    enriched["stopRules"] = standard_stop_rules(citation_gate_active=citation_gate)
    enriched["analysisControlVerdict"] = derive_analysis_control_verdict(
        explanation_verdict=explanation_verdict,
        stages=stages,
        budget=budget,
    )
    enriched["summary"] = summarize_adaptive_analysis_document(enriched)
    enriched["budgetAwarePlanningOnly"] = True

    return enriched


def build_cost_aware_adaptive_analysis_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    decision_explanation_document_id: str | None = None,
    adaptive_analysis_document_id: str | None = None,
    warnings: list[str] | None = None,
    explanation_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-043 adaptive analysis document."""
    warnings = warnings or []
    document_id = adaptive_analysis_document_id or str(
        uuid.uuid5(_ADAPTIVE_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "adaptiveAnalysisDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "computeBudgetEnvelope": standard_compute_budget_envelope(),
        "analysisStages": [],
        "stopRules": [],
        "analysisControlVerdict": {
            "verdict": "blocked",
            "rationale": "pending adaptive analysis evaluation",
        },
        "summary": {
            "stageCount": 0,
            "stopRuleCount": 0,
            "plannedTokenCost": 0,
        },
        "budgetAwarePlanningOnly": True,
        "warnings": warnings,
    }

    if decision_explanation_document_id:
        document["decisionExplanationDocumentId"] = decision_explanation_document_id

    return enrich_cost_aware_adaptive_analysis(document, explanation_document=explanation_document)


def build_sample_offline_fixture_cost_aware_adaptive_analysis(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture analysis plan tied to FND-042 citations_required explanation."""
    expl_mod = _load_explanation_module()
    explanation_document = expl_mod.build_sample_offline_fixture_decision_explanation(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_cost_aware_adaptive_analysis"]

    return build_cost_aware_adaptive_analysis_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        decision_explanation_document_id=explanation_document["decisionExplanationDocumentId"],
        warnings=warnings,
        explanation_document=explanation_document,
    )