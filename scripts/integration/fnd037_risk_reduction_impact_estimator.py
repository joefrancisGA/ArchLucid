"""Reference risk reduction impact estimates (FND-037).

Estimates people protected with uncertainty bounds from FND-036 defensive
advantage measurements. Advisory only — no causal inference engine or HRIS data.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_ESTIMATOR_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000370037")
_ROOT = Path(__file__).resolve().parents[2]
_MEASURE_MODULE = _ROOT / "scripts" / "integration" / "fnd036_defensive_advantage_measurement.py"


def _load_measure_module():
    spec = importlib.util.spec_from_file_location("fnd036_defensive_advantage_measurement", _MEASURE_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_estimator_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-037 document."""
    estimates = document.get("impactEstimates") or []

    return {
        "segmentCount": len(estimates),
        "totalAtRiskPopulation": sum(
            row.get("atRiskPopulation", 0) for row in estimates if isinstance(row, dict)
        ),
        "totalProtectedPointEstimate": sum(
            row.get("estimatedPeopleProtected", 0) for row in estimates if isinstance(row, dict)
        ),
    }


def default_workspace_segment(declared_topology_graph: dict) -> dict:
    """Single reference population segment from topology scope."""
    project_id = declared_topology_graph.get("projectId", "unknown")

    return {
        "segmentId": "segment:workspace-users:%s" % project_id,
        "segmentLabel": "Workspace users with ingress exposure",
        "atRiskPopulation": 1200,
    }


def build_impact_estimate_for_measurement(
    segment: dict,
    *,
    measurement_document: dict,
    measurement_document_id: str,
) -> dict:
    """Derive one segment impact estimate from FND-036 measurement posture."""
    if not isinstance(segment, dict):
        raise ValueError("Population segment is required")

    measurement_verdict = (measurement_document.get("measurementVerdict") or {}).get("verdict")
    metrics = measurement_document.get("advantageMetrics") or {}
    at_risk = segment.get("atRiskPopulation", 0)
    evidence_ref = "evidence:measurement:%s" % measurement_document_id

    if measurement_verdict == "advantage_demonstrated" and metrics.get("verifiedRemediationCount", 0) > 0:
        protected_point = int(at_risk * 0.35)
        uncertainty_lower = int(protected_point * 0.75)
        uncertainty_upper = int(min(at_risk, protected_point * 1.25))

        return {
            "segmentId": segment["segmentId"],
            "segmentLabel": segment["segmentLabel"],
            "atRiskPopulation": at_risk,
            "estimatedPeopleProtected": protected_point,
            "uncertaintyLower": uncertainty_lower,
            "uncertaintyUpper": uncertainty_upper,
            "causalEvidenceGrade": "inferred",
            "causalEvidenceRefs": [evidence_ref, "evidence:advantage:verified_remediation"],
        }

    if measurement_verdict == "censored_majority":
        protected_point = 0
        uncertainty_upper = int(at_risk * 0.15)

        return {
            "segmentId": segment["segmentId"],
            "segmentLabel": segment["segmentLabel"],
            "atRiskPopulation": at_risk,
            "estimatedPeopleProtected": protected_point,
            "uncertaintyLower": 0,
            "uncertaintyUpper": uncertainty_upper,
            "causalEvidenceGrade": "insufficient",
            "causalEvidenceRefs": [evidence_ref, "evidence:censored_outcomes"],
        }

    protected_point = int(at_risk * 0.05)

    return {
        "segmentId": segment["segmentId"],
        "segmentLabel": segment["segmentLabel"],
        "atRiskPopulation": at_risk,
        "estimatedPeopleProtected": protected_point,
        "uncertaintyLower": 0,
        "uncertaintyUpper": int(at_risk * 0.25),
        "causalEvidenceGrade": "insufficient",
        "causalEvidenceRefs": [evidence_ref],
    }


def derive_impact_verdict(impact_estimates: list[dict]) -> dict:
    """Classify impact verdict from segment estimates."""
    if not impact_estimates:
        return {
            "verdict": "not_estimable",
            "rationale": "No population segments supplied for impact estimation.",
        }

    grades = {row.get("causalEvidenceGrade") for row in impact_estimates if isinstance(row, dict)}

    if grades == {"observed"} or ({"observed", "inferred"} >= grades and "inferred" in grades):
        return {
            "verdict": "quantified",
            "rationale": "At least one segment has inferred or observed causal evidence with bounded uncertainty.",
        }

    if all(row.get("causalEvidenceGrade") == "insufficient" for row in impact_estimates):
        upper_bounds = [row.get("uncertaintyUpper", 0) for row in impact_estimates]
        point_estimates = [row.get("estimatedPeopleProtected", 0) for row in impact_estimates]

        if sum(point_estimates) == 0 and any(upper > 0 for upper in upper_bounds):
            return {
                "verdict": "bounded_only",
                "rationale": "Censored or inconclusive measurements limit point estimates; only upper uncertainty bounds are reported.",
            }

        return {
            "verdict": "not_estimable",
            "rationale": "Insufficient causal evidence to estimate people protected.",
        }

    return {
        "verdict": "bounded_only",
        "rationale": "Mixed evidence grades require reporting bounds without a single quantified claim.",
    }


def enrich_risk_reduction_impact(document: dict, *, measurement_document: dict | None = None) -> dict:
    """Populate impact estimates and verdict."""
    if not isinstance(document, dict):
        raise ValueError("Estimator document is required")

    if measurement_document is None:
        raise ValueError("Measurement document is required")

    enriched = dict(document)
    segment = enriched.pop("_segment_template", None)

    if segment is None:
        raise ValueError("Segment template is required on document before enrichment")

    measurement_document_id = enriched.get("measurementDocumentId") or measurement_document.get(
        "measurementDocumentId"
    )
    estimate = build_impact_estimate_for_measurement(
        segment,
        measurement_document=measurement_document,
        measurement_document_id=measurement_document_id,
    )
    enriched["impactEstimates"] = [estimate]
    enriched["impactVerdict"] = derive_impact_verdict(enriched["impactEstimates"])
    enriched["summary"] = summarize_estimator_document(enriched)
    enriched["advisoryEstimateOnly"] = True

    return enriched


def build_risk_reduction_impact_estimator_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    segment_template: dict,
    measurement_document_id: str | None = None,
    estimator_document_id: str | None = None,
    warnings: list[str] | None = None,
    measurement_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-037 risk reduction impact estimator document."""
    warnings = warnings or []
    document_id = estimator_document_id or str(
        uuid.uuid5(_ESTIMATOR_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "estimatorDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "impactEstimates": [],
        "impactVerdict": {
            "verdict": "not_estimable",
            "rationale": "pending estimation",
        },
        "summary": {
            "segmentCount": 0,
            "totalAtRiskPopulation": 0,
            "totalProtectedPointEstimate": 0,
        },
        "advisoryEstimateOnly": True,
        "warnings": warnings,
        "_segment_template": segment_template,
    }

    if measurement_document_id:
        document["measurementDocumentId"] = measurement_document_id

    enriched = enrich_risk_reduction_impact(document, measurement_document=measurement_document)
    enriched.pop("_segment_template", None)

    return enriched


def build_sample_offline_fixture_risk_reduction_impact(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture impact estimate tied to FND-036 measurement (censored majority)."""
    measure_mod = _load_measure_module()
    measurement_document = measure_mod.build_sample_offline_fixture_defensive_advantage_measurement(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_risk_reduction_impact"]
    segment = default_workspace_segment(declared_topology_graph)

    if measurement_document.get("measurementVerdict", {}).get("verdict") != "censored_majority":
        warnings.append("unexpected_measurement_verdict_in_fixture")

    return build_risk_reduction_impact_estimator_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        segment_template=segment,
        measurement_document_id=measurement_document["measurementDocumentId"],
        warnings=warnings,
        measurement_document=measurement_document,
    )