"""Reference independent benchmark and reproducibility kit packages (FND-059)."""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_BENCHMARK_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000590059")
_ROOT = Path(__file__).resolve().parents[2]
_SUPPLY_CHAIN_MODULE = _ROOT / "scripts" / "integration" / "fnd058_supply_chain_signed_artifacts.py"


def _load_supply_chain_module():
    spec = importlib.util.spec_from_file_location(
        "fnd058_supply_chain_signed_artifacts", _SUPPLY_CHAIN_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_benchmark_kit_document(document: dict) -> dict:
    artifacts = document.get("benchmarkKitArtifacts") or []

    return {
        "artifactCount": len(artifacts),
        "datasetCount": sum(
            1
            for row in artifacts
            if isinstance(row, dict) and row.get("artifactKind") == "representative_dataset"
        ),
        "reviewPackCount": sum(
            1
            for row in artifacts
            if isinstance(row, dict) and row.get("artifactKind") == "third_party_review_pack"
        ),
    }


def standard_benchmark_kit_artifacts() -> list[dict]:
    return [
        {
            "artifactId": "bench:representative-dataset",
            "artifactKind": "representative_dataset",
            "reproducibilityLevel": "fixture_only",
        },
        {
            "artifactId": "bench:scoring-harness",
            "artifactKind": "scoring_harness",
            "reproducibilityLevel": "repeatable_scoring",
        },
        {
            "artifactId": "bench:third-party-review",
            "artifactKind": "third_party_review_pack",
            "reproducibilityLevel": "external_review_ready",
        },
    ]


def derive_benchmark_kit_verdict(*, supply_chain_verdict: str | None) -> dict:
    if supply_chain_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Supply-chain planning blocked; benchmark kit cannot proceed.",
        }

    if supply_chain_verdict == "supply_chain_gap":
        return {
            "verdict": "benchmark_gap",
            "rationale": "Supply-chain gap; benchmark kit remains advisory until signing posture is plan-ready.",
        }

    if supply_chain_verdict == "supply_chain_ready":
        return {
            "verdict": "benchmark_kit_ready",
            "rationale": "Supply-chain plan ready; reproducibility kit may proceed to third-party review planning.",
        }

    return {
        "verdict": "benchmark_gap",
        "rationale": "Supply-chain unknown; treat benchmark kit as gap until artifact evidence exists.",
    }


def enrich_independent_benchmark_reproducibility_kit(
    document: dict,
    *,
    supply_chain_document: dict | None = None,
) -> dict:
    if not isinstance(document, dict):
        raise ValueError("Benchmark kit document is required")

    enriched = dict(document)
    posture = None

    if supply_chain_document is not None:
        posture = (supply_chain_document.get("supplyChainVerdict") or {}).get("verdict")

    enriched["benchmarkKitArtifacts"] = standard_benchmark_kit_artifacts()
    enriched["benchmarkKitVerdict"] = derive_benchmark_kit_verdict(supply_chain_verdict=posture)
    enriched["summary"] = summarize_benchmark_kit_document(enriched)
    enriched["independentBenchmarkReproducibilityKitPlanningOnly"] = True

    return enriched


def build_independent_benchmark_reproducibility_kit_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    supply_chain_signed_artifacts_document_id: str | None = None,
    independent_benchmark_reproducibility_kit_document_id: str | None = None,
    warnings: list[str] | None = None,
    supply_chain_document: dict | None = None,
) -> dict:
    warnings = warnings or []
    document_id = independent_benchmark_reproducibility_kit_document_id or str(
        uuid.uuid5(_BENCHMARK_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "independentBenchmarkReproducibilityKitDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "benchmarkKitArtifacts": [],
        "benchmarkKitVerdict": {"verdict": "blocked", "rationale": "pending benchmark evaluation"},
        "summary": {"artifactCount": 0, "datasetCount": 0, "reviewPackCount": 0},
        "independentBenchmarkReproducibilityKitPlanningOnly": True,
        "warnings": warnings,
    }

    if supply_chain_signed_artifacts_document_id:
        document["supplyChainSignedArtifactsDocumentId"] = supply_chain_signed_artifacts_document_id

    return enrich_independent_benchmark_reproducibility_kit(
        document, supply_chain_document=supply_chain_document
    )


def build_sample_offline_fixture_independent_benchmark_reproducibility_kit(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    sca_mod = _load_supply_chain_module()
    supply_chain_document = sca_mod.build_sample_offline_fixture_supply_chain_signed_artifacts(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_independent_benchmark_reproducibility_kit"]

    return build_independent_benchmark_reproducibility_kit_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        supply_chain_signed_artifacts_document_id=supply_chain_document[
            "supplyChainSignedArtifactsDocumentId"
        ],
        warnings=warnings,
        supply_chain_document=supply_chain_document,
    )