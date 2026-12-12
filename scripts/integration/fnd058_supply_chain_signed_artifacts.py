"""Reference supply-chain security and signed artifacts packages (FND-058)."""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_SUPPLY_CHAIN_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000580058")
_ROOT = Path(__file__).resolve().parents[2]
_LICENSING_MODULE = _ROOT / "scripts" / "integration" / "fnd057_open_core_licensing_decision.py"


def _load_licensing_module():
    spec = importlib.util.spec_from_file_location(
        "fnd057_open_core_licensing_decision", _LICENSING_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def summarize_supply_chain_document(document: dict) -> dict:
    artifacts = document.get("supplyChainArtifacts") or []

    return {
        "artifactCount": len(artifacts),
        "sbomCount": sum(
            1 for row in artifacts if isinstance(row, dict) and row.get("artifactKind") == "sbom"
        ),
        "releaseSigningCount": sum(
            1
            for row in artifacts
            if isinstance(row, dict) and row.get("artifactKind") == "release_signing"
        ),
    }


def standard_supply_chain_artifacts() -> list[dict]:
    return [
        {
            "artifactId": "sca:sbom-release",
            "artifactKind": "sbom",
            "integrityLevel": "declared",
        },
        {
            "artifactId": "sca:slsa-provenance",
            "artifactKind": "slsa_provenance",
            "integrityLevel": "build_attested",
        },
        {
            "artifactId": "sca:release-signing",
            "artifactKind": "release_signing",
            "integrityLevel": "release_signed",
        },
    ]


def derive_supply_chain_verdict(*, licensing_verdict: str | None) -> dict:
    if licensing_verdict == "blocked":
        return {
            "verdict": "blocked",
            "rationale": "Licensing planning blocked; supply-chain artifacts cannot proceed.",
        }

    if licensing_verdict == "licensing_gap":
        return {
            "verdict": "supply_chain_gap",
            "rationale": "Licensing gap; SBOM and signing posture remain advisory until licensing is plan-ready.",
        }

    if licensing_verdict == "licensing_decision_ready":
        return {
            "verdict": "supply_chain_ready",
            "rationale": "Licensing plan ready; supply-chain artifact envelopes may proceed to owner review.",
        }

    return {
        "verdict": "supply_chain_gap",
        "rationale": "Licensing unknown; treat supply-chain artifacts as gap until licensing evidence exists.",
    }


def enrich_supply_chain_signed_artifacts(
    document: dict,
    *,
    licensing_document: dict | None = None,
) -> dict:
    if not isinstance(document, dict):
        raise ValueError("Supply-chain document is required")

    enriched = dict(document)
    posture = None

    if licensing_document is not None:
        posture = (licensing_document.get("licensingVerdict") or {}).get("verdict")

    enriched["supplyChainArtifacts"] = standard_supply_chain_artifacts()
    enriched["supplyChainVerdict"] = derive_supply_chain_verdict(licensing_verdict=posture)
    enriched["summary"] = summarize_supply_chain_document(enriched)
    enriched["supplyChainSignedArtifactsPlanningOnly"] = True

    return enriched


def build_supply_chain_signed_artifacts_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    open_core_licensing_decision_document_id: str | None = None,
    supply_chain_signed_artifacts_document_id: str | None = None,
    warnings: list[str] | None = None,
    licensing_document: dict | None = None,
) -> dict:
    warnings = warnings or []
    document_id = supply_chain_signed_artifacts_document_id or str(
        uuid.uuid5(_SUPPLY_CHAIN_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "supplyChainSignedArtifactsDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "supplyChainArtifacts": [],
        "supplyChainVerdict": {"verdict": "blocked", "rationale": "pending supply-chain evaluation"},
        "summary": {"artifactCount": 0, "sbomCount": 0, "releaseSigningCount": 0},
        "supplyChainSignedArtifactsPlanningOnly": True,
        "warnings": warnings,
    }

    if open_core_licensing_decision_document_id:
        document["openCoreLicensingDecisionDocumentId"] = open_core_licensing_decision_document_id

    return enrich_supply_chain_signed_artifacts(document, licensing_document=licensing_document)


def build_sample_offline_fixture_supply_chain_signed_artifacts(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    lic_mod = _load_licensing_module()
    licensing_document = lic_mod.build_sample_offline_fixture_open_core_licensing_decision(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_supply_chain_signed_artifacts"]

    return build_supply_chain_signed_artifacts_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        open_core_licensing_decision_document_id=licensing_document["openCoreLicensingDecisionDocumentId"],
        warnings=warnings,
        licensing_document=licensing_document,
    )