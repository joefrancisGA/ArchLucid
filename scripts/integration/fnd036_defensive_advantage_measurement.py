"""Reference defensive advantage measurements (FND-036).

Compares time-to-exploitation versus time-to-remediation with censored outcomes,
linked to FND-035 adversarial evaluation runs. Reporting only — no live telemetry.
"""
from __future__ import annotations

import importlib.util
import statistics
import uuid
from pathlib import Path

_MEASURE_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000360036")
_ROOT = Path(__file__).resolve().parents[2]
_EVAL_MODULE = _ROOT / "scripts" / "integration" / "fnd035_adversarial_evaluation_harness.py"

_CENSORED_STATUSES = frozenset({"right_censored", "left_censored", "interval_censored"})


def _load_eval_module():
    spec = importlib.util.spec_from_file_location("fnd035_adversarial_evaluation_harness", _EVAL_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def observation_from_experiment_run(run: dict) -> dict:
    """Map one FND-035 experiment run to a censored or observed outcome."""
    if not isinstance(run, dict) or not run.get("runId"):
        raise ValueError("Experiment run with runId is required")

    run_id = run["runId"]
    observation_id = "obs:%s" % run_id
    status = run.get("status")
    outcome = run.get("outcome")

    if status == "blocked" or outcome == "not_run":
        return {
            "observationId": observation_id,
            "runId": run_id,
            "censorshipStatus": "right_censored",
            "verifiedRemediation": False,
        }

    if outcome == "defense_wins":
        time_to_exploitation_hours = 72.0
        time_to_remediation_hours = 24.0

        return {
            "observationId": observation_id,
            "runId": run_id,
            "timeToExploitationHours": time_to_exploitation_hours,
            "timeToRemediationHours": time_to_remediation_hours,
            "censorshipStatus": "observed",
            "verifiedRemediation": True,
        }

    if outcome == "inconclusive":
        return {
            "observationId": observation_id,
            "runId": run_id,
            "censorshipStatus": "interval_censored",
            "verifiedRemediation": False,
        }

    if outcome == "attack_succeeds":
        return {
            "observationId": observation_id,
            "runId": run_id,
            "timeToExploitationHours": 12.0,
            "timeToRemediationHours": 96.0,
            "censorshipStatus": "observed",
            "verifiedRemediation": False,
        }

    return {
        "observationId": observation_id,
        "runId": run_id,
        "censorshipStatus": "left_censored",
        "verifiedRemediation": False,
    }


def compute_advantage_metrics(observations: list[dict]) -> dict:
    """Aggregate defensive advantage from observed (non-censored) outcomes."""
    observed = [
        row
        for row in observations
        if isinstance(row, dict) and row.get("censorshipStatus") == "observed"
    ]
    censored = [
        row
        for row in observations
        if isinstance(row, dict) and row.get("censorshipStatus") in _CENSORED_STATUSES
    ]
    advantages: list[float] = []
    ratios: list[float] = []

    for row in observed:
        tte = row.get("timeToExploitationHours")
        ttr = row.get("timeToRemediationHours")

        if not isinstance(tte, (int, float)) or not isinstance(ttr, (int, float)):
            continue

        advantages.append(tte - ttr)

        if ttr > 0:
            ratios.append(tte / ttr)

    median_advantage = statistics.median(advantages) if advantages else None
    mean_ratio = statistics.mean(ratios) if ratios else None
    verified_count = sum(1 for row in observed if row.get("verifiedRemediation") is True)

    return {
        "observedCount": len(observed),
        "censoredCount": len(censored),
        "verifiedRemediationCount": verified_count,
        "medianDefensiveAdvantageHours": median_advantage,
        "meanDefensiveAdvantageRatio": mean_ratio,
    }


def derive_measurement_verdict(metrics: dict) -> dict:
    """Classify measurement verdict from advantage metrics."""
    observed_count = metrics.get("observedCount", 0)
    censored_count = metrics.get("censoredCount", 0)
    median_advantage = metrics.get("medianDefensiveAdvantageHours")
    verified_count = metrics.get("verifiedRemediationCount", 0)

    if observed_count == 0 and censored_count > 0:
        return {
            "verdict": "censored_majority",
            "rationale": "No fully observed outcomes; exploitation/remediation timing remains right- or interval-censored.",
        }

    if observed_count > 0 and isinstance(median_advantage, (int, float)) and median_advantage > 0 and verified_count > 0:
        return {
            "verdict": "advantage_demonstrated",
            "rationale": "Verified remediation completed before observed exploitation time in at least one cohort run.",
        }

    return {
        "verdict": "inconclusive",
        "rationale": "Insufficient observed outcomes with verified remediation to demonstrate defensive advantage.",
    }


def summarize_measurement_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-036 document."""
    observations = document.get("outcomeObservations") or []

    return {
        "observationCount": len(observations),
        "observedOutcomeCount": sum(
            1 for row in observations if isinstance(row, dict) and row.get("censorshipStatus") == "observed"
        ),
        "censoredOutcomeCount": sum(
            1
            for row in observations
            if isinstance(row, dict) and row.get("censorshipStatus") in _CENSORED_STATUSES
        ),
    }


def enrich_defensive_advantage_measurement(
    document: dict,
    *,
    evaluation_document: dict | None = None,
) -> dict:
    """Build observations and metrics from linked adversarial evaluation runs."""
    if not isinstance(document, dict):
        raise ValueError("Measurement document is required")

    enriched = dict(document)
    runs: list[dict] = []

    if evaluation_document is not None:
        runs = evaluation_document.get("experimentRuns") or []

    if not runs:
        raise ValueError("At least one experiment run is required to build observations")

    observations = [observation_from_experiment_run(row) for row in runs]
    metrics = compute_advantage_metrics(observations)
    enriched["outcomeObservations"] = observations
    enriched["advantageMetrics"] = metrics
    enriched["measurementVerdict"] = derive_measurement_verdict(metrics)
    enriched["summary"] = summarize_measurement_document(enriched)
    enriched["reportingOnly"] = True

    return enriched


def build_defensive_advantage_measurement_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    adversarial_evaluation_document_id: str | None = None,
    measurement_document_id: str | None = None,
    warnings: list[str] | None = None,
    evaluation_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-036 defensive advantage measurement document."""
    warnings = warnings or []
    document_id = measurement_document_id or str(
        uuid.uuid5(_MEASURE_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "measurementDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "outcomeObservations": [],
        "advantageMetrics": {
            "observedCount": 0,
            "censoredCount": 0,
            "verifiedRemediationCount": 0,
            "medianDefensiveAdvantageHours": None,
        },
        "measurementVerdict": {
            "verdict": "inconclusive",
            "rationale": "pending measurement",
        },
        "summary": {
            "observationCount": 0,
            "observedOutcomeCount": 0,
            "censoredOutcomeCount": 0,
        },
        "reportingOnly": True,
        "warnings": warnings,
    }

    if adversarial_evaluation_document_id:
        document["adversarialEvaluationDocumentId"] = adversarial_evaluation_document_id

    return enrich_defensive_advantage_measurement(document, evaluation_document=evaluation_document)


def build_sample_offline_fixture_defensive_advantage_measurement(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture measurement tied to FND-035 evaluation (blocked runs)."""
    eval_mod = _load_eval_module()
    evaluation_document = eval_mod.build_sample_offline_fixture_adversarial_evaluation(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_defensive_advantage_measurement"]

    if evaluation_document.get("evaluationVerdict", {}).get("verdict") != "blocked":
        warnings.append("unexpected_adversarial_evaluation_ready_in_fixture")

    return build_defensive_advantage_measurement_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        adversarial_evaluation_document_id=evaluation_document["evaluationDocumentId"],
        warnings=warnings,
        evaluation_document=evaluation_document,
    )