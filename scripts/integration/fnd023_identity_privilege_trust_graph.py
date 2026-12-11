"""Reference identity privilege and trust graph helpers (FND-023).

Builds read-only exchange documents over FND-016 topology graphs. Not a live
Entra or IAM authorization engine.
"""
from __future__ import annotations

import uuid
from collections import deque

_IDENTITY_TRUST_NAMESPACE = uuid.UUID("a9d3f4e7-0f26-4023-c042-000000230023")


def _default_provenance() -> dict:
    return {
        "source": "declared",
        "freshnessStatus": "unknown",
        "evidenceRefs": ["evidence:fnd023:reference"],
    }


def _require_topology_graph(graph: dict) -> None:
    if not isinstance(graph, dict):
        raise ValueError("Topology ontology graph is required")

    for field in ("tenantId", "workspaceId", "projectId", "graphDocumentId", "nodes"):
        if field not in graph:
            raise ValueError("Missing ontology graph field: " + field)


def _node_ids(graph: dict) -> set[str]:
    return {node["nodeId"] for node in graph.get("nodes") or [] if isinstance(node, dict) and node.get("nodeId")}


def _principal_ids(principals: list[dict]) -> set[str]:
    return {
        principal["principalId"]
        for principal in principals
        if isinstance(principal, dict) and principal.get("principalId")
    }


def summarize_identity_trust_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-023 document."""
    principals = document.get("principals") or []
    grants = document.get("privilegeGrants") or []
    delegations = document.get("delegations") or []
    boundaries = document.get("trustBoundaries") or []
    assessments = document.get("lateralMovementAssessments") or []
    principal_ids = _principal_ids(principals)
    orphan_principal_refs: set[str] = set()

    for grant in grants:
        if grant.get("principalId") not in principal_ids:
            orphan_principal_refs.add(grant.get("principalId"))

    for delegation in delegations:
        for ref in (delegation.get("delegatorPrincipalId"), delegation.get("delegatePrincipalId")):
            if ref and ref not in principal_ids:
                orphan_principal_refs.add(ref)

    for assessment in assessments:
        if assessment.get("originPrincipalId") not in principal_ids:
            orphan_principal_refs.add(assessment.get("originPrincipalId"))

        for ref in assessment.get("reachablePrincipalIds") or []:
            if ref not in principal_ids:
                orphan_principal_refs.add(ref)

    high_exposure = sum(
        1
        for row in assessments
        if isinstance(row, dict) and row.get("exposureLevel") in ("high", "critical")
    )

    return {
        "principalCount": len(principals),
        "grantCount": len(grants),
        "delegationCount": len(delegations),
        "boundaryCount": len(boundaries),
        "highExposureAssessmentCount": high_exposure,
        "unresolvedPrincipalRefs": sorted(orphan_principal_refs),
        "unresolvedTopologyNodeRefs": list(document.get("summary", {}).get("unresolvedTopologyNodeRefs") or []),
    }


def build_identity_privilege_trust_graph_document(
    topology_graph: dict,
    *,
    evaluated_at: str,
    principals: list[dict],
    privilege_grants: list[dict] | None = None,
    delegations: list[dict] | None = None,
    trust_boundaries: list[dict] | None = None,
    lateral_movement_assessments: list[dict] | None = None,
    identity_trust_graph_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-023 document tied to an FND-016 graph."""
    _require_topology_graph(topology_graph)

    if not principals:
        raise ValueError("At least one principal is required")

    privilege_grants = privilege_grants or []
    delegations = delegations or []
    trust_boundaries = trust_boundaries or []
    lateral_movement_assessments = lateral_movement_assessments or []
    warnings = warnings or []
    document_id = identity_trust_graph_document_id or str(
        uuid.uuid5(
            _IDENTITY_TRUST_NAMESPACE,
            "%s:%s" % (topology_graph["graphDocumentId"], evaluated_at),
        )
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": topology_graph["tenantId"],
        "workspaceId": topology_graph["workspaceId"],
        "projectId": topology_graph["projectId"],
        "identityTrustGraphDocumentId": document_id,
        "graphDocumentId": topology_graph["graphDocumentId"],
        "evaluatedAt": evaluated_at,
        "principals": principals,
        "privilegeGrants": privilege_grants,
        "delegations": delegations,
        "trustBoundaries": trust_boundaries,
        "lateralMovementAssessments": lateral_movement_assessments,
        "readOnly": True,
        "warnings": warnings,
    }
    document["summary"] = summarize_identity_trust_document(document)

    return enrich_summary_against_topology(document, topology_graph)


def enrich_summary_against_topology(document: dict, topology_graph: dict) -> dict:
    """Return a copy listing topology node references not present on the graph."""
    nodes = _node_ids(topology_graph)
    unresolved: set[str] = set()
    refs: list[str] = []

    for principal in document.get("principals") or []:
        refs.append(principal.get("topologyNodeId"))

    for grant in document.get("privilegeGrants") or []:
        refs.append(grant.get("topologyNodeId"))

    for boundary in document.get("trustBoundaries") or []:
        refs.extend(boundary.get("memberNodeIds") or [])

    for ref in refs:
        if ref and ref not in nodes:
            unresolved.add(ref)

    updated = dict(document)
    summary = summarize_identity_trust_document(updated)
    summary["unresolvedTopologyNodeRefs"] = sorted(unresolved)
    updated["summary"] = summary

    if unresolved:
        merged_warnings = list(updated.get("warnings") or [])
        merged_warnings.append("unresolved topology node references")
        updated["warnings"] = sorted(set(merged_warnings))

    return updated


def compute_reference_lateral_movement_assessment(
    *,
    origin_principal_id: str,
    delegations: list[dict],
    principal_ids: set[str],
    max_hops: int = 8,
) -> dict:
    """Follow delegation edges to enumerate reachable principals."""
    if origin_principal_id not in principal_ids:
        raise ValueError("Origin principal is not in the graph")

    adjacency: dict[str, list[str]] = {principal_id: [] for principal_id in principal_ids}

    for edge in delegations:
        if not isinstance(edge, dict):
            continue

        delegator = edge.get("delegatorPrincipalId")
        delegate = edge.get("delegatePrincipalId")

        if delegator in adjacency and delegate in principal_ids:
            adjacency[delegator].append(delegate)

    queue: deque[tuple[str, list[str]]] = deque([(origin_principal_id, [])])
    visited = {origin_principal_id}
    reachable: list[str] = []
    crossed_boundaries: set[str] = set()

    while queue:
        principal_id, path = queue.popleft()

        if len(path) >= max_hops:
            continue

        for next_principal in adjacency.get(principal_id, []):
            if next_principal in visited:
                continue

            visited.add(next_principal)
            reachable.append(next_principal)
            edge = next(
                (
                    delegation
                    for delegation in delegations
                    if delegation.get("delegatorPrincipalId") == principal_id
                    and delegation.get("delegatePrincipalId") == next_principal
                ),
                {},
            )

            if edge.get("trustBoundaryId"):
                crossed_boundaries.add(edge["trustBoundaryId"])

            queue.append((next_principal, path + [next_principal]))

    exposure_level = "unknown"

    if len(reachable) >= 3 or crossed_boundaries:
        exposure_level = "high"
    elif len(reachable) >= 1:
        exposure_level = "medium"
    else:
        exposure_level = "low"

    return {
        "assessmentId": "lateral:%s" % origin_principal_id,
        "originPrincipalId": origin_principal_id,
        "exposureLevel": exposure_level,
        "reachablePrincipalIds": reachable,
        "crossedBoundaryIds": sorted(crossed_boundaries),
        "provenance": _default_provenance(),
    }


def build_sample_declared_graph_identity_trust_document(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T03:00:00Z",
) -> dict:
    """Fixture-oriented builder for declared FND-016 reconciliation samples."""
    provenance = _default_provenance()
    checkout_node = "node:app:checkout"
    orders_node = "node:data:orders-declared"
    workload_principal = "principal:workload:checkout"
    operator_principal = "principal:user:operator"
    pipeline_principal = "principal:sp:pipeline"
    boundary_id = "boundary:checkout-tier"

    principals = [
        {
            "principalId": workload_principal,
            "principalKind": "workload",
            "displayName": "checkout-app-workload",
            "topologyNodeId": checkout_node,
            "ownerRef": "owner:platform-team",
            "provenance": provenance,
        },
        {
            "principalId": operator_principal,
            "principalKind": "user",
            "displayName": "break-glass-operator",
            "ownerRef": "owner:identity-team",
            "provenance": provenance,
        },
        {
            "principalId": pipeline_principal,
            "principalKind": "service_principal",
            "displayName": "release-pipeline",
            "ownerRef": "owner:platform-team",
            "provenance": provenance,
        },
    ]
    trust_boundaries = [
        {
            "boundaryId": boundary_id,
            "displayName": "Checkout application tier",
            "memberNodeIds": [checkout_node],
            "provenance": provenance,
        }
    ]
    delegations = [
        {
            "delegationId": "delegation:operator-to-workload",
            "delegatorPrincipalId": operator_principal,
            "delegatePrincipalId": workload_principal,
            "crossesTrustBoundary": False,
            "provenance": provenance,
        },
        {
            "delegationId": "delegation:pipeline-to-operator",
            "delegatorPrincipalId": pipeline_principal,
            "delegatePrincipalId": operator_principal,
            "crossesTrustBoundary": True,
            "trustBoundaryId": boundary_id,
            "provenance": provenance,
        },
    ]
    grants = [
        {
            "grantId": "grant:workload-orders-reader",
            "principalId": workload_principal,
            "privilegeKind": "reader",
            "scopeRef": "scope:sql:orders",
            "topologyNodeId": orders_node,
            "confidence": "medium",
            "provenance": provenance,
        }
    ]
    principal_ids = _principal_ids(principals)
    assessment = compute_reference_lateral_movement_assessment(
        origin_principal_id=pipeline_principal,
        delegations=delegations,
        principal_ids=principal_ids,
        max_hops=4,
    )

    return build_identity_privilege_trust_graph_document(
        declared_topology_graph,
        evaluated_at=evaluated_at,
        principals=principals,
        privilege_grants=grants,
        delegations=delegations,
        trust_boundaries=trust_boundaries,
        lateral_movement_assessments=[assessment],
    )