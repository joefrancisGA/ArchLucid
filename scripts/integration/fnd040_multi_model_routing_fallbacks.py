"""Reference multi-model routing and fallback plans (FND-040).

Evaluation-gated provider routes, fallback chains, and budget envelopes linked
to FND-039 governance posture. Does not invoke live model providers.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ROUTING_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000400040")
_ROOT = Path(__file__).resolve().parents[2]
_GOV_MODULE = _ROOT / "scripts" / "integration" / "fnd039_model_governance_prompt_injection_defenses.py"


def _load_gov_module():
    spec = importlib.util.spec_from_file_location(
        "fnd039_model_governance_prompt_injection_defenses", _GOV_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_routing_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-040 document."""
    routes = document.get("providerRoutes") or []

    return {
        "routeCount": len(routes),
        "fallbackChainCount": len(document.get("fallbackChains") or []),
        "blockedRouteCount": sum(
            1 for row in routes if isinstance(row, dict) and row.get("evaluationGateStatus") == "blocked"
        ),
    }


def standard_provider_routes(*, governance_verdict: str | None) -> list[dict]:
    """Canonical provider routes for offline fixtures."""
    primary_gate = "passed"

    if governance_verdict in {"needs_hardening", "blocked"}:
        primary_gate = "degraded"

    return [
        {
            "routeId": "route:primary-composer",
            "providerId": "cursor",
            "modelId": "composer-2.5",
            "evaluationGateStatus": primary_gate,
            "maxLatencyMs": 120000,
        },
        {
            "routeId": "route:fallback-grok",
            "providerId": "cursor",
            "modelId": "cursor-grok-4.6-high",
            "evaluationGateStatus": "passed",
            "maxLatencyMs": 180000,
        },
        {
            "routeId": "route:blocked-experimental",
            "providerId": "external",
            "modelId": "experimental-unapproved",
            "evaluationGateStatus": "blocked",
            "maxLatencyMs": 60000,
        },
    ]


def standard_fallback_chains() -> list[dict]:
    """Primary with ordered fallbacks; fail closed when chain exhausts."""
    return [
        {
            "chainId": "chain:advisory-review",
            "primaryRouteId": "route:primary-composer",
            "fallbackRouteIds": ["route:fallback-grok"],
            "failClosedOnExhaustion": True,
        }
    ]


def standard_budget_envelope() -> dict:
    """Reference token and spend caps for evaluation-gated routing."""
    return {
        "currencyCode": "USD",
        "perRequestTokenBudget": 32000,
        "dailySpendCap": 25.0,
    }


def derive_routing_decision(
    provider_routes: list[dict],
    *,
    governance_verdict: str | None,
) -> dict:
    """Select routing verdict from gate statuses and governance posture."""
    if governance_verdict == "blocked":
        return {
            "verdict": "fail_closed",
            "selectedRouteId": None,
            "rationale": "Governance envelope blocked; routing fail-closed with no provider selected.",
        }

    routes_by_id = {row["routeId"]: row for row in provider_routes if isinstance(row, dict)}
    primary = routes_by_id.get("route:primary-composer")

    if primary is None:
        return {
            "verdict": "fail_closed",
            "selectedRouteId": None,
            "rationale": "Primary route missing from provider catalog.",
        }

    if primary.get("evaluationGateStatus") == "passed":
        return {
            "verdict": "primary_available",
            "selectedRouteId": primary["routeId"],
            "rationale": "Primary route passed evaluation gate within latency budget.",
        }

    if primary.get("evaluationGateStatus") == "degraded":
        fallback = routes_by_id.get("route:fallback-grok")

        if fallback and fallback.get("evaluationGateStatus") == "passed":
            return {
                "verdict": "fallback_active",
                "selectedRouteId": fallback["routeId"],
                "rationale": "Primary degraded under governance hardening; fallback route selected.",
            }

    return {
        "verdict": "fail_closed",
        "selectedRouteId": None,
        "rationale": "No passed route available under evaluation gates.",
    }


def enrich_multi_model_routing(document: dict, *, governance_document: dict | None = None) -> dict:
    """Populate routes, chains, and routing decision."""
    if not isinstance(document, dict):
        raise ValueError("Routing document is required")

    enriched = dict(document)
    governance_verdict = None

    if governance_document is not None:
        governance_verdict = (governance_document.get("governanceVerdict") or {}).get("verdict")

    routes = standard_provider_routes(governance_verdict=governance_verdict)
    enriched["providerRoutes"] = routes
    enriched["fallbackChains"] = standard_fallback_chains()
    enriched["budgetEnvelope"] = standard_budget_envelope()
    enriched["routingDecision"] = derive_routing_decision(routes, governance_verdict=governance_verdict)
    enriched["summary"] = summarize_routing_document(enriched)
    enriched["evaluationGatedOnly"] = True

    return enriched


def build_multi_model_routing_fallbacks_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    governance_document_id: str | None = None,
    routing_document_id: str | None = None,
    warnings: list[str] | None = None,
    governance_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-040 multi-model routing document."""
    warnings = warnings or []
    document_id = routing_document_id or str(
        uuid.uuid5(_ROUTING_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "routingDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "providerRoutes": [],
        "fallbackChains": [],
        "budgetEnvelope": standard_budget_envelope(),
        "routingDecision": {
            "verdict": "fail_closed",
            "selectedRouteId": None,
            "rationale": "pending routing evaluation",
        },
        "summary": {
            "routeCount": 0,
            "fallbackChainCount": 0,
            "blockedRouteCount": 0,
        },
        "evaluationGatedOnly": True,
        "warnings": warnings,
    }

    if governance_document_id:
        document["governanceDocumentId"] = governance_document_id

    return enrich_multi_model_routing(document, governance_document=governance_document)


def build_sample_offline_fixture_multi_model_routing(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture routing tied to FND-039 needs_hardening governance."""
    gov_mod = _load_gov_module()
    governance_document = gov_mod.build_sample_offline_fixture_model_governance(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_multi_model_routing"]

    return build_multi_model_routing_fallbacks_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        governance_document_id=governance_document["governanceDocumentId"],
        warnings=warnings,
        governance_document=governance_document,
    )