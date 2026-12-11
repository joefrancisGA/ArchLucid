"""Reference decision explanation and evidence citation packages (FND-042).

Reproducible rationale blocks with linked evidence and limitation disclosures
tied to FND-041 memory learning posture. Does not render UI or publish findings.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_EXPLANATION_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000420042")
_ROOT = Path(__file__).resolve().parents[2]
_MEMORY_MODULE = _ROOT / "scripts" / "integration" / "fnd041_agent_memory_learning_safeguards.py"


def _load_memory_module():
    spec = importlib.util.spec_from_file_location(
        "fnd041_agent_memory_learning_safeguards", _MEMORY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_decision_explanation_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-042 document."""
    return {
        "rationaleBlockCount": len(document.get("rationaleBlocks") or []),
        "evidenceCitationCount": len(document.get("evidenceCitations") or []),
        "limitationDisclosureCount": len(document.get("limitationDisclosures") or []),
    }


def standard_evidence_citations(*, evaluated_at: str) -> list[dict]:
    """Canonical citations backing offline advisory explanations."""
    return [
        {
            "citationId": "cite:declared-topology",
            "sourceKind": "topology_graph",
            "sourceLocator": "schemas/architecture/topology-reconciliation/fixtures/declared-topology-graph.json",
            "retrievedAt": evaluated_at,
        },
        {
            "citationId": "cite:finding-network-exposure",
            "sourceKind": "finding_record",
            "sourceLocator": "finding:network-exposure-001",
            "retrievedAt": evaluated_at,
        },
    ]


def standard_rationale_blocks() -> list[dict]:
    """Rationale blocks with explicit citation links."""
    return [
        {
            "blockId": "block:topology-context",
            "summary": "Declared topology graph defines in-scope assets for this advisory review.",
            "evidenceCitationIds": ["cite:declared-topology"],
        },
        {
            "blockId": "block:finding-linkage",
            "summary": "Network exposure finding motivates defensive routing and memory review gates.",
            "evidenceCitationIds": ["cite:finding-network-exposure", "cite:declared-topology"],
        },
    ]


def standard_limitation_disclosures(*, memory_verdict: str | None) -> list[dict]:
    """Surface limitations when memory learning is gated."""
    disclosures = [
        {
            "disclosureId": "limit:offline-fixture",
            "category": "model_uncertainty",
            "statement": "Offline fixture only; live connector freshness not evaluated.",
        },
        {
            "disclosureId": "limit:routing-fallback",
            "category": "routing_fallback",
            "statement": "Primary model route may be degraded; explanations must not imply production authority.",
        },
    ]

    if memory_verdict == "human_review_required":
        disclosures.append(
            {
                "disclosureId": "limit:memory-review",
                "category": "memory_review_gate",
                "statement": "Memory updates require human review before they influence future learning.",
            }
        )

    return disclosures


def derive_explanation_verdict(
    *,
    memory_verdict: str | None,
    rationale_blocks: list[dict],
    evidence_citations: list[dict],
) -> dict:
    """Select explanation completeness from memory posture and citation coverage."""
    if memory_verdict == "blocked":
        return {
            "verdict": "insufficient_evidence",
            "rationale": "Memory learning blocked; explanation cannot claim evidentiary completeness.",
        }

    citation_ids = {row["citationId"] for row in evidence_citations if isinstance(row, dict)}
    missing_links = []

    for block in rationale_blocks:
        if not isinstance(block, dict):
            continue

        for citation_id in block.get("evidenceCitationIds") or []:
            if citation_id not in citation_ids:
                missing_links.append(citation_id)

    if missing_links:
        return {
            "verdict": "insufficient_evidence",
            "rationale": "Rationale references citations that are not present: %s"
            % ", ".join(sorted(set(missing_links))),
        }

    if memory_verdict == "human_review_required":
        return {
            "verdict": "citations_required",
            "rationale": "Citations present but memory review gate requires operator acknowledgment before reliance.",
        }

    return {
        "verdict": "citations_complete",
        "rationale": "Each rationale block links to reproducible evidence citations with limitations disclosed.",
    }


def enrich_decision_explanation_evidence_citations(
    document: dict,
    *,
    memory_document: dict | None = None,
) -> dict:
    """Populate rationale, citations, disclosures, and explanation verdict."""
    if not isinstance(document, dict):
        raise ValueError("Decision explanation document is required")

    enriched = dict(document)
    evaluated_at = enriched.get("evaluatedAt", "2026-12-11T12:00:00Z")
    memory_verdict = None

    if memory_document is not None:
        memory_verdict = (memory_document.get("memoryLearningVerdict") or {}).get("verdict")

    rationale_blocks = standard_rationale_blocks()
    evidence_citations = standard_evidence_citations(evaluated_at=evaluated_at)

    enriched["rationaleBlocks"] = rationale_blocks
    enriched["evidenceCitations"] = evidence_citations
    enriched["limitationDisclosures"] = standard_limitation_disclosures(memory_verdict=memory_verdict)
    enriched["explanationVerdict"] = derive_explanation_verdict(
        memory_verdict=memory_verdict,
        rationale_blocks=rationale_blocks,
        evidence_citations=evidence_citations,
    )
    enriched["summary"] = summarize_decision_explanation_document(enriched)
    enriched["reproducibleExplanationOnly"] = True

    return enriched


def build_decision_explanation_evidence_citations_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    memory_safeguards_document_id: str | None = None,
    decision_explanation_document_id: str | None = None,
    warnings: list[str] | None = None,
    memory_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-042 decision explanation document."""
    warnings = warnings or []
    document_id = decision_explanation_document_id or str(
        uuid.uuid5(_EXPLANATION_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "decisionExplanationDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "rationaleBlocks": [],
        "evidenceCitations": [],
        "limitationDisclosures": [],
        "explanationVerdict": {
            "verdict": "insufficient_evidence",
            "rationale": "pending explanation evaluation",
        },
        "summary": {
            "rationaleBlockCount": 0,
            "evidenceCitationCount": 0,
            "limitationDisclosureCount": 0,
        },
        "reproducibleExplanationOnly": True,
        "warnings": warnings,
    }

    if memory_safeguards_document_id:
        document["memorySafeguardsDocumentId"] = memory_safeguards_document_id

    return enrich_decision_explanation_evidence_citations(document, memory_document=memory_document)


def build_sample_offline_fixture_decision_explanation(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture explanation tied to FND-041 human_review_required memory posture."""
    memory_mod = _load_memory_module()
    memory_document = memory_mod.build_sample_offline_fixture_agent_memory_learning_safeguards(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_decision_explanation_evidence_citations"]

    return build_decision_explanation_evidence_citations_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        memory_safeguards_document_id=memory_document["memorySafeguardsDocumentId"],
        warnings=warnings,
        memory_document=memory_document,
    )