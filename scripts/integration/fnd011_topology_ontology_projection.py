"""Reference projection from a validated FND-011 read-only snapshot into FND-016 ontology.

Pure conversion only. Callers must already hold an authorized FND-011 envelope
(from ``fnd011_snapshot_adapter.adapt_authorized_snapshot`` or equivalent).
No network, filesystem, or mutation operations occur here.
"""
from __future__ import annotations

import uuid

# Stable namespace for deterministic graphDocumentId values in tests and receipts.
_ONTOLOGY_DOCUMENT_NAMESPACE = uuid.UUID("a3f2c8e1-9b4d-4f16-8a01-011f01600001")

_NODE_TYPE_TO_KIND = {
    "trustboundary": "trust_boundary",
    "topologyresource": "infrastructure",
    "resource": "infrastructure",
    "actor": "identity",
    "securitybaseline": "asset",
    "requirement": "business_service",
}

_EDGE_TYPE_TO_KIND = {
    "dependson": "depends_on",
    "connectsto": "connectivity",
    "trust": "trust",
    "usesidentity": "uses_identity",
    "dataflow": "data_flow",
    "hosts": "hosts",
    "relatesto": "connectivity",
}


def _normalize_type_key(value: str) -> str:
    if not isinstance(value, str) or not value.strip():
        raise ValueError("Type string is required")

    return "".join(ch for ch in value.strip().lower() if ch.isalnum())


def _provenance_from_evidence_refs(evidence_refs, freshness_status: str) -> dict:
    refs = list(evidence_refs or [])

    if refs:
        status = freshness_status if freshness_status in ("current", "stale") else "unknown"

        return {
            "source": "observed",
            "freshnessStatus": status,
            "evidenceRefs": refs,
        }

    return {
        "source": "inferred",
        "freshnessStatus": "unknown",
        "evidenceRefs": [],
    }


def _require_fnd011_snapshot(snapshot: dict) -> None:
    if not isinstance(snapshot, dict):
        raise ValueError("FND-011 snapshot object is required")

    for field in (
        "schemaVersion",
        "tenantId",
        "workspaceId",
        "projectId",
        "graphSnapshotId",
        "capturedAt",
        "freshness",
        "nodes",
        "edges",
        "readOnly",
    ):
        if field not in snapshot:
            raise ValueError("Missing FND-011 field: " + field)

    if snapshot.get("schemaVersion") != "1.0.0":
        raise ValueError("Unsupported FND-011 schemaVersion")

    if snapshot.get("readOnly") is not True:
        raise ValueError("FND-011 snapshot must be readOnly")

    freshness = snapshot.get("freshness")

    if not isinstance(freshness, dict) or "status" not in freshness:
        raise ValueError("FND-011 freshness.status is required")


def project_fnd011_snapshot_to_topology_ontology(snapshot: dict) -> dict:
    """Map a read-only FND-011 envelope to ``architecture.topology-graph-ontology`` v1.0.0."""
    _require_fnd011_snapshot(snapshot)
    freshness_status = snapshot["freshness"]["status"]
    warnings = list(snapshot.get("warnings") or [])

    nodes_out = []

    for node in snapshot["nodes"]:
        if not isinstance(node, dict) or not node.get("nodeId") or not node.get("nodeType"):
            raise ValueError("Invalid FND-011 node")

        type_key = _normalize_type_key(node["nodeType"])
        node_kind = _NODE_TYPE_TO_KIND.get(type_key)

        if node_kind is None:
            node_kind = "asset"
            warnings.append("unmapped nodeType %r projected as asset (inferred)" % (node["nodeType"],))

        provenance = _provenance_from_evidence_refs(node.get("evidenceRefs"), freshness_status)

        if node_kind == "asset" and type_key not in _NODE_TYPE_TO_KIND:
            provenance = {
                "source": "inferred",
                "freshnessStatus": "unknown",
                "evidenceRefs": [],
            }

        projected = {
            "nodeId": node["nodeId"],
            "nodeKind": node_kind,
            "provenance": provenance,
        }

        nodes_out.append(projected)

    edges_out = []

    for edge in snapshot["edges"]:
        if not isinstance(edge, dict):
            raise ValueError("Invalid FND-011 edge")

        for endpoint in ("fromNodeId", "toNodeId", "edgeType"):
            if not edge.get(endpoint):
                raise ValueError("Invalid FND-011 edge endpoint")

        edge_key = _normalize_type_key(edge["edgeType"])
        edge_kind = _EDGE_TYPE_TO_KIND.get(edge_key)

        if edge_kind is None:
            warnings.append("unmapped edgeType %r omitted" % (edge["edgeType"],))
            continue

        provenance = _provenance_from_evidence_refs(edge.get("evidenceRefs"), freshness_status)
        edge_id = "edge:%s:%s:%s" % (edge_kind, edge["fromNodeId"], edge["toNodeId"])

        edges_out.append(
            {
                "edgeId": edge_id,
                "fromNodeId": edge["fromNodeId"],
                "toNodeId": edge["toNodeId"],
                "edgeKind": edge_kind,
                "provenance": provenance,
            }
        )

    lineage_in = snapshot.get("lineage") if isinstance(snapshot.get("lineage"), dict) else {}
    source_evidence_refs = list(lineage_in.get("sourceEvidenceRefs") or [])

    if not source_evidence_refs:
        source_evidence_refs = ["evidence:graph-snapshot:%s" % snapshot["graphSnapshotId"]]

    graph_document_id = str(uuid.uuid5(_ONTOLOGY_DOCUMENT_NAMESPACE, snapshot["graphSnapshotId"]))

    return {
        "schemaVersion": "1.0.0",
        "ontologyVersion": "1.0.0",
        "tenantId": snapshot["tenantId"],
        "workspaceId": snapshot["workspaceId"],
        "projectId": snapshot["projectId"],
        "graphDocumentId": graph_document_id,
        "capturedAt": snapshot["capturedAt"],
        "freshness": {
            "evaluatedAt": snapshot["freshness"]["evaluatedAt"],
            "status": freshness_status,
            **(
                {"maxAgeSeconds": snapshot["freshness"]["maxAgeSeconds"]}
                if isinstance(snapshot["freshness"].get("maxAgeSeconds"), int)
                else {}
            ),
        },
        "lineage": {
            "graphSnapshotId": snapshot["graphSnapshotId"],
            "sourceEvidenceRefs": source_evidence_refs,
        },
        "readOnly": True,
        "nodes": nodes_out,
        "edges": edges_out,
        "warnings": warnings,
    }