"""Reference architectural decision records and succession packages (FND-060)."""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_SUCCESSION_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000600060")
_ROOT = Path(__file__).resolve().parents[2]
_BENCHMARK_MODULE = _ROOT / "scripts" / "integration" / "fnd059_independent_benchmark_reproducibility_kit.py"


def _load_benchmark_module():
    spec = importlib.util.spec_from_file_location(
        "fnd059_independent_benchmark_reproducibility_kit", _BENCHMARK_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_succession_document(document: dict) -> dict:
    elements = document.get("successionFrameworkElements") or []

    return {
        "elementCount": len(elements),
        "adrOwnershipCount": sum(
            1
            for row in elements
            if isinstance(row, dict) and row.get("elementKind") == "adr_ownership"
        ),
        "knowledgeTransferCount": sum(
            1
            for row in elements
            if isinstance(row, dict) and row.get("elementKind") == "knowledge_transfer"
        ),
    }


def standard_succession_framework_elements() -> list[dict]:
    return [
        {
            "elementId": "succ:adr-ownership",
            "elementKind": "adr_ownership",
            "successionLevel": "documented",
        },
        {
            "elementId": "succ:knowledge-transfer",
            "elementKind": "knowledge_transfer",
            "successionLevel": "owner_mapped",
        },
        {
            "elementId": "succ:maintainability-review",
            "elementKind": "maintainability_review",
            "successionLevel": "transfer_ready",
        },
    ]


def derive_succession_verdict(*, benchmark_kit_verdict: str | None) -> dict:
    if benchmark_kit_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Benchmark kit planning blocked; ADR succession cannot proceed.",
        }

    if benchmark_kit_verdict == "benchmark_gap":
        return {
            "verdict": "succession_gap",
            "rationale": "Benchmark gap; ADR succession remains advisory until reproducibility kit is plan-ready.",
        }

    if benchmark_kit_verdict == "benchmark_kit_ready":
        return {
            "verdict": "succession_framework_ready",
            "rationale": "Benchmark kit plan ready; ADR ownership and knowledge transfer may proceed to owner review.",
        }

    return {
        "verdict": "succession_gap",
        "rationale": "Benchmark kit unknown; treat ADR succession as gap until reproducibility evidence exists.",
    }


def enrich_architectural_decision_records_succession(
    document: dict,
    *,
    benchmark_kit_document: dict | None = None,
) -> dict:
    if not isinstance(document, dict):
        raise ValueError("Succession document is required")

    enriched = dict(document)
    posture = None

    if benchmark_kit_document is not None:
        posture = (benchmark_kit_document.get("benchmarkKitVerdict") or {}).get("verdict")

    enriched["successionFrameworkElements"] = standard_succession_framework_elements()
    enriched["successionVerdict"] = derive_succession_verdict(benchmark_kit_verdict=posture)
    enriched["summary"] = summarize_succession_document(enriched)
    enriched["architecturalDecisionRecordsSuccessionPlanningOnly"] = True

    return enriched


def build_architectural_decision_records_succession_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    independent_benchmark_reproducibility_kit_document_id: str | None = None,
    architectural_decision_records_succession_document_id: str | None = None,
    warnings: list[str] | None = None,
    benchmark_kit_document: dict | None = None,
) -> dict:
    warnings = warnings or []
    document_id = architectural_decision_records_succession_document_id or str(
        uuid.uuid5(_SUCCESSION_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "architecturalDecisionRecordsSuccessionDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "successionFrameworkElements": [],
        "successionVerdict": {"verdict": "blocked", "rationale": "pending succession evaluation"},
        "summary": {"elementCount": 0, "adrOwnershipCount": 0, "knowledgeTransferCount": 0},
        "architecturalDecisionRecordsSuccessionPlanningOnly": True,
        "warnings": warnings,
    }

    if independent_benchmark_reproducibility_kit_document_id:
        document["independentBenchmarkReproducibilityKitDocumentId"] = (
            independent_benchmark_reproducibility_kit_document_id
        )

    return enrich_architectural_decision_records_succession(
        document, benchmark_kit_document=benchmark_kit_document
    )


def build_sample_offline_fixture_architectural_decision_records_succession(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    bench_mod = _load_benchmark_module()
    benchmark_kit_document = (
        bench_mod.build_sample_offline_fixture_independent_benchmark_reproducibility_kit(
            declared_topology_graph,
            evaluated_at=evaluated_at,
        )
    )
    warnings = ["offline_fixture_architectural_decision_records_succession"]

    return build_architectural_decision_records_succession_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        independent_benchmark_reproducibility_kit_document_id=benchmark_kit_document[
            "independentBenchmarkReproducibilityKitDocumentId"
        ],
        warnings=warnings,
        benchmark_kit_document=benchmark_kit_document,
    )