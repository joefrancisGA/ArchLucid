"""Reference remediation dependency plan documents (FND-027).

Orders proposed remediation steps with prerequisite edges, surfaces mutex conflicts,
and computes summary ordering. Does not execute remediation or mutate production state.
"""
from __future__ import annotations

import uuid
from collections import deque

_PLAN_NAMESPACE = uuid.UUID("e4f5a6b7-c8d9-4012-8027-000000270027")


def summarize_remediation_dependency_plan(document: dict) -> dict:
    """Recompute summary counters and ordering for an in-memory FND-027 document."""
    if not isinstance(document, dict):
        raise ValueError("Remediation plan document is required")

    steps = document.get("remediationSteps") or []
    dependencies = document.get("dependencies") or []
    step_ids = [row["stepId"] for row in steps if isinstance(row, dict) and row.get("stepId")]
    ordered_step_ids = compute_topological_order(step_ids, dependencies)
    critical_path = compute_critical_path_step_ids(steps, dependencies)

    return {
        "stepCount": len(steps),
        "dependencyCount": len(dependencies),
        "conflictCount": len(document.get("conflicts") or []),
        "constraintCount": len(document.get("constraints") or []),
        "orderedStepIds": ordered_step_ids,
        "criticalPathStepIds": critical_path,
    }


def compute_topological_order(step_ids: list[str], dependencies: list[dict]) -> list[str]:
    """Return a prerequisite-respecting order; raise on prerequisite cycles."""
    prerequisite_edges = _prerequisite_edges(step_ids, dependencies)
    incoming_count = {step_id: 0 for step_id in step_ids}
    outgoing: dict[str, list[str]] = {step_id: [] for step_id in step_ids}

    for from_step_id, to_step_id in prerequisite_edges:
        outgoing[from_step_id].append(to_step_id)
        incoming_count[to_step_id] += 1

    queue = deque(sorted(step_id for step_id, count in incoming_count.items() if count == 0))
    ordered: list[str] = []

    while queue:
        current = queue.popleft()
        ordered.append(current)

        for next_step_id in sorted(outgoing[current]):
            incoming_count[next_step_id] -= 1

            if incoming_count[next_step_id] == 0:
                queue.append(next_step_id)

    if len(ordered) != len(step_ids):
        raise ValueError("Prerequisite dependency cycle detected")

    return ordered


def compute_critical_path_step_ids(steps: list[dict], dependencies: list[dict]) -> list[str]:
    """Approximate critical path as longest prerequisite chain by declared effort."""
    step_ids = [row["stepId"] for row in steps if isinstance(row, dict) and row.get("stepId")]
    effort_by_id = {
        row["stepId"]: int(row.get("estimatedEffortMinutes") or 0)
        for row in steps
        if isinstance(row, dict) and row.get("stepId")
    }
    prerequisite_edges = _prerequisite_edges(step_ids, dependencies)
    predecessors: dict[str, list[str]] = {step_id: [] for step_id in step_ids}

    for from_step_id, to_step_id in prerequisite_edges:
        predecessors[to_step_id].append(from_step_id)

    best_distance = {step_id: effort_by_id.get(step_id, 0) for step_id in step_ids}
    best_prev = {step_id: None for step_id in step_ids}

    for _ in range(len(step_ids)):
        changed = False

        for to_step_id in step_ids:
            for from_step_id in predecessors[to_step_id]:
                candidate = best_distance[from_step_id] + effort_by_id.get(to_step_id, 0)

                if candidate > best_distance[to_step_id]:
                    best_distance[to_step_id] = candidate
                    best_prev[to_step_id] = from_step_id
                    changed = True

        if not changed:
            break

    end_step_id = max(step_ids, key=lambda step_id: best_distance.get(step_id, 0))
    path: list[str] = []
    cursor = end_step_id

    while cursor is not None:
        path.append(cursor)
        cursor = best_prev[cursor]

    path.reverse()

    return path


def detect_mutex_conflicts(step_ids: list[str], dependencies: list[dict]) -> list[dict]:
    """Build conflict rows for mutex dependencies between steps."""
    conflicts: list[dict] = []
    seen_pairs: set[tuple[str, str]] = set()

    for dependency in dependencies:
        if not isinstance(dependency, dict):
            continue

        if dependency.get("dependencyKind") != "mutex":
            continue

        from_step_id = dependency.get("fromStepId")
        to_step_id = dependency.get("toStepId")

        if not from_step_id or not to_step_id:
            continue

        pair = tuple(sorted((from_step_id, to_step_id)))

        if pair in seen_pairs:
            continue

        seen_pairs.add(pair)
        conflicts.append(
            {
                "conflictId": "conflict:%s:%s" % pair,
                "stepIds": list(pair),
                "conflictKind": "mutex_dependency",
                "resolutionHint": "Schedule mutex steps in separate maintenance windows or serialize manually.",
            }
        )

    return conflicts


def build_remediation_dependency_plan_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    remediation_steps: list[dict],
    dependencies: list[dict] | None = None,
    constraints: list[dict] | None = None,
    conflicts: list[dict] | None = None,
    graph_document_id: str | None = None,
    remediation_plan_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-027 remediation dependency plan exchange document."""
    if not remediation_steps:
        raise ValueError("At least one remediation step is required")

    dependencies = dependencies or []
    constraints = constraints or []
    warnings = warnings or []
    step_ids = [row["stepId"] for row in remediation_steps if isinstance(row, dict) and row.get("stepId")]
    _validate_dependencies(step_ids, dependencies)
    auto_conflicts = detect_mutex_conflicts(step_ids, dependencies)
    conflicts = conflicts if conflicts is not None else auto_conflicts
    document_id = remediation_plan_document_id or str(
        uuid.uuid5(_PLAN_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "remediationPlanDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "remediationSteps": remediation_steps,
        "dependencies": dependencies,
        "conflicts": conflicts,
        "constraints": constraints,
        "readOnly": True,
        "warnings": warnings,
    }

    if graph_document_id:
        document["graphDocumentId"] = graph_document_id

    document["summary"] = summarize_remediation_dependency_plan(document)

    return document


def build_sample_offline_fixture_remediation_plan(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T07:00:00Z",
) -> dict:
    """Fixture remediation plan for declared-graph offline planning."""
    return build_remediation_dependency_plan_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        graph_document_id=declared_topology_graph["graphDocumentId"],
        evaluated_at=evaluated_at,
        remediation_steps=[
            {
                "stepId": "step:disable-public-blob",
                "title": "Disable anonymous blob access",
                "actionKind": "configuration_change",
                "targetRef": "node:storage:declared",
                "priority": "critical",
                "estimatedEffortMinutes": 30,
            },
            {
                "stepId": "step:bind-private-endpoint",
                "title": "Require private endpoint for storage",
                "actionKind": "network_restriction",
                "targetRef": "node:storage:declared",
                "priority": "high",
                "estimatedEffortMinutes": 120,
            },
            {
                "stepId": "step:verify-policy-binding",
                "title": "Bind storage encryption policy",
                "actionKind": "policy_binding",
                "targetRef": "node:storage:declared",
                "priority": "medium",
                "estimatedEffortMinutes": 45,
            },
        ],
        dependencies=[
            {
                "dependencyId": "dep:public-before-private",
                "fromStepId": "step:disable-public-blob",
                "toStepId": "step:bind-private-endpoint",
                "dependencyKind": "prerequisite",
            },
            {
                "dependencyId": "dep:private-before-policy",
                "fromStepId": "step:bind-private-endpoint",
                "toStepId": "step:verify-policy-binding",
                "dependencyKind": "prerequisite",
            },
            {
                "dependencyId": "dep:mutex-maintenance",
                "fromStepId": "step:disable-public-blob",
                "toStepId": "step:bind-private-endpoint",
                "dependencyKind": "mutex",
            },
        ],
        constraints=[
            {
                "constraintId": "constraint:approval",
                "constraintKind": "approval_required",
                "description": "Operator approval required before network restriction changes.",
            }
        ],
        warnings=["offline_fixture_plan_only"],
    )


def _prerequisite_edges(step_ids: list[str], dependencies: list[dict]) -> list[tuple[str, str]]:
    edges: list[tuple[str, str]] = []

    for dependency in dependencies:
        if not isinstance(dependency, dict):
            continue

        kind = dependency.get("dependencyKind")

        if kind not in ("prerequisite", "ordering"):
            continue

        from_step_id = dependency.get("fromStepId")
        to_step_id = dependency.get("toStepId")

        if from_step_id in step_ids and to_step_id in step_ids:
            edges.append((from_step_id, to_step_id))

    return edges


def _validate_dependencies(step_ids: list[str], dependencies: list[dict]) -> None:
    step_id_set = set(step_ids)

    for dependency in dependencies:
        if not isinstance(dependency, dict):
            raise ValueError("Dependency row is required")

        from_step_id = dependency.get("fromStepId")
        to_step_id = dependency.get("toStepId")

        if from_step_id not in step_id_set or to_step_id not in step_id_set:
            raise ValueError("Dependency references unknown stepId")

        if from_step_id == to_step_id:
            raise ValueError("Self-dependencies are not allowed")