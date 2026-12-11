"""Reference architecture alternatives optimizer packages (FND-046).

Pareto tradeoffs across risk, cost, performance, and compliance linked to FND-045
resilience posture. Does not select or deploy a production architecture.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ALTERNATIVES_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000460046")
_ROOT = Path(__file__).resolve().parents[2]
_RESILIENCE_MODULE = _ROOT / "scripts" / "integration" / "fnd045_resilience_contingency_analysis.py"
_OBJECTIVES = ("riskScore", "costScore", "performanceScore", "complianceScore")


def _load_resilience_module():
    spec = importlib.util.spec_from_file_location(
        "fnd045_resilience_contingency_analysis", _RESILIENCE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def _dominates(left: dict, right: dict) -> bool:
    """Return True when left Pareto-dominates right on all four minimization objectives."""
    left_scores = left.get("objectiveScores") or {}
    right_scores = right.get("objectiveScores") or {}
    not_worse = True
    strictly_better = False

    for key in _OBJECTIVES:
        left_value = float(left_scores.get(key, 1.0))
        right_value = float(right_scores.get(key, 1.0))

        if left_value > right_value:
            not_worse = False
            break

        if left_value < right_value:
            strictly_better = True

    return not_worse and strictly_better


def compute_pareto_frontier(alternatives: list[dict]) -> list[str]:
    """Return alternative ids on the non-dominated Pareto frontier."""
    frontier_ids: list[str] = []

    for candidate in alternatives:
        if not isinstance(candidate, dict):
            continue

        candidate_id = candidate.get("alternativeId")
        if not candidate_id:
            continue

        dominated = False

        for other in alternatives:
            if not isinstance(other, dict):
                continue

            if other.get("alternativeId") == candidate_id:
                continue

            if _dominates(other, candidate):
                dominated = True
                break

        if not dominated:
            frontier_ids.append(candidate_id)

    return frontier_ids


def summarize_alternatives_optimizer_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-046 document."""
    alternatives = document.get("architectureAlternatives") or []
    frontier_ids = document.get("paretoFrontierAlternativeIds") or []
    frontier_set = set(frontier_ids)

    return {
        "alternativeCount": len(alternatives),
        "frontierCount": len(frontier_set),
        "dominatedAlternativeCount": max(len(alternatives) - len(frontier_set), 0),
    }


def standard_architecture_alternatives() -> list[dict]:
    """Reference architecture alternatives for offline fixtures."""
    return [
        {
            "alternativeId": "alt:baseline-segmented",
            "label": "Segmented hub-spoke with private endpoints",
            "objectiveScores": {
                "riskScore": 0.22,
                "costScore": 0.48,
                "performanceScore": 0.35,
                "complianceScore": 0.18,
            },
        },
        {
            "alternativeId": "alt:aggressive-zero-trust",
            "label": "Zero-trust perimeter with full private link mesh",
            "objectiveScores": {
                "riskScore": 0.12,
                "costScore": 0.72,
                "performanceScore": 0.42,
                "complianceScore": 0.15,
            },
        },
        {
            "alternativeId": "alt:cost-optimized-shared",
            "label": "Shared platform services with managed egress",
            "objectiveScores": {
                "riskScore": 0.38,
                "costScore": 0.28,
                "performanceScore": 0.52,
                "complianceScore": 0.32,
            },
        },
    ]


def derive_optimizer_verdict(
    *,
    resilience_verdict: str | None,
    frontier_count: int,
    alternative_count: int,
) -> dict:
    """Select optimizer posture from resilience continuity and computed frontier."""
    if resilience_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Resilience analysis blocked; alternatives optimization cannot proceed.",
        }

    if resilience_verdict == "continuity_gap":
        return {
            "verdict": "frontier_incomplete",
            "rationale": "Continuity gaps remain; Pareto frontier is advisory only until resilience is sufficient.",
        }

    if frontier_count >= 2 and alternative_count >= frontier_count:
        return {
            "verdict": "frontier_ready",
            "rationale": "Non-dominated alternatives computed across risk, cost, performance, and compliance.",
        }

    return {
        "verdict": "frontier_incomplete",
        "rationale": "Insufficient non-dominated alternatives for a stable Pareto frontier.",
    }


def enrich_architecture_alternatives_optimizer(
    document: dict,
    *,
    resilience_document: dict | None = None,
) -> dict:
    """Populate alternatives, frontier ids, and optimizer verdict."""
    if not isinstance(document, dict):
        raise ValueError("Architecture alternatives document is required")

    enriched = dict(document)
    resilience_verdict = None

    if resilience_document is not None:
        resilience_verdict = (resilience_document.get("resilienceVerdict") or {}).get("verdict")

    alternatives = standard_architecture_alternatives()
    frontier_ids = compute_pareto_frontier(alternatives)
    enriched["architectureAlternatives"] = alternatives
    enriched["paretoFrontierAlternativeIds"] = frontier_ids
    enriched["optimizerVerdict"] = derive_optimizer_verdict(
        resilience_verdict=resilience_verdict,
        frontier_count=len(frontier_ids),
        alternative_count=len(alternatives),
    )
    enriched["summary"] = summarize_alternatives_optimizer_document(enriched)
    enriched["paretoTradeoffPlanningOnly"] = True

    return enriched


def build_architecture_alternatives_optimizer_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    resilience_contingency_document_id: str | None = None,
    architecture_alternatives_document_id: str | None = None,
    warnings: list[str] | None = None,
    resilience_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-046 architecture alternatives document."""
    warnings = warnings or []
    document_id = architecture_alternatives_document_id or str(
        uuid.uuid5(_ALTERNATIVES_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "architectureAlternativesDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "architectureAlternatives": [],
        "paretoFrontierAlternativeIds": [],
        "optimizerVerdict": {
            "verdict": "blocked",
            "rationale": "pending alternatives optimization",
        },
        "summary": {
            "alternativeCount": 0,
            "frontierCount": 0,
            "dominatedAlternativeCount": 0,
        },
        "paretoTradeoffPlanningOnly": True,
        "warnings": warnings,
    }

    if resilience_contingency_document_id:
        document["resilienceContingencyDocumentId"] = resilience_contingency_document_id

    return enrich_architecture_alternatives_optimizer(document, resilience_document=resilience_document)


def build_sample_offline_fixture_architecture_alternatives_optimizer(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture alternatives tied to FND-045 continuity_gap posture."""
    resilience_mod = _load_resilience_module()
    resilience_document = resilience_mod.build_sample_offline_fixture_resilience_contingency_analysis(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_architecture_alternatives_optimizer"]

    return build_architecture_alternatives_optimizer_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        resilience_contingency_document_id=resilience_document["resilienceContingencyDocumentId"],
        warnings=warnings,
        resilience_document=resilience_document,
    )