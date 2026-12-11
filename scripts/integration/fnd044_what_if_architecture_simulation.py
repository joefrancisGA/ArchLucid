"""Reference what-if architecture simulation packages (FND-044).

Proposed graph mutations and counterfactual impact estimates linked to FND-043
analysis control posture. Does not apply mutations to production topology.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_WHAT_IF_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000440044")
_ROOT = Path(__file__).resolve().parents[2]
_ADAPTIVE_MODULE = _ROOT / "scripts" / "integration" / "fnd043_cost_aware_adaptive_analysis.py"


def _load_adaptive_module():
    spec = importlib.util.spec_from_file_location(
        "fnd043_cost_aware_adaptive_analysis", _ADAPTIVE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_what_if_simulation_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-044 document."""
    impacts = document.get("counterfactualImpacts") or []
    max_blast = 0.0

    for row in impacts:
        if isinstance(row, dict):
            max_blast = max(max_blast, float(row.get("blastRadiusScore", 0.0)))

    return {
        "mutationCount": len(document.get("proposedGraphMutations") or []),
        "impactCount": len(impacts),
        "maxBlastRadiusScore": max_blast,
    }


def standard_proposed_graph_mutations(*, scoped_preview: bool) -> list[dict]:
    """Dry-run mutations for counterfactual topology review."""
    mutations = [
        {
            "mutationId": "mut:segment-public-subnet",
            "operation": "add_edge",
            "targetNodeId": "node:public-subnet",
            "relatedNodeId": "node:app-gateway",
            "dryRun": True,
        }
    ]

    if not scoped_preview:
        mutations.append(
            {
                "mutationId": "mut:remove-legacy-peering",
                "operation": "remove_edge",
                "targetNodeId": "node:legacy-vnet",
                "relatedNodeId": "node:hub-vnet",
                "dryRun": True,
            }
        )

    return mutations


def standard_counterfactual_impacts(*, scoped_preview: bool) -> list[dict]:
    """Impact estimates for proposed mutations."""
    impacts = [
        {
            "impactId": "impact:exposure-path",
            "severity": "medium",
            "blastRadiusScore": 0.42,
            "affectedNodeIds": ["node:public-subnet", "node:app-gateway"],
        }
    ]

    if not scoped_preview:
        impacts.append(
            {
                "impactId": "impact:peering-isolation",
                "severity": "high",
                "blastRadiusScore": 0.61,
                "affectedNodeIds": ["node:legacy-vnet", "node:hub-vnet", "node:dns-forwarder"],
            }
        )

    return impacts


def derive_simulation_verdict(*, analysis_verdict: str | None) -> dict:
    """Select simulation scope from adaptive analysis control posture."""
    if analysis_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Adaptive analysis blocked; what-if simulation cannot proceed.",
        }

    if analysis_verdict == "stop_early_budget":
        return {
            "verdict": "scoped_preview",
            "rationale": "Budget stop rule active; limit to a single dry-run mutation preview.",
        }

    if analysis_verdict == "staged_throttle":
        return {
            "verdict": "scoped_preview",
            "rationale": "Analysis throttled; counterfactual preview scoped to one mutation.",
        }

    if analysis_verdict == "proceed_full_depth":
        return {
            "verdict": "full_counterfactual",
            "rationale": "Analysis control allows full counterfactual mutation set in dry-run mode.",
        }

    return {
        "verdict": "scoped_preview",
        "rationale": "Unknown analysis posture; default to scoped dry-run preview.",
    }


def enrich_what_if_architecture_simulation(
    document: dict,
    *,
    adaptive_document: dict | None = None,
) -> dict:
    """Populate mutations, impacts, and simulation verdict."""
    if not isinstance(document, dict):
        raise ValueError("What-if simulation document is required")

    enriched = dict(document)
    analysis_verdict = None

    if adaptive_document is not None:
        analysis_verdict = (adaptive_document.get("analysisControlVerdict") or {}).get("verdict")

    simulation_verdict = derive_simulation_verdict(analysis_verdict=analysis_verdict)
    scoped = simulation_verdict["verdict"] != "full_counterfactual"

    enriched["proposedGraphMutations"] = standard_proposed_graph_mutations(scoped_preview=scoped)
    enriched["counterfactualImpacts"] = standard_counterfactual_impacts(scoped_preview=scoped)
    enriched["simulationVerdict"] = simulation_verdict
    enriched["summary"] = summarize_what_if_simulation_document(enriched)
    enriched["counterfactualOnly"] = True

    return enriched


def build_what_if_architecture_simulation_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    adaptive_analysis_document_id: str | None = None,
    what_if_simulation_document_id: str | None = None,
    warnings: list[str] | None = None,
    adaptive_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-044 what-if simulation document."""
    warnings = warnings or []
    document_id = what_if_simulation_document_id or str(
        uuid.uuid5(_WHAT_IF_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "whatIfSimulationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "proposedGraphMutations": [],
        "counterfactualImpacts": [],
        "simulationVerdict": {
            "verdict": "blocked",
            "rationale": "pending what-if simulation evaluation",
        },
        "summary": {
            "mutationCount": 0,
            "impactCount": 0,
            "maxBlastRadiusScore": 0.0,
        },
        "counterfactualOnly": True,
        "warnings": warnings,
    }

    if adaptive_analysis_document_id:
        document["adaptiveAnalysisDocumentId"] = adaptive_analysis_document_id

    return enrich_what_if_architecture_simulation(document, adaptive_document=adaptive_document)


def build_sample_offline_fixture_what_if_architecture_simulation(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture simulation tied to FND-043 staged_throttle analysis."""
    adaptive_mod = _load_adaptive_module()
    adaptive_document = adaptive_mod.build_sample_offline_fixture_cost_aware_adaptive_analysis(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_what_if_architecture_simulation"]

    return build_what_if_architecture_simulation_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        adaptive_analysis_document_id=adaptive_document["adaptiveAnalysisDocumentId"],
        warnings=warnings,
        adaptive_document=adaptive_document,
    )