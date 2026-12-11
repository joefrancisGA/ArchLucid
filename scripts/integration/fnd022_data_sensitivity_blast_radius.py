"""Reference data sensitivity and blast-radius modeling (FND-022).

Builds read-only exchange documents from FND-016 topology graphs with optional
bounded downstream dependency traversal. Not a production risk scoring engine.
"""
from __future__ import annotations

import uuid
from collections import deque

_BLAST_RADIUS_NAMESPACE = uuid.UUID("f8c2e3d6-9e15-4022-bf31-000000220022")
_DEFAULT_TRAVERSAL_EDGE_KINDS = ("depends_on", "data_flow")
_TIER_ORDER = {
    "unknown": 0,
    "public": 1,
    "internal": 2,
    "confidential": 3,
    "restricted": 4,
}


def _default_provenance() -> dict:
    return {
        "source": "declared",
        "freshnessStatus": "unknown",
        "evidenceRefs": ["evidence:fnd022:reference"],
    }


def _require_topology_graph(graph: dict) -> None:
    if not isinstance(graph, dict):
        raise ValueError("Topology ontology graph is required")

    for field in ("tenantId", "workspaceId", "projectId", "graphDocumentId", "nodes", "edges"):
        if field not in graph:
            raise ValueError("Missing ontology graph field: " + field)


def _node_ids(graph: dict) -> set[str]:
    return {node["nodeId"] for node in graph["nodes"] if isinstance(node, dict) and node.get("nodeId")}


def _impact_level_from_counts(impacted: int, safety_critical: int) -> str:
    if safety_critical > 0 and impacted >= 2:
        return "critical"

    if safety_critical > 0 or impacted >= 3:
        return "high"

    if impacted >= 2:
        return "medium"

    if impacted >= 1:
        return "low"

    return "unknown"


def summarize_blast_radius_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-022 document."""
    classifications = document.get("dataClassifications") or []
    flows = document.get("dataFlows") or []
    assessments = document.get("blastRadiusAssessments") or []
    safety_critical_node_count = sum(
        1 for row in classifications if isinstance(row, dict) and row.get("safetyCritical") is True
    )
    high_or_critical = sum(
        1
        for row in assessments
        if isinstance(row, dict) and row.get("impactLevel") in ("high", "critical")
    )

    return {
        "classificationCount": len(classifications),
        "dataFlowCount": len(flows),
        "assessmentCount": len(assessments),
        "safetyCriticalNodeCount": safety_critical_node_count,
        "highOrCriticalImpactCount": high_or_critical,
        "unresolvedNodeRefs": list(document.get("summary", {}).get("unresolvedNodeRefs") or []),
    }


def build_data_sensitivity_blast_radius_document(
    topology_graph: dict,
    *,
    evaluated_at: str,
    data_classifications: list[dict],
    data_flows: list[dict] | None = None,
    blast_radius_assessments: list[dict] | None = None,
    blast_radius_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-022 document tied to an FND-016 graph."""
    _require_topology_graph(topology_graph)

    if not data_classifications:
        raise ValueError("At least one data classification is required")

    data_flows = data_flows or []
    blast_radius_assessments = blast_radius_assessments or []
    warnings = warnings or []
    document_id = blast_radius_document_id or str(
        uuid.uuid5(
            _BLAST_RADIUS_NAMESPACE,
            "%s:%s" % (topology_graph["graphDocumentId"], evaluated_at),
        )
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": topology_graph["tenantId"],
        "workspaceId": topology_graph["workspaceId"],
        "projectId": topology_graph["projectId"],
        "blastRadiusDocumentId": document_id,
        "graphDocumentId": topology_graph["graphDocumentId"],
        "evaluatedAt": evaluated_at,
        "dataClassifications": data_classifications,
        "dataFlows": data_flows,
        "blastRadiusAssessments": blast_radius_assessments,
        "readOnly": True,
        "warnings": warnings,
    }
    document["summary"] = summarize_blast_radius_document(document)

    return enrich_summary_against_topology(document, topology_graph)


def enrich_summary_against_topology(document: dict, topology_graph: dict) -> dict:
    """Return a copy listing node references not present on the topology graph."""
    nodes = _node_ids(topology_graph)
    unresolved: set[str] = set()
    refs: list[str] = []

    for classification in document.get("dataClassifications") or []:
        refs.append(classification.get("nodeId"))

    for flow in document.get("dataFlows") or []:
        refs.append(flow.get("fromNodeId"))
        refs.append(flow.get("toNodeId"))

    for assessment in document.get("blastRadiusAssessments") or []:
        refs.append(assessment.get("originNodeId"))
        refs.extend(assessment.get("impactedNodeIds") or [])

    for ref in refs:
        if ref and ref not in nodes:
            unresolved.add(ref)

    updated = dict(document)
    summary = summarize_blast_radius_document(updated)
    summary["unresolvedNodeRefs"] = sorted(unresolved)
    updated["summary"] = summary

    if unresolved:
        merged_warnings = list(updated.get("warnings") or [])
        merged_warnings.append("unresolved topology node references")
        updated["warnings"] = sorted(set(merged_warnings))

    return updated


def extract_data_flows_from_topology(graph: dict) -> list[dict]:
    """Map ontology data_flow and depends_on edges into FND-022 flow records."""
    _require_topology_graph(graph)
    provenance = _default_provenance()
    flows: list[dict] = []

    for edge in graph.get("edges") or []:
        if not isinstance(edge, dict):
            continue

        edge_kind = edge.get("edgeKind")

        if edge_kind not in ("data_flow", "depends_on"):
            continue

        flow_id = "flow:%s:%s:%s" % (edge.get("fromNodeId"), edge.get("toNodeId"), edge_kind)
        flows.append(
            {
                "flowId": flow_id,
                "fromNodeId": edge["fromNodeId"],
                "toNodeId": edge["toNodeId"],
                "edgeKind": edge_kind,
                "sensitivityCarried": "unknown",
                "provenance": provenance,
            }
        )

    return flows


def compute_reference_blast_radius_assessment(
    topology_graph: dict,
    *,
    origin_node_id: str,
    classifications_by_node: dict[str, dict],
    max_hops: int = 8,
    traversal_edge_kinds: tuple[str, ...] = _DEFAULT_TRAVERSAL_EDGE_KINDS,
) -> dict:
    """Bounded downstream traversal from an origin node."""
    _require_topology_graph(topology_graph)
    nodes = _node_ids(topology_graph)

    if origin_node_id not in nodes:
        raise ValueError("Origin node is not in the topology graph")

    allowed_kinds = set(traversal_edge_kinds)
    adjacency: dict[str, list[str]] = {node_id: [] for node_id in nodes}

    for edge in topology_graph.get("edges") or []:
        if edge.get("edgeKind") not in allowed_kinds:
            continue

        adjacency[edge["fromNodeId"]].append(edge["toNodeId"])

    queue: deque[tuple[str, int]] = deque([(origin_node_id, 0)])
    visited = {origin_node_id}
    impacted: list[str] = []

    while queue:
        node_id, depth = queue.popleft()

        if depth >= max_hops:
            continue

        for next_node in adjacency.get(node_id, []):
            if next_node in visited:
                continue

            visited.add(next_node)
            impacted.append(next_node)
            queue.append((next_node, depth + 1))

    safety_critical_count = sum(
        1
        for node_id in impacted
        if classifications_by_node.get(node_id, {}).get("safetyCritical") is True
    )
    impact_level = _impact_level_from_counts(len(impacted), safety_critical_count)

    return {
        "assessmentId": "assess:%s" % origin_node_id,
        "originNodeId": origin_node_id,
        "impactLevel": impact_level,
        "impactedNodeIds": impacted,
        "safetyCriticalServiceCount": safety_critical_count,
        "provenance": _default_provenance(),
    }


def build_sample_declared_graph_blast_radius_document(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T02:00:00Z",
) -> dict:
    """Fixture-oriented builder for declared FND-016 reconciliation samples."""
    provenance = _default_provenance()
    checkout_node = "node:app:checkout"
    orders_node = "node:data:orders-declared"
    classifications = [
        {
            "classificationId": "class:orders-db",
            "nodeId": orders_node,
            "sensitivityTier": "confidential",
            "dataCategories": ["customer-orders", "pii"],
            "safetyCritical": True,
            "provenance": provenance,
        },
        {
            "classificationId": "class:checkout-app",
            "nodeId": checkout_node,
            "sensitivityTier": "internal",
            "dataCategories": ["application-telemetry"],
            "safetyCritical": False,
            "provenance": provenance,
        },
    ]
    classifications_by_node = {row["nodeId"]: row for row in classifications}
    flows = extract_data_flows_from_topology(declared_topology_graph)

    for flow in flows:
        if flow["toNodeId"] == orders_node:
            flow["sensitivityCarried"] = "confidential"

        if flow["fromNodeId"] == checkout_node and flow["toNodeId"] == orders_node:
            flow["sensitivityCarried"] = "confidential"

    assessment = compute_reference_blast_radius_assessment(
        declared_topology_graph,
        origin_node_id=orders_node,
        classifications_by_node=classifications_by_node,
        max_hops=4,
    )

    return build_data_sensitivity_blast_radius_document(
        declared_topology_graph,
        evaluated_at=evaluated_at,
        data_classifications=classifications,
        data_flows=flows,
        blast_radius_assessments=[assessment],
    )