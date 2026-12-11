"""Reference attack-path representation over an FND-016 topology ontology graph.

Validates explicit hop chains and provides an optional bounded breadth-first
reference search. This is not a production reachability engine.
"""
from __future__ import annotations

import uuid
from collections import deque

_DEFAULT_TRAVERSAL_EDGE_KINDS = (
    "trust",
    "connectivity",
    "depends_on",
    "uses_identity",
    "data_flow",
    "hosts",
)
_ATTACK_PATH_NAMESPACE = uuid.UUID("d6a0e1b4-8c03-4020-9f20-000000200020")


def _require_ontology_graph(graph: dict) -> None:
    if not isinstance(graph, dict):
        raise ValueError("Topology ontology graph is required")

    for field in (
        "tenantId",
        "workspaceId",
        "projectId",
        "graphDocumentId",
        "nodes",
        "edges",
    ):
        if field not in graph:
            raise ValueError("Missing ontology graph field: " + field)

    if graph.get("schemaVersion") != "1.0.0":
        raise ValueError("Unsupported ontology graph schemaVersion")


def _node_ids(graph: dict) -> set[str]:
    return {node["nodeId"] for node in graph["nodes"] if isinstance(node, dict) and node.get("nodeId")}


def _edge_index(graph: dict) -> dict[tuple[str, str, str], dict]:
    indexed: dict[tuple[str, str, str], dict] = {}

    for edge in graph["edges"]:
        if not isinstance(edge, dict):
            raise ValueError("Invalid ontology edge")

        key = (edge.get("fromNodeId"), edge.get("toNodeId"), edge.get("edgeKind"))

        if not all(key):
            raise ValueError("Invalid ontology edge endpoints")

        indexed[key] = edge

    return indexed


def _confidence_from_provenance(edge: dict) -> str:
    provenance = edge.get("provenance") if isinstance(edge.get("provenance"), dict) else {}
    source = provenance.get("source")
    freshness = provenance.get("freshnessStatus")

    if source == "observed" and freshness == "current":
        return "high"

    if source in ("observed", "declared"):
        return "medium"

    if source == "inferred":
        return "low"

    return "unknown"


def _rollup_confidence(levels: list[str]) -> str:
    if not levels:
        return "unknown"

    ordering = {"unknown": 0, "low": 1, "medium": 2, "high": 3}
    weakest = min(levels, key=lambda level: ordering.get(level, 0))

    return weakest


def build_attack_path_representation_from_hops(
    graph: dict,
    hops: list[dict],
    *,
    evaluated_at: str,
    attack_path_id: str | None = None,
) -> dict:
    """Validate hop sequence against the graph and emit an FND-020 document."""
    _require_ontology_graph(graph)

    if not hops:
        raise ValueError("At least one hop is required")

    nodes = _node_ids(graph)
    edges = _edge_index(graph)
    hop_confidence: list[str] = []
    normalized_hops: list[dict] = []

    for index, hop in enumerate(hops):
        for field in ("fromNodeId", "toNodeId", "edgeKind"):
            if not hop.get(field):
                raise ValueError("Hop missing field: " + field)

        if hop["fromNodeId"] not in nodes or hop["toNodeId"] not in nodes:
            raise ValueError("Hop references unknown node")

        edge = edges.get((hop["fromNodeId"], hop["toNodeId"], hop["edgeKind"]))

        if edge is None:
            raise ValueError("Hop does not match an ontology edge")

        confidence = hop.get("confidence") or _confidence_from_provenance(edge)
        evidence_refs = list(hop.get("evidenceRefs") or edge.get("provenance", {}).get("evidenceRefs") or [])
        hop_confidence.append(confidence)

        normalized_hops.append(
            {
                "hopIndex": index,
                "fromNodeId": hop["fromNodeId"],
                "toNodeId": hop["toNodeId"],
                "edgeKind": hop["edgeKind"],
                **({"edgeId": edge["edgeId"]} if edge.get("edgeId") else {}),
                "confidence": confidence,
                "evidenceRefs": evidence_refs,
            }
        )

    entry_node_id = normalized_hops[0]["fromNodeId"]
    target_node_id = normalized_hops[-1]["toNodeId"]

    for previous, current in zip(normalized_hops, normalized_hops[1:]):
        if previous["toNodeId"] != current["fromNodeId"]:
            raise ValueError("Hop chain is not contiguous")

    path_id = attack_path_id or str(
        uuid.uuid5(_ATTACK_PATH_NAMESPACE, "%s:%s:%s" % (graph["graphDocumentId"], entry_node_id, target_node_id))
    )

    return {
        "schemaVersion": "1.0.0",
        "tenantId": graph["tenantId"],
        "workspaceId": graph["workspaceId"],
        "projectId": graph["projectId"],
        "attackPathId": path_id,
        "graphDocumentId": graph["graphDocumentId"],
        "evaluatedAt": evaluated_at,
        "entryNodeId": entry_node_id,
        "targetNodeId": target_node_id,
        "pathFeasibility": "feasible",
        "overallConfidence": _rollup_confidence(hop_confidence),
        "hops": normalized_hops,
        "readOnly": True,
        "warnings": [],
    }


def find_reference_attack_path_representation(
    graph: dict,
    *,
    entry_node_id: str,
    target_node_id: str,
    evaluated_at: str,
    max_hops: int = 16,
    traversal_edge_kinds: tuple[str, ...] = _DEFAULT_TRAVERSAL_EDGE_KINDS,
) -> dict:
    """Bounded BFS reference path finder; returns infeasible when no path exists."""
    _require_ontology_graph(graph)
    nodes = _node_ids(graph)

    if entry_node_id not in nodes or target_node_id not in nodes:
        raise ValueError("Entry or target node is not in the graph")

    if entry_node_id == target_node_id:
        return {
            "schemaVersion": "1.0.0",
            "tenantId": graph["tenantId"],
            "workspaceId": graph["workspaceId"],
            "projectId": graph["projectId"],
            "attackPathId": str(uuid.uuid5(_ATTACK_PATH_NAMESPACE, "%s:%s:%s:empty" % (
                graph["graphDocumentId"],
                entry_node_id,
                target_node_id,
            ))),
            "graphDocumentId": graph["graphDocumentId"],
            "evaluatedAt": evaluated_at,
            "entryNodeId": entry_node_id,
            "targetNodeId": target_node_id,
            "pathFeasibility": "feasible",
            "overallConfidence": "unknown",
            "hops": [],
            "readOnly": True,
            "warnings": ["entry and target are the same node"],
        }

    allowed_kinds = set(traversal_edge_kinds)
    adjacency: dict[str, list[dict]] = {node_id: [] for node_id in nodes}

    for edge in graph["edges"]:
        if edge.get("edgeKind") not in allowed_kinds:
            continue

        adjacency[edge["fromNodeId"]].append(edge)

    queue: deque[tuple[str, list[dict]]] = deque([(entry_node_id, [])])
    visited = {entry_node_id}

    while queue:
        node_id, path_edges = queue.popleft()

        if len(path_edges) > max_hops:
            continue

        if node_id == target_node_id and path_edges:
            hops = [
                {
                    "fromNodeId": edge["fromNodeId"],
                    "toNodeId": edge["toNodeId"],
                    "edgeKind": edge["edgeKind"],
                }
                for edge in path_edges
            ]
            return build_attack_path_representation_from_hops(
                graph,
                hops,
                evaluated_at=evaluated_at,
            )

        for edge in adjacency.get(node_id, []):
            next_node = edge["toNodeId"]

            if next_node in visited:
                continue

            visited.add(next_node)
            queue.append((next_node, path_edges + [edge]))

    return {
        "schemaVersion": "1.0.0",
        "tenantId": graph["tenantId"],
        "workspaceId": graph["workspaceId"],
        "projectId": graph["projectId"],
        "attackPathId": str(uuid.uuid5(_ATTACK_PATH_NAMESPACE, "%s:%s:%s:infeasible" % (
            graph["graphDocumentId"],
            entry_node_id,
            target_node_id,
        ))),
        "graphDocumentId": graph["graphDocumentId"],
        "evaluatedAt": evaluated_at,
        "entryNodeId": entry_node_id,
        "targetNodeId": target_node_id,
        "pathFeasibility": "infeasible",
        "overallConfidence": "unknown",
        "hops": [],
        "readOnly": True,
        "warnings": ["no path within hop budget using allowed edge kinds"],
    }