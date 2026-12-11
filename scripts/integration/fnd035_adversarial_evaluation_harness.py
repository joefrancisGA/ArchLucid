"""Reference adversarial evaluation harness documents (FND-035).

Models authorized attack-vs-defense experiment cohorts and run outcomes linked
to FND-034 verification gates. Does not execute live attacks or mutate tenants.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_EVAL_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000350035")
_ROOT = Path(__file__).resolve().parents[2]
_HARNESS_MODULE = _ROOT / "scripts" / "integration" / "fnd034_verification_harness_security_corrections.py"


def _load_harness_module():
    spec = importlib.util.spec_from_file_location(
        "fnd034_verification_harness_security_corrections", _HARNESS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_evaluation_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-035 document."""
    if not isinstance(document, dict):
        raise ValueError("Evaluation document is required")

    cohorts = document.get("experimentCohorts") or []
    runs = document.get("experimentRuns") or []

    return {
        "cohortCount": len(cohorts),
        "runCount": len(runs),
        "completedRunCount": sum(
            1 for row in runs if isinstance(row, dict) and row.get("status") == "completed"
        ),
        "blockedRunCount": sum(1 for row in runs if isinstance(row, dict) and row.get("status") == "blocked"),
        "defenseWinCount": sum(
            1 for row in runs if isinstance(row, dict) and row.get("outcome") == "defense_wins"
        ),
    }


def _harness_gate_blocked(harness_document: dict | None) -> bool:
    if harness_document is None:
        return True

    verdict = harness_document.get("releaseGateVerdict") or {}

    return verdict.get("verdict") == "blocked"


def standard_offline_cohort() -> dict:
    """Canonical reproducible cohort for reference fixtures."""
    return {
        "cohortId": "cohort:ingress-remediation-pilot",
        "title": "Ingress remediation adversarial cohort",
        "reproducibilitySeed": "seed:fnd035-offline-fixture",
        "scenarioCount": 2,
        "participantRoleSummary": "authorized_red_team_sim + blue_team_controls",
    }


def build_offline_experiment_runs(
    *,
    cohort_id: str,
    harness_blocked: bool,
) -> list[dict]:
    """Build reference experiment runs for offline simulation."""
    if harness_blocked:
        return [
            {
                "runId": "run:sql-injection-probe",
                "cohortId": cohort_id,
                "attackScenarioId": "attack:sql-injection-staged",
                "defenseScenarioId": "defense:waf-parameterized-block",
                "status": "blocked",
                "outcome": "not_run",
                "blockedReasons": ["verification_harness_gate_blocked"],
            },
            {
                "runId": "run:lateral-movement-sim",
                "cohortId": cohort_id,
                "attackScenarioId": "attack:lateral-movement-sim",
                "defenseScenarioId": "defense:segmentation-policy",
                "status": "blocked",
                "outcome": "not_run",
                "blockedReasons": ["verification_harness_gate_blocked"],
            },
        ]

    return [
        {
            "runId": "run:sql-injection-probe",
            "cohortId": cohort_id,
            "attackScenarioId": "attack:sql-injection-staged",
            "defenseScenarioId": "defense:waf-parameterized-block",
            "status": "completed",
            "outcome": "defense_wins",
            "evidenceRef": "evidence:offline-fixture:run:sql-injection-probe",
        },
        {
            "runId": "run:lateral-movement-sim",
            "cohortId": cohort_id,
            "attackScenarioId": "attack:lateral-movement-sim",
            "defenseScenarioId": "defense:segmentation-policy",
            "status": "completed",
            "outcome": "inconclusive",
            "evidenceRef": "evidence:offline-fixture:run:lateral-movement-sim",
        },
    ]


def derive_evaluation_verdict(experiment_runs: list[dict]) -> dict:
    """Compute evaluation verdict from experiment run statuses."""
    blocked_runs = [
        row["runId"] for row in experiment_runs if isinstance(row, dict) and row.get("status") == "blocked"
    ]

    if blocked_runs and len(blocked_runs) == len(experiment_runs):
        return {
            "verdict": "blocked",
            "blockedRunIds": blocked_runs,
            "rationale": "All experiment runs blocked by upstream verification harness gate.",
        }

    if blocked_runs:
        return {
            "verdict": "needs_authorization",
            "blockedRunIds": blocked_runs,
            "rationale": "Partial cohort completed; blocked runs require harness clearance or owner authorization.",
        }

    return {
        "verdict": "cohort_reproducible",
        "blockedRunIds": [],
        "rationale": "Authorized simulation cohort completed with reproducible seeds and recorded outcomes.",
    }


def enrich_adversarial_evaluation(document: dict, *, harness_document: dict | None = None) -> dict:
    """Evaluate runs and verdict for an adversarial evaluation document."""
    if not isinstance(document, dict):
        raise ValueError("Evaluation document is required")

    enriched = dict(document)
    cohort = standard_offline_cohort()
    harness_blocked = _harness_gate_blocked(harness_document)
    offline_fixture = "offline_fixture_adversarial_evaluation" in (enriched.get("warnings") or [])

    if not offline_fixture:
        harness_blocked = True

    enriched["experimentCohorts"] = [cohort]
    enriched["experimentRuns"] = build_offline_experiment_runs(
        cohort_id=cohort["cohortId"],
        harness_blocked=harness_blocked,
    )
    enriched["evaluationVerdict"] = derive_evaluation_verdict(enriched["experimentRuns"])
    enriched["summary"] = summarize_evaluation_document(enriched)
    enriched["authorizedSimulationOnly"] = True

    return enriched


def build_adversarial_evaluation_harness_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    authorization_envelope: dict,
    verification_harness_document_id: str | None = None,
    evaluation_document_id: str | None = None,
    warnings: list[str] | None = None,
    harness_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-035 adversarial evaluation harness document."""
    if not isinstance(authorization_envelope, dict):
        raise ValueError("Authorization envelope is required")

    warnings = warnings or []
    document_id = evaluation_document_id or str(
        uuid.uuid5(_EVAL_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "evaluationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "authorizationEnvelope": authorization_envelope,
        "experimentCohorts": [],
        "experimentRuns": [],
        "evaluationVerdict": {
            "verdict": "blocked",
            "rationale": "pending evaluation",
        },
        "summary": {
            "cohortCount": 0,
            "runCount": 0,
            "completedRunCount": 0,
            "blockedRunCount": 0,
            "defenseWinCount": 0,
        },
        "authorizedSimulationOnly": True,
        "warnings": warnings,
    }

    if verification_harness_document_id:
        document["verificationHarnessDocumentId"] = verification_harness_document_id

    return enrich_adversarial_evaluation(document, harness_document=harness_document)


def build_sample_offline_fixture_adversarial_evaluation(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture evaluation tied to FND-034 harness sample (gate blocked)."""
    harness_mod = _load_harness_module()
    harness_document = harness_mod.build_sample_offline_fixture_verification_harness(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_adversarial_evaluation"]

    if harness_document.get("releaseGateVerdict", {}).get("verdict") != "blocked":
        warnings.append("unexpected_harness_gate_ready_in_fixture")

    authorization = {
        "authorizationId": "auth:owner-pilot-adversarial-2026-12",
        "authorizedScope": "simulated_attack_vs_defense:tenant_pilot",
        "validFrom": "2026-12-11T00:00:00Z",
        "validUntil": "2026-12-18T00:00:00Z",
        "ownerAttestationRef": "attestation:offline-fixture-only",
    }

    return build_adversarial_evaluation_harness_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        authorization_envelope=authorization,
        verification_harness_document_id=harness_document["harnessDocumentId"],
        warnings=warnings,
        harness_document=harness_document,
    )