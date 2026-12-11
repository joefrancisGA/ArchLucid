"""Reference autonomous controller state machine documents (FND-030).

Validates plan-act-verify cycle ordering, idempotency keys, and bounded
authority against FND-029 execution intents. Does not run a live controller.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_CONTROLLER_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000300030")
_ROOT = Path(__file__).resolve().parents[2]
_EXECUTOR_MODULE = _ROOT / "scripts" / "integration" / "fnd029_sandboxed_remediation_executor.py"


def _load_executor_module():
    spec = importlib.util.spec_from_file_location("fnd029_sandboxed_remediation_executor", _EXECUTOR_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_controller_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-030 document."""
    if not isinstance(document, dict):
        raise ValueError("Controller document is required")

    cycles = document.get("controllerCycles") or []
    idempotency_keys: set[str] = set()

    for cycle in cycles:
        if not isinstance(cycle, dict):
            continue

        for step in cycle.get("steps") or []:
            if isinstance(step, dict) and step.get("idempotencyKey"):
                idempotency_keys.add(step["idempotencyKey"])

    completed_count = sum(
        1 for row in cycles if isinstance(row, dict) and row.get("cycleStatus") == "completed"
    )
    paused_count = sum(1 for row in cycles if isinstance(row, dict) and row.get("cycleStatus") == "paused")
    failed_count = sum(1 for row in cycles if isinstance(row, dict) and row.get("cycleStatus") == "failed")
    active_count = sum(
        1 for row in cycles if isinstance(row, dict) and row.get("cycleStatus") == "in_progress"
    )

    return {
        "cycleCount": len(cycles),
        "completedCycleCount": completed_count,
        "pausedCycleCount": paused_count,
        "failedCycleCount": failed_count,
        "activeConcurrentCycles": active_count,
        "idempotencyKeyCount": len(idempotency_keys),
    }


def _expected_phase_order(steps: list[dict]) -> bool:
    """Each cycle must contain plan, act, verify in order at least once each."""
    phases = [row.get("phase") for row in steps if isinstance(row, dict)]

    if phases.count("plan") < 1 or phases.count("act") < 1 or phases.count("verify") < 1:
        return False

    first_plan = phases.index("plan")
    first_act = phases.index("act")
    first_verify = phases.index("verify")

    if not (first_plan < first_act < first_verify):
        return False

    return True


def _count_act_steps(steps: list[dict]) -> int:
    return sum(1 for row in steps if isinstance(row, dict) and row.get("phase") == "act")


def _intent_is_ready(intent_id: str | None, executor_document: dict | None) -> bool:
    if intent_id is None or executor_document is None:
        return True

    for row in executor_document.get("executionIntents") or []:
        if isinstance(row, dict) and row.get("intentId") == intent_id:
            return row.get("gateStatus") == "ready_for_sandbox"

    return False


def evaluate_controller_cycle(
    cycle: dict,
    *,
    authority_bounds: dict,
    executor_document: dict | None,
) -> dict:
    """Validate one controller cycle and refresh integrity metadata."""
    if not isinstance(cycle, dict):
        raise ValueError("Controller cycle is required")

    enriched = dict(cycle)
    steps = enriched.get("steps") or []
    reasons: list[str] = []

    if not _expected_phase_order(steps):
        enriched["cycleIntegrityStatus"] = "invalid_phase_order"
        enriched["integrityReasons"] = ["plan_act_verify_order_required"]
        return enriched

    act_count = _count_act_steps(steps)

    if act_count > int(authority_bounds.get("maxActsPerCycle") or 1):
        enriched["cycleIntegrityStatus"] = "authority_exceeded"
        enriched["integrityReasons"] = ["max_acts_per_cycle_exceeded"]
        return enriched

    if authority_bounds.get("requireVerifyBeforeNextAct") is True:
        in_progress_act_without_verify = False
        saw_completed_verify = False

        for step in steps:
            if not isinstance(step, dict):
                continue

            if step.get("phase") == "verify" and step.get("stepStatus") == "completed":
                saw_completed_verify = True

            if step.get("phase") == "act" and step.get("stepStatus") == "in_progress" and not saw_completed_verify:
                prior_plan_completed = any(
                    row.get("phase") == "plan" and row.get("stepStatus") == "completed"
                    for row in steps
                    if isinstance(row, dict)
                )

                if not prior_plan_completed:
                    in_progress_act_without_verify = True

        if in_progress_act_without_verify:
            reasons.append("verify_required_before_act")

    for step in steps:
        if not isinstance(step, dict):
            continue

        if step.get("phase") != "act":
            continue

        if step.get("stepStatus") not in ("in_progress", "completed"):
            continue

        intent_id = step.get("linkedIntentId")

        if intent_id and not _intent_is_ready(intent_id, executor_document):
            enriched["cycleIntegrityStatus"] = "blocked_executor_intent"
            enriched["integrityReasons"] = ["execution_intent_not_ready:%s" % intent_id]
            return enriched

    if reasons:
        enriched["cycleIntegrityStatus"] = "invalid_phase_order"
        enriched["integrityReasons"] = reasons
        return enriched

    enriched["cycleIntegrityStatus"] = "valid"
    enriched["integrityReasons"] = []
    return enriched


def enrich_controller_cycles(document: dict, *, executor_document: dict | None = None) -> dict:
    """Evaluate all cycles and refresh summary."""
    if not isinstance(document, dict):
        raise ValueError("Controller document is required")

    enriched = dict(document)
    authority_bounds = enriched.get("authorityBounds") or {}
    enriched["controllerCycles"] = [
        evaluate_controller_cycle(row, authority_bounds=authority_bounds, executor_document=executor_document)
        for row in enriched.get("controllerCycles") or []
    ]
    enriched["summary"] = summarize_controller_document(enriched)
    enriched["resumable"] = True
    enriched["simulationOnly"] = True

    active_cycles = enriched["summary"]["activeConcurrentCycles"]
    max_concurrent = int(authority_bounds.get("maxConcurrentCycles") or 1)

    if active_cycles > max_concurrent:
        warnings = list(enriched.get("warnings") or [])
        warnings.append("concurrent_cycle_cap_exceeded_in_document")
        enriched["warnings"] = warnings

    return enriched


def build_autonomous_controller_state_machine_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    authority_bounds: dict,
    controller_cycles: list[dict],
    executor_document_id: str | None = None,
    remediation_plan_document_id: str | None = None,
    controller_document_id: str | None = None,
    resume_token: str | None = None,
    executor_document: dict | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-030 autonomous controller state machine document."""
    if not controller_cycles:
        raise ValueError("At least one controller cycle is required")

    warnings = warnings or []
    document_id = controller_document_id or str(
        uuid.uuid5(_CONTROLLER_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "controllerDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "authorityBounds": authority_bounds,
        "controllerCycles": controller_cycles,
        "resumable": True,
        "simulationOnly": True,
        "warnings": warnings,
    }

    if resume_token:
        document["resumeToken"] = resume_token

    if executor_document_id:
        document["executorDocumentId"] = executor_document_id

    if remediation_plan_document_id:
        document["remediationPlanDocumentId"] = remediation_plan_document_id

    return enrich_controller_cycles(document, executor_document=executor_document)


def build_sample_offline_fixture_controller(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T10:00:00Z",
) -> dict:
    """Offline fixture controller aligned with FND-029 sample executor intents."""
    executor_mod = _load_executor_module()
    executor_document = executor_mod.build_sample_offline_fixture_executor(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )

    return build_autonomous_controller_state_machine_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        executor_document_id=executor_document["executorDocumentId"],
        resume_token="resume:cycle:paused-act",
        executor_document=executor_document,
        authority_bounds={
            "autonomyTier": "stage_only",
            "maxActsPerCycle": 1,
            "maxConcurrentCycles": 1,
            "requireVerifyBeforeNextAct": True,
        },
        controller_cycles=[
            {
                "cycleId": "cycle:completed-first-intent",
                "cycleStatus": "completed",
                "currentPhase": "none",
                "cycleIntegrityStatus": "valid",
                "steps": [
                    {
                        "stepId": "cycle1:plan",
                        "phase": "plan",
                        "idempotencyKey": "idem:cycle1:plan",
                        "stepStatus": "completed",
                        "linkedPlanStepId": "step:disable-public-blob",
                        "completedAt": "2026-12-11T09:05:00Z",
                    },
                    {
                        "stepId": "cycle1:act",
                        "phase": "act",
                        "idempotencyKey": "idem:cycle1:act",
                        "stepStatus": "completed",
                        "linkedIntentId": "intent:ready-public-access-off",
                        "completedAt": "2026-12-11T09:10:00Z",
                    },
                    {
                        "stepId": "cycle1:verify",
                        "phase": "verify",
                        "idempotencyKey": "idem:cycle1:verify",
                        "stepStatus": "completed",
                        "completedAt": "2026-12-11T09:15:00Z",
                    },
                ],
            },
            {
                "cycleId": "cycle:paused-second-intent",
                "cycleStatus": "paused",
                "currentPhase": "act",
                "cycleIntegrityStatus": "valid",
                "steps": [
                    {
                        "stepId": "cycle2:plan",
                        "phase": "plan",
                        "idempotencyKey": "idem:cycle2:plan",
                        "stepStatus": "completed",
                        "linkedPlanStepId": "step:bind-private-endpoint",
                        "completedAt": "2026-12-11T09:20:00Z",
                    },
                    {
                        "stepId": "cycle2:act",
                        "phase": "act",
                        "idempotencyKey": "idem:cycle2:act",
                        "stepStatus": "in_progress",
                        "linkedIntentId": "intent:blocked-binding",
                    },
                    {
                        "stepId": "cycle2:verify",
                        "phase": "verify",
                        "idempotencyKey": "idem:cycle2:verify",
                        "stepStatus": "pending",
                    },
                ],
            },
            {
                "cycleId": "cycle:invalid-extra-act",
                "cycleStatus": "failed",
                "currentPhase": "act",
                "cycleIntegrityStatus": "authority_exceeded",
                "steps": [
                    {
                        "stepId": "cycle3:plan",
                        "phase": "plan",
                        "idempotencyKey": "idem:cycle3:plan",
                        "stepStatus": "completed",
                    },
                    {
                        "stepId": "cycle3:act-a",
                        "phase": "act",
                        "idempotencyKey": "idem:cycle3:act-a",
                        "stepStatus": "completed",
                    },
                    {
                        "stepId": "cycle3:act-b",
                        "phase": "act",
                        "idempotencyKey": "idem:cycle3:act-b",
                        "stepStatus": "pending",
                    },
                    {
                        "stepId": "cycle3:verify",
                        "phase": "verify",
                        "idempotencyKey": "idem:cycle3:verify",
                        "stepStatus": "pending",
                    },
                ],
            },
        ],
        warnings=["offline_fixture_controller_only"],
    )