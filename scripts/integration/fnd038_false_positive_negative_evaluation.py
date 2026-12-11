"""Reference false-positive / false-negative evaluation reports (FND-038).

Captures calibration metrics and conformal advisory routing pilot stats linked
to FND-037 impact posture. Advisory only — no automated routing authority.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_FP_FN_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000380038")
_MIN_ADJUDICATED_SAMPLE = 30
_ROOT = Path(__file__).resolve().parents[2]
_ESTIMATOR_MODULE = _ROOT / "scripts" / "integration" / "fnd037_risk_reduction_impact_estimator.py"


def _load_estimator_module():
    spec = importlib.util.spec_from_file_location("fnd037_risk_reduction_impact_estimator", _ESTIMATOR_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_fp_fn_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-038 document."""
    metrics = document.get("calibrationMetrics") or {}
    pilot = document.get("conformalRoutingPilot") or {}
    findings = document.get("coverageFindings") or []

    return {
        "coverageFindingCount": len(findings),
        "adjudicatedSampleSize": metrics.get("adjudicatedSampleSize", 0),
        "empiricalCoverage": pilot.get("empiricalCoverage"),
    }


def compute_calibration_rates(metrics: dict) -> dict:
    """Add FP/FN rates when denominators allow."""
    enriched = dict(metrics)
    fp = enriched.get("falsePositiveCount", 0)
    fn = enriched.get("falseNegativeCount", 0)
    tp = enriched.get("truePositiveCount", 0)
    tn = enriched.get("trueNegativeCount", 0)
    positive_den = fp + tp
    negative_den = fn + tn

    if positive_den > 0:
        enriched["falsePositiveRate"] = fp / positive_den

    if negative_den > 0:
        enriched["falseNegativeRate"] = fn / negative_den

    return enriched


def default_offline_calibration_metrics(*, under_sampled: bool) -> dict:
    """Reference adjudication counts for offline pilot fixture."""
    if under_sampled:
        return compute_calibration_rates(
            {
                "adjudicatedSampleSize": 12,
                "falsePositiveCount": 2,
                "falseNegativeCount": 1,
                "truePositiveCount": 6,
                "trueNegativeCount": 3,
            }
        )

    return compute_calibration_rates(
        {
            "adjudicatedSampleSize": 120,
            "falsePositiveCount": 8,
            "falseNegativeCount": 5,
            "truePositiveCount": 62,
            "trueNegativeCount": 45,
        }
    )


def default_conformal_routing_pilot(*, under_sampled: bool) -> dict:
    """Reference conformal routing stats for SecureNow-style pilot workflow."""
    if under_sampled:
        return {
            "pilotWorkflowId": "workflow:securenow-refresh-network-evidence",
            "targetCoverage": 0.9,
            "singletonPredictionCount": 4,
            "multiPredictionCount": 5,
            "emptyPredictionCount": 3,
            "evaluatedCaseCount": 12,
            "empiricalCoverage": 0.75,
        }

    return {
        "pilotWorkflowId": "workflow:securenow-refresh-network-evidence",
        "targetCoverage": 0.9,
        "singletonPredictionCount": 72,
        "multiPredictionCount": 38,
        "emptyPredictionCount": 10,
        "evaluatedCaseCount": 120,
        "empiricalCoverage": 0.91,
    }


def build_coverage_findings(
    *,
    under_sampled: bool,
    impact_verdict: str | None,
) -> list[dict]:
    """Derive coverage gap and drift findings from sample posture."""
    findings: list[dict] = []

    if under_sampled:
        findings.append(
            {
                "findingId": "finding:under-sampled-cohort",
                "findingKind": "under_sampled",
                "severity": "high",
                "message": "Adjudicated sample below minimum for stable FP/FN rate reporting.",
            }
        )

    if impact_verdict == "bounded_only":
        findings.append(
            {
                "findingId": "finding:impact-bounded-only",
                "findingKind": "coverage_gap",
                "severity": "medium",
                "message": "Upstream FND-037 impact estimate is bounded_only; routing slices lack causal outcome labels.",
                "sliceLabel": "impact:bounded_only",
            }
        )

    findings.append(
        {
            "findingId": "finding:provider-slice-unvalidated",
            "findingKind": "slice_drift",
            "severity": "low",
            "message": "Cross-subscription provider slice not validated in offline fixture.",
            "sliceLabel": "provider:cross-subscription",
        }
    )

    return findings


def derive_fp_fn_evaluation_verdict(
    *,
    metrics: dict,
    pilot: dict,
    coverage_findings: list[dict],
) -> dict:
    """Classify calibration verdict."""
    sample_size = metrics.get("adjudicatedSampleSize", 0)
    under_sampled = sample_size < _MIN_ADJUDICATED_SAMPLE or any(
        row.get("findingKind") == "under_sampled" for row in coverage_findings
    )

    if under_sampled:
        return {
            "verdict": "under_sampled",
            "rationale": "Adjudicated sample size or findings require review before calibrated FP/FN claims.",
        }

    empirical = pilot.get("empiricalCoverage")
    target = pilot.get("targetCoverage", 0.9)

    if isinstance(empirical, (int, float)) and empirical >= target - 0.02:
        return {
            "verdict": "calibrated",
            "rationale": "Empirical conformal coverage meets target at adjudicated sample size.",
        }

    return {
        "verdict": "not_calibrated",
        "rationale": "Empirical coverage below target or sparse slice drift limits calibration claims.",
    }


def enrich_false_positive_negative_evaluation(
    document: dict,
    *,
    impact_document: dict | None = None,
) -> dict:
    """Populate metrics, pilot stats, and verdict."""
    if not isinstance(document, dict):
        raise ValueError("Evaluation document is required")

    enriched = dict(document)
    impact_verdict = None

    if impact_document is not None:
        impact_verdict = (impact_document.get("impactVerdict") or {}).get("verdict")

    offline_fixture = "offline_fixture_fp_fn_evaluation" in (enriched.get("warnings") or [])
    under_sampled = offline_fixture or impact_verdict in {"bounded_only", "not_estimable"}

    metrics = default_offline_calibration_metrics(under_sampled=under_sampled)
    pilot = default_conformal_routing_pilot(under_sampled=under_sampled)
    findings = build_coverage_findings(under_sampled=under_sampled, impact_verdict=impact_verdict)
    enriched["calibrationMetrics"] = metrics
    enriched["conformalRoutingPilot"] = pilot
    enriched["coverageFindings"] = findings
    enriched["evaluationVerdict"] = derive_fp_fn_evaluation_verdict(
        metrics=metrics,
        pilot=pilot,
        coverage_findings=findings,
    )
    enriched["summary"] = summarize_fp_fn_document(enriched)
    enriched["advisoryOnly"] = True

    return enriched


def build_false_positive_negative_evaluation_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    impact_estimator_document_id: str | None = None,
    evaluation_document_id: str | None = None,
    warnings: list[str] | None = None,
    impact_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-038 false-positive / false-negative evaluation document."""
    warnings = warnings or []
    document_id = evaluation_document_id or str(
        uuid.uuid5(_FP_FN_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "evaluationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "calibrationMetrics": {
            "adjudicatedSampleSize": 0,
            "falsePositiveCount": 0,
            "falseNegativeCount": 0,
            "truePositiveCount": 0,
            "trueNegativeCount": 0,
        },
        "conformalRoutingPilot": {
            "pilotWorkflowId": "workflow:pending",
            "targetCoverage": 0.9,
            "singletonPredictionCount": 0,
            "multiPredictionCount": 0,
            "emptyPredictionCount": 0,
            "evaluatedCaseCount": 1,
        },
        "coverageFindings": [],
        "evaluationVerdict": {
            "verdict": "not_calibrated",
            "rationale": "pending evaluation",
        },
        "summary": {
            "coverageFindingCount": 0,
            "adjudicatedSampleSize": 0,
            "empiricalCoverage": None,
        },
        "advisoryOnly": True,
        "warnings": warnings,
    }

    if impact_estimator_document_id:
        document["impactEstimatorDocumentId"] = impact_estimator_document_id

    return enrich_false_positive_negative_evaluation(document, impact_document=impact_document)


def build_sample_offline_fixture_fp_fn_evaluation(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture FP/FN evaluation tied to FND-037 bounded_only impact."""
    estimator_mod = _load_estimator_module()
    impact_document = estimator_mod.build_sample_offline_fixture_risk_reduction_impact(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_fp_fn_evaluation"]

    return build_false_positive_negative_evaluation_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        impact_estimator_document_id=impact_document["estimatorDocumentId"],
        warnings=warnings,
        impact_document=impact_document,
    )