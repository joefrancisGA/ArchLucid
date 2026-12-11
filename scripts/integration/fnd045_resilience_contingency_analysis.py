"""Reference resilience and contingency analysis packages (FND-045).

N-1/N-2 dependency scenarios, common-mode failures, and continuity assessments
linked to FND-044 simulation posture. Does not execute failover or DR runbooks.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_RESILIENCE_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000450045")
_ROOT = Path(__file__).resolve().parents[2]
_WHAT_IF_MODULE = _ROOT / "scripts" / "integration" / "fnd044_what_if_architecture_simulation.py"


def _load_what_if_module():
    spec = importlib.util.spec_from_file_location(
        "fnd044_what_if_architecture_simulation", _WHAT_IF_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_resilience_contingency_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-045 document."""
    scenarios = document.get("dependencyFailureScenarios") or []
    assessments = document.get("continuityAssessments") or []

    return {
        "scenarioCount": len(scenarios),
        "criticalServiceCount": sum(
            1
            for row in assessments
            if isinstance(row, dict) and row.get("continuityTier") == "tier_1_critical"
        ),
        "commonModeScenarioCount": sum(
            1
            for row in scenarios
            if isinstance(row, dict) and row.get("failureMode") == "common_mode"
        ),
    }


def standard_dependency_failure_scenarios(*, include_common_mode: bool) -> list[dict]:
    """Reference dependency failure scenarios for offline fixtures."""
    scenarios = [
        {
            "scenarioId": "scn:n-1-app-gateway",
            "failureMode": "n_minus_1",
            "primaryNodeId": "node:app-gateway",
            "dependentServiceIds": ["service:review-api", "service:evidence-ingest"],
        },
        {
            "scenarioId": "scn:n-2-dns-forwarder",
            "failureMode": "n_minus_2",
            "primaryNodeId": "node:dns-forwarder",
            "dependentServiceIds": ["service:review-api", "service:connector-sync"],
        },
    ]

    if include_common_mode:
        scenarios.append(
            {
                "scenarioId": "scn:common-mode-region",
                "failureMode": "common_mode",
                "primaryNodeId": "node:primary-region",
                "dependentServiceIds": ["service:review-api", "service:evidence-ingest", "service:connector-sync"],
            }
        )

    return scenarios


def standard_continuity_assessments() -> list[dict]:
    """Continuity tiers and RTO references for critical paths."""
    return [
        {
            "assessmentId": "cont:review-api",
            "serviceId": "service:review-api",
            "continuityTier": "tier_1_critical",
            "recoveryTimeObjectiveHours": 4,
        },
        {
            "assessmentId": "cont:evidence-ingest",
            "serviceId": "service:evidence-ingest",
            "continuityTier": "tier_2_important",
            "recoveryTimeObjectiveHours": 12,
        },
        {
            "assessmentId": "cont:connector-sync",
            "serviceId": "service:connector-sync",
            "continuityTier": "tier_2_important",
            "recoveryTimeObjectiveHours": 24,
        },
    ]


def derive_resilience_verdict(
    *,
    simulation_verdict: str | None,
    max_blast_radius: float,
) -> dict:
    """Select resilience posture from simulation scope and counterfactual blast radius."""
    if simulation_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "What-if simulation blocked; resilience analysis cannot proceed.",
        }

    if simulation_verdict == "scoped_preview" or max_blast_radius >= 0.4:
        return {
            "verdict": "continuity_gap",
            "rationale": "Scoped simulation or elevated blast radius indicates unresolved continuity gaps.",
        }

    if simulation_verdict == "full_counterfactual":
        return {
            "verdict": "continuity_sufficient",
            "rationale": "Full counterfactual simulation completed with acceptable blast radius for declared tiers.",
        }

    return {
        "verdict": "continuity_gap",
        "rationale": "Simulation posture unknown; treat continuity as gap until full counterfactual evidence exists.",
    }


def enrich_resilience_contingency_analysis(
    document: dict,
    *,
    simulation_document: dict | None = None,
) -> dict:
    """Populate scenarios, assessments, and resilience verdict."""
    if not isinstance(document, dict):
        raise ValueError("Resilience contingency document is required")

    enriched = dict(document)
    simulation_verdict = None
    max_blast = 0.0

    if simulation_document is not None:
        simulation_verdict = (simulation_document.get("simulationVerdict") or {}).get("verdict")
        max_blast = float((simulation_document.get("summary") or {}).get("maxBlastRadiusScore", 0.0))

    include_common_mode = simulation_verdict == "full_counterfactual"

    enriched["dependencyFailureScenarios"] = standard_dependency_failure_scenarios(
        include_common_mode=include_common_mode
    )
    enriched["continuityAssessments"] = standard_continuity_assessments()
    enriched["resilienceVerdict"] = derive_resilience_verdict(
        simulation_verdict=simulation_verdict,
        max_blast_radius=max_blast,
    )
    enriched["summary"] = summarize_resilience_contingency_document(enriched)
    enriched["advisoryResilienceOnly"] = True

    return enriched


def build_resilience_contingency_analysis_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    what_if_simulation_document_id: str | None = None,
    resilience_contingency_document_id: str | None = None,
    warnings: list[str] | None = None,
    simulation_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-045 resilience contingency document."""
    warnings = warnings or []
    document_id = resilience_contingency_document_id or str(
        uuid.uuid5(_RESILIENCE_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "resilienceContingencyDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "dependencyFailureScenarios": [],
        "continuityAssessments": [],
        "resilienceVerdict": {
            "verdict": "blocked",
            "rationale": "pending resilience contingency evaluation",
        },
        "summary": {
            "scenarioCount": 0,
            "criticalServiceCount": 0,
            "commonModeScenarioCount": 0,
        },
        "advisoryResilienceOnly": True,
        "warnings": warnings,
    }

    if what_if_simulation_document_id:
        document["whatIfSimulationDocumentId"] = what_if_simulation_document_id

    return enrich_resilience_contingency_analysis(document, simulation_document=simulation_document)


def build_sample_offline_fixture_resilience_contingency_analysis(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture resilience tied to FND-044 scoped_preview simulation."""
    what_if_mod = _load_what_if_module()
    simulation_document = what_if_mod.build_sample_offline_fixture_what_if_architecture_simulation(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_resilience_contingency_analysis"]

    return build_resilience_contingency_analysis_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        what_if_simulation_document_id=simulation_document["whatIfSimulationDocumentId"],
        warnings=warnings,
        simulation_document=simulation_document,
    )