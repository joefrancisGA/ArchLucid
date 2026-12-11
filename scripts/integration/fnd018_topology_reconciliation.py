"""Reference declared-vs-observed reconciliation for FND-016 topology ontology graphs.

Pure functions only. Callers must validate input documents against
``architecture.topology-graph-ontology`` before invoking this module.
"""
from __future__ import annotations

import uuid
from collections import defaultdict

_DEFAULT_NODE_CORRELATION_ORDER = ("canonicalResourceId", "nativeAnchorRef", "nodeId")
_REPORT_NAMESPACE = uuid.UUID("b4e8c9f2-8a01-4018-9f18-000000180018")


def _require_ontology_graph(graph: dict, label: str) -> None:
    if not isinstance(graph, dict):
        raise ValueError("%s graph is required" % label)

    for field in (
        "tenantId",
        "workspaceId",
        "projectId",
        "graphDocumentId",
        "capturedAt",
        "nodes",
        "edges",
    ):
        if field not in graph:
            raise ValueError("Missing %s graph field: %s" % (label, field))

    if graph.get("schemaVersion") != "1.0.0":
        raise ValueError("Unsupported %s graph schemaVersion" % label)


def _scope_triple(graph: dict) -> tuple[str, str, str]:
    return graph["tenantId"], graph["workspaceId"], graph["projectId"]


def _correlation_keys(node: dict, key_order: tuple[str, ...]) -> list[str]:
    keys: list[str] = []

    for key_name in key_order:
        if key_name == "nativeAnchorRef":
            provenance = node.get("provenance") if isinstance(node.get("provenance"), dict) else {}
            value = provenance.get("nativeAnchorRef")
        else:
            value = node.get(key_name)

        if isinstance(value, str) and value.strip():
            keys.append("%s:%s" % (key_name, value.strip()))

    return keys


def _pick_primary_key(keys: list[str], key_order: tuple[str, ...]) -> str | None:
    if not keys:
        return None

    for key_name in key_order:
        prefix = "%s:" % key_name

        for candidate in keys:
            if candidate.startswith(prefix):
                return candidate

    return keys[0]


def _index_nodes(
    graph: dict,
    key_order: tuple[str, ...],
) -> tuple[dict[str, dict], dict[str, list[str]]]:
    by_primary: dict[str, dict] = {}
    duplicates: dict[str, list[str]] = defaultdict(list)

    for node in graph["nodes"]:
        if not isinstance(node, dict) or not node.get("nodeId"):
            raise ValueError("Invalid ontology node")

        keys = _correlation_keys(node, key_order)
        primary = _pick_primary_key(keys, key_order)

        if primary is None:
            primary = "nodeId:%s" % node["nodeId"]

        if primary in by_primary:
            duplicates[primary].append(node["nodeId"])
            continue

        by_primary[primary] = node

    return by_primary, duplicates


def _map_endpoint(node_id: str, node_id_to_primary: dict[str, str]) -> str | None:
    return node_id_to_primary.get(node_id)


def _edge_signature(from_key: str, to_key: str, edge_kind: str) -> str:
    return "%s|%s|%s" % (from_key, to_key, edge_kind)


def _count_outcomes(items: list[dict]) -> dict[str, int]:
    totals = {
        "aligned": 0,
        "drift": 0,
        "declared_only": 0,
        "observed_only": 0,
        "uncertain": 0,
    }

    for item in items:
        outcome = item["outcome"]
        totals[outcome] = totals.get(outcome, 0) + 1

    return totals


def reconcile_topology_ontology_graphs(
    declared_graph: dict,
    observed_graph: dict,
    *,
    evaluated_at: str,
    node_correlation_order: tuple[str, ...] = _DEFAULT_NODE_CORRELATION_ORDER,
    reconciliation_report_id: str | None = None,
) -> dict:
    """Return an FND-018 reconciliation report for two ontology graphs."""
    _require_ontology_graph(declared_graph, "declared")
    _require_ontology_graph(observed_graph, "observed")

    if _scope_triple(declared_graph) != _scope_triple(observed_graph):
        raise ValueError("Declared and observed graphs must share tenant/workspace/project scope")

    warnings: list[str] = []
    declared_by_key, declared_dupes = _index_nodes(declared_graph, node_correlation_order)
    observed_by_key, observed_dupes = _index_nodes(observed_graph, node_correlation_order)

    for primary, node_ids in declared_dupes.items():
        warnings.append("declared duplicate correlation key %r for nodes %s" % (primary, ", ".join(node_ids)))

    for primary, node_ids in observed_dupes.items():
        warnings.append("observed duplicate correlation key %r for nodes %s" % (primary, ", ".join(node_ids)))

    all_keys = set(declared_by_key) | set(observed_by_key)
    node_outcomes: list[dict] = []

    declared_id_to_primary = {node["nodeId"]: primary for primary, node in declared_by_key.items()}
    observed_id_to_primary = {node["nodeId"]: primary for primary, node in observed_by_key.items()}

    for correlation_key in sorted(all_keys):
        declared_node = declared_by_key.get(correlation_key)
        observed_node = observed_by_key.get(correlation_key)

        if declared_node and observed_node:
            drift_details: list[dict] = []

            if declared_node.get("nodeKind") != observed_node.get("nodeKind"):
                drift_details.append(
                    {
                        "field": "nodeKind",
                        "declaredValue": declared_node.get("nodeKind"),
                        "observedValue": observed_node.get("nodeKind"),
                    }
                )

            outcome = "aligned" if not drift_details else "drift"
            node_outcomes.append(
                {
                    "outcome": outcome,
                    "correlationKey": correlation_key,
                    "declaredNodeId": declared_node["nodeId"],
                    "observedNodeId": observed_node["nodeId"],
                    **({"driftDetails": drift_details} if drift_details else {}),
                }
            )
            continue

        if declared_node:
            node_outcomes.append(
                {
                    "outcome": "declared_only",
                    "correlationKey": correlation_key,
                    "declaredNodeId": declared_node["nodeId"],
                }
            )
            continue

        if observed_node:
            node_outcomes.append(
                {
                    "outcome": "observed_only",
                    "correlationKey": correlation_key,
                    "observedNodeId": observed_node["nodeId"],
                }
            )

    def build_edge_map(graph: dict, id_to_primary: dict[str, str]) -> dict[str, dict]:
        mapped: dict[str, dict] = {}

        for edge in graph["edges"]:
            if not isinstance(edge, dict):
                raise ValueError("Invalid ontology edge")

            from_key = _map_endpoint(edge.get("fromNodeId"), id_to_primary)
            to_key = _map_endpoint(edge.get("toNodeId"), id_to_primary)

            if from_key is None or to_key is None:
                fingerprint = "unmapped:%s:%s:%s" % (
                    edge.get("fromNodeId"),
                    edge.get("toNodeId"),
                    edge.get("edgeKind"),
                )
                mapped[fingerprint] = {"edge": edge, "uncertain": True}
                continue

            signature = _edge_signature(from_key, to_key, edge["edgeKind"])
            mapped[signature] = {"edge": edge, "uncertain": False}

        return mapped

    declared_edges = build_edge_map(declared_graph, declared_id_to_primary)
    observed_edges = build_edge_map(observed_graph, observed_id_to_primary)
    edge_fingerprints = set(declared_edges) | set(observed_edges)
    edge_outcomes: list[dict] = []

    for fingerprint in sorted(edge_fingerprints):
        declared_entry = declared_edges.get(fingerprint)
        observed_entry = observed_edges.get(fingerprint)

        if declared_entry and declared_entry.get("uncertain"):
            edge_outcomes.append(
                {
                    "outcome": "uncertain",
                    "edgeFingerprint": fingerprint,
                    "declaredEdgeId": declared_entry["edge"].get("edgeId", fingerprint),
                }
            )
            continue

        if observed_entry and observed_entry.get("uncertain"):
            edge_outcomes.append(
                {
                    "outcome": "uncertain",
                    "edgeFingerprint": fingerprint,
                    "observedEdgeId": observed_entry["edge"].get("edgeId", fingerprint),
                }
            )
            continue

        if declared_entry and observed_entry:
            declared_edge = declared_entry["edge"]
            observed_edge = observed_entry["edge"]
            drift_details: list[dict] = []

            if declared_edge.get("edgeKind") != observed_edge.get("edgeKind"):
                drift_details.append(
                    {
                        "field": "edgeKind",
                        "declaredValue": declared_edge.get("edgeKind"),
                        "observedValue": observed_edge.get("edgeKind"),
                    }
                )

            outcome = "aligned" if not drift_details else "drift"
            edge_outcomes.append(
                {
                    "outcome": outcome,
                    "edgeFingerprint": fingerprint,
                    "declaredEdgeId": declared_edge.get("edgeId"),
                    "observedEdgeId": observed_edge.get("edgeId"),
                    "declaredEdgeKind": declared_edge.get("edgeKind"),
                    "observedEdgeKind": observed_edge.get("edgeKind"),
                    **({"driftDetails": drift_details} if drift_details else {}),
                }
            )
            continue

        if declared_entry:
            declared_edge = declared_entry["edge"]
            edge_outcomes.append(
                {
                    "outcome": "declared_only",
                    "edgeFingerprint": fingerprint,
                    "declaredEdgeId": declared_edge.get("edgeId"),
                    "declaredEdgeKind": declared_edge.get("edgeKind"),
                }
            )
            continue

        if observed_entry:
            observed_edge = observed_entry["edge"]
            edge_outcomes.append(
                {
                    "outcome": "observed_only",
                    "edgeFingerprint": fingerprint,
                    "observedEdgeId": observed_edge.get("edgeId"),
                    "observedEdgeKind": observed_edge.get("edgeKind"),
                }
            )

    node_counts = _count_outcomes(node_outcomes)
    edge_counts = _count_outcomes(edge_outcomes)

    tenant_id, workspace_id, project_id = _scope_triple(declared_graph)
    report_seed = "%s:%s" % (
        declared_graph["graphDocumentId"],
        observed_graph["graphDocumentId"],
    )
    report_id = reconciliation_report_id or str(uuid.uuid5(_REPORT_NAMESPACE, report_seed))

    return {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "reconciliationReportId": report_id,
        "evaluatedAt": evaluated_at,
        "inputs": {
            "declaredGraphDocumentId": declared_graph["graphDocumentId"],
            "observedGraphDocumentId": observed_graph["graphDocumentId"],
            "declaredCapturedAt": declared_graph["capturedAt"],
            "observedCapturedAt": observed_graph["capturedAt"],
        },
        "joinPolicy": {
            "nodeCorrelationOrder": list(node_correlation_order),
        },
        "summary": {
            "alignedNodes": node_counts["aligned"],
            "driftNodes": node_counts["drift"],
            "declaredOnlyNodes": node_counts["declared_only"],
            "observedOnlyNodes": node_counts["observed_only"],
            "uncertainNodes": node_counts["uncertain"],
            "alignedEdges": edge_counts["aligned"],
            "driftEdges": edge_counts["drift"],
            "declaredOnlyEdges": edge_counts["declared_only"],
            "observedOnlyEdges": edge_counts["observed_only"],
            "uncertainEdges": edge_counts["uncertain"],
        },
        "nodeOutcomes": node_outcomes,
        "edgeOutcomes": edge_outcomes,
        "readOnly": True,
        "warnings": warnings,
    }