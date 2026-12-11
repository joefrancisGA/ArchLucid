"""Reference temporal diff between two FND-016 topology ontology graph snapshots.

Reuses FND-018 reconciliation semantics: earlier graph is the baseline,
later graph is the comparison target (added/removed/modified/unchanged).
"""
from __future__ import annotations

import importlib.util
import uuid
from datetime import datetime, timezone
from pathlib import Path

_RECONCILER_PATH = Path(__file__).resolve().parent / "fnd018_topology_reconciliation.py"
_SPEC = importlib.util.spec_from_file_location("fnd018_topology_reconciliation", _RECONCILER_PATH)
_RECONCILER = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(_RECONCILER)

_TEMPORAL_REPORT_NAMESPACE = uuid.UUID("c5f9d0a3-8b02-4019-9f19-000000190019")


def _parse_utc(value: str) -> datetime:
    parsed = datetime.fromisoformat(value.replace("Z", "+00:00"))

    if parsed.tzinfo is None:
        raise ValueError("Timestamp must include UTC offset")

    return parsed.astimezone(timezone.utc)


def _map_node_outcome(outcome: dict) -> dict:
    reconciliation_outcome = outcome["outcome"]
    mapped_kind = {
        "aligned": "unchanged",
        "drift": "modified",
        "declared_only": "removed",
        "observed_only": "added",
        "uncertain": "uncertain",
    }[reconciliation_outcome]

    change = {
        "changeKind": mapped_kind,
        "correlationKey": outcome["correlationKey"],
    }

    if outcome.get("declaredNodeId"):
        change["earlierNodeId"] = outcome["declaredNodeId"]

    if outcome.get("observedNodeId"):
        change["laterNodeId"] = outcome["observedNodeId"]

    drift_details = outcome.get("driftDetails") or []

    if drift_details:
        change["fieldChanges"] = [
            {
                "field": detail["field"],
                "earlierValue": detail.get("declaredValue"),
                "laterValue": detail.get("observedValue"),
            }
            for detail in drift_details
        ]

    return change


def _map_edge_outcome(outcome: dict) -> dict:
    reconciliation_outcome = outcome["outcome"]
    mapped_kind = {
        "aligned": "unchanged",
        "drift": "modified",
        "declared_only": "removed",
        "observed_only": "added",
        "uncertain": "uncertain",
    }[reconciliation_outcome]

    change = {
        "changeKind": mapped_kind,
        "edgeFingerprint": outcome["edgeFingerprint"],
    }

    if outcome.get("declaredEdgeId"):
        change["earlierEdgeId"] = outcome["declaredEdgeId"]

    if outcome.get("observedEdgeId"):
        change["laterEdgeId"] = outcome["observedEdgeId"]

    drift_details = outcome.get("driftDetails") or []

    if drift_details:
        change["fieldChanges"] = [
            {
                "field": detail["field"],
                "earlierValue": detail.get("declaredValue"),
                "laterValue": detail.get("observedValue"),
            }
            for detail in drift_details
        ]

    return change


def _summary_counts(changes: list[dict]) -> dict[str, int]:
    totals = {
        "added": 0,
        "removed": 0,
        "modified": 0,
        "unchanged": 0,
        "uncertain": 0,
    }

    for change in changes:
        totals[change["changeKind"]] += 1

    return totals


def build_topology_temporal_history_report(
    earlier_graph: dict,
    later_graph: dict,
    *,
    evaluated_at: str,
    temporal_history_report_id: str | None = None,
    include_unchanged: bool = True,
) -> dict:
    """Build an FND-019 temporal history report from two ontology graphs."""
    earlier_captured = _parse_utc(earlier_graph["capturedAt"])
    later_captured = _parse_utc(later_graph["capturedAt"])

    if later_captured < earlier_captured:
        raise ValueError("Later graph capture must not precede earlier graph capture")

    reconciliation = _RECONCILER.reconcile_topology_ontology_graphs(
        earlier_graph,
        later_graph,
        evaluated_at=evaluated_at,
    )

    node_changes = [_map_node_outcome(item) for item in reconciliation["nodeOutcomes"]]
    edge_changes = [_map_edge_outcome(item) for item in reconciliation["edgeOutcomes"]]

    if not include_unchanged:
        node_changes = [item for item in node_changes if item["changeKind"] != "unchanged"]
        edge_changes = [item for item in edge_changes if item["changeKind"] != "unchanged"]

    node_totals = _summary_counts(node_changes)
    edge_totals = _summary_counts(edge_changes)

    report_seed = "%s:%s" % (
        earlier_graph["graphDocumentId"],
        later_graph["graphDocumentId"],
    )
    report_id = temporal_history_report_id or str(uuid.uuid5(_TEMPORAL_REPORT_NAMESPACE, report_seed))

    return {
        "schemaVersion": "1.0.0",
        "tenantId": reconciliation["tenantId"],
        "workspaceId": reconciliation["workspaceId"],
        "projectId": reconciliation["projectId"],
        "temporalHistoryReportId": report_id,
        "evaluatedAt": evaluated_at,
        "inputs": {
            "earlierGraphDocumentId": earlier_graph["graphDocumentId"],
            "laterGraphDocumentId": later_graph["graphDocumentId"],
            "earlierCapturedAt": earlier_graph["capturedAt"],
            "laterCapturedAt": later_graph["capturedAt"],
        },
        "joinPolicy": reconciliation["joinPolicy"],
        "summary": {
            "addedNodes": node_totals["added"],
            "removedNodes": node_totals["removed"],
            "modifiedNodes": node_totals["modified"],
            "unchangedNodes": node_totals["unchanged"],
            "uncertainNodes": node_totals["uncertain"],
            "addedEdges": edge_totals["added"],
            "removedEdges": edge_totals["removed"],
            "modifiedEdges": edge_totals["modified"],
            "unchangedEdges": edge_totals["unchanged"],
            "uncertainEdges": edge_totals["uncertain"],
        },
        "nodeChanges": node_changes,
        "edgeChanges": edge_changes,
        "readOnly": True,
        "warnings": list(reconciliation.get("warnings") or []),
    }