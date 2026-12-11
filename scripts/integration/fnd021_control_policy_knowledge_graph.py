"""Reference control and policy knowledge graph helpers (FND-021).

Builds read-only exchange documents and optional coverage summaries against
FND-016 topology graphs. Not a production policy engine or compliance scorer.
"""
from __future__ import annotations

import uuid
from collections import Counter

_KNOWLEDGE_GRAPH_NAMESPACE = uuid.UUID("e7b1f2c5-8d04-4021-af21-000000210021")
_STATUS_COUNTER_KEYS = (
    "implemented",
    "partial",
    "gap",
    "exception",
    "unknown",
)


def _default_provenance() -> dict:
    return {
        "source": "declared",
        "freshnessStatus": "unknown",
        "evidenceRefs": ["evidence:fnd021:reference"],
    }


def _control_ids(controls: list[dict]) -> set[str]:
    return {control["controlId"] for control in controls if isinstance(control, dict) and control.get("controlId")}


def _summarize_bindings(bindings: list[dict]) -> dict:
    counts = Counter(binding.get("coverageStatus", "unknown") for binding in bindings if isinstance(binding, dict))

    return {
        "bindingCount": len(bindings),
        "implementedBindings": counts.get("implemented", 0),
        "partialBindings": counts.get("partial", 0),
        "gapBindings": counts.get("gap", 0),
        "exceptionBindings": counts.get("exception", 0),
        "unknownBindings": counts.get("unknown", 0),
    }


def summarize_knowledge_graph_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-021 document."""
    if not isinstance(document, dict):
        raise ValueError("Knowledge graph document is required")

    controls = document.get("controls") or []
    policies = document.get("policies") or []
    bindings = document.get("coverageBindings") or []
    control_ids = _control_ids(controls)
    orphan_control_refs: list[str] = []

    for binding in bindings:
        control_id = binding.get("controlId") if isinstance(binding, dict) else None

        if control_id and control_id not in control_ids:
            orphan_control_refs.append(control_id)

    summary = {
        "controlCount": len(controls),
        "policyCount": len(policies),
        **_summarize_bindings(bindings),
        "orphanControlRefs": sorted(set(orphan_control_refs)),
        "unresolvedTopologyTargets": list(document.get("summary", {}).get("unresolvedTopologyTargets") or []),
    }

    return summary


def build_control_policy_knowledge_graph_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    controls: list[dict],
    policies: list[dict] | None = None,
    compliance_mappings: list[dict] | None = None,
    coverage_bindings: list[dict] | None = None,
    exceptions: list[dict] | None = None,
    graph_document_id: str | None = None,
    knowledge_graph_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-021 exchange document with computed summary."""
    policies = policies or []
    compliance_mappings = compliance_mappings or []
    coverage_bindings = coverage_bindings or []
    exceptions = exceptions or []
    warnings = warnings or []

    if not controls:
        raise ValueError("At least one control is required")

    document_id = knowledge_graph_document_id or str(
        uuid.uuid5(_KNOWLEDGE_GRAPH_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "knowledgeGraphDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "controls": controls,
        "policies": policies,
        "complianceMappings": compliance_mappings,
        "coverageBindings": coverage_bindings,
        "exceptions": exceptions,
        "readOnly": True,
        "warnings": warnings,
    }

    if graph_document_id:
        document["graphDocumentId"] = graph_document_id

    document["summary"] = summarize_knowledge_graph_document(document)

    return document


def _topology_target_index(graph: dict) -> set[str]:
    targets: set[str] = set()

    for node in graph.get("nodes") or []:
        if not isinstance(node, dict):
            continue

        node_id = node.get("nodeId")

        if node_id:
            targets.add(node_id)

        canonical = node.get("canonicalResourceId")

        if canonical:
            targets.add(canonical)

    return targets


def enrich_summary_against_topology(document: dict, topology_graph: dict | None) -> dict:
    """Return a copy whose summary lists topology targets not present on the graph."""
    if topology_graph is None:
        return document

    targets = _topology_target_index(topology_graph)
    unresolved: set[str] = set()
    refs = []

    for binding in document.get("coverageBindings") or []:
        refs.append(binding.get("topologyTargetRef"))

    for exception in document.get("exceptions") or []:
        refs.append(exception.get("topologyTargetRef"))

    for ref in refs:
        if ref and ref not in targets:
            unresolved.add(ref)

    updated = dict(document)
    summary = summarize_knowledge_graph_document(updated)
    summary["unresolvedTopologyTargets"] = sorted(unresolved)
    updated["summary"] = summary

    if unresolved:
        merged_warnings = list(updated.get("warnings") or [])
        merged_warnings.append("unresolved topology target references")
        updated["warnings"] = sorted(set(merged_warnings))

    return updated


def build_sample_declared_graph_knowledge_document(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T01:00:00Z",
) -> dict:
    """Fixture-oriented builder tying a declared FND-016 graph to sample controls."""
    provenance = _default_provenance()
    checkout_node = "node:app:checkout"
    orders_node = "node:data:orders-declared"
    control_encrypt = "control:encrypt-data-at-rest"
    control_access = "control:least-privilege-access"

    document = build_control_policy_knowledge_graph_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        graph_document_id=declared_topology_graph["graphDocumentId"],
        controls=[
            {
                "controlId": control_encrypt,
                "title": "Encrypt data at rest",
                "controlKind": "preventive",
                "lifecycleStatus": "active",
                "ownerRef": "owner:security-platform",
                "policyIds": ["policy:security-baseline"],
                "provenance": provenance,
            },
            {
                "controlId": control_access,
                "title": "Enforce least-privilege access",
                "controlKind": "preventive",
                "lifecycleStatus": "active",
                "ownerRef": "owner:identity-team",
                "policyIds": ["policy:security-baseline"],
                "provenance": provenance,
            },
        ],
        policies=[
            {
                "policyId": "policy:security-baseline",
                "policyPackRef": "pack:security-baseline-v1",
                "version": "1.0.0",
                "provenance": provenance,
            }
        ],
        compliance_mappings=[
            {
                "mappingId": "map:soc2-cc6-encrypt",
                "frameworkId": "soc2",
                "requirementRef": "CC6.1",
                "controlId": control_encrypt,
                "provenance": provenance,
            }
        ],
        coverage_bindings=[
            {
                "bindingId": "bind:encrypt-orders",
                "controlId": control_encrypt,
                "topologyTargetRef": orders_node,
                "coverageStatus": "partial",
                "confidence": "medium",
                "provenance": provenance,
            },
            {
                "bindingId": "bind:access-checkout",
                "controlId": control_access,
                "topologyTargetRef": checkout_node,
                "coverageStatus": "implemented",
                "confidence": "high",
                "provenance": provenance,
            },
        ],
        exceptions=[],
    )

    return enrich_summary_against_topology(document, declared_topology_graph)