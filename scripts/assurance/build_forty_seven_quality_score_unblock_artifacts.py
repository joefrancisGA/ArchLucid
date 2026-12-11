#!/usr/bin/env python3
"""Build FND-208–210 JSON artifacts beside the 2026-11-15 full desk anchor."""

from __future__ import annotations

import hashlib
import json
import re
from pathlib import Path

from forty_seven_quality_cap_classes import resolve_cap_class

ROOT = Path(__file__).resolve().parents[2]
ANCHOR_DESK = ROOT / "docs" / "assessments" / "FRESH_DESK_2026_11_15_FULL_RESCORE.md"
ABLATION_SUMMARY = ROOT / "docs" / "quality" / "faithfulness-ablation-summary.json"
LEDGER_PATH = ROOT / "docs" / "assessments" / "forty-seven-quality-cap-ledger.v1.json"
SUBSTRATE_PATH = ROOT / "docs" / "assessments" / "scored-ai-substrate-packet.v1.json"
RECEIPTS_PATH = ROOT / "docs" / "assessments" / "owner-proof-receipt-slots.v1.json"

_ROW = re.compile(
    r"^\| (.+?) \| (\d+) \| (\d+) \| (\d+) \| (.+?) \|$",
    re.MULTILINE,
)


def _parse_desk_tables(markdown: str) -> dict[str, dict[str, object]]:
    secure_section = re.search(
        r"## SecureNow — all 47 qualities.*?^\| Quality \| Score.*?\n^\|[-:\s|]+\|\n(.*?)^\n## ArchLucid",
        markdown,
        flags=re.DOTALL | re.MULTILINE,
    )
    arch_section = re.search(
        r"## ArchLucid — all 47 qualities.*?^\| Quality \| Score.*?\n^\|[-:\s|]+\|\n(.*?)^\n## Most important",
        markdown,
        flags=re.DOTALL | re.MULTILINE,
    )
    if secure_section is None or arch_section is None:
        raise RuntimeError("Could not locate SecureNow / ArchLucid quality tables in anchor desk")

    secure_rows = _ROW.findall(secure_section.group(1))
    arch_rows = _ROW.findall(arch_section.group(1))
    if len(secure_rows) != 47 or len(arch_rows) != 47:
        raise RuntimeError(f"Expected 47 rows per product; got SN={len(secure_rows)} AL={len(arch_rows)}")

    by_name: dict[str, dict[str, object]] = {}
    for name, score_s, weight_s, _deficiency, justification in secure_rows:
        by_name[name] = {
            "weight": int(weight_s),
            "secureNow": {"anchorScore": int(score_s), "evidenceSentence": justification.strip()},
        }

    for name, score_s, _weight_s, _deficiency, justification in arch_rows:
        if name not in by_name:
            raise RuntimeError(f"ArchLucid-only quality name: {name}")
        by_name[name]["archLucid"] = {
            "anchorScore": int(score_s),
            "evidenceSentence": justification.strip(),
        }

    weight_sum = sum(int(row["weight"]) for row in by_name.values())
    if weight_sum != 120:
        raise RuntimeError(f"Weights must sum to 120; got {weight_sum}")

    return by_name


def _canonical_json_bytes(payload: object) -> bytes:
    return json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8")


def _sha256_hex(payload: object) -> str:
    return hashlib.sha256(_canonical_json_bytes(payload)).hexdigest()


def _tb595_digest() -> str:
    raw = ABLATION_SUMMARY.read_bytes()
    return hashlib.sha256(raw).hexdigest()


def build_ledger(by_name: dict[str, dict[str, object]]) -> dict[str, object]:
    qualities = []
    for name in sorted(by_name.keys(), key=str.casefold):
        row = by_name[name]
        cap_class = resolve_cap_class(name)
        qualities.append(
            {
                "qualityName": name,
                "weight": row["weight"],
                "capClass": cap_class,
                "secureNow": row["secureNow"],
                "archLucid": row["archLucid"],
            }
        )

    return {
        "schemaVersion": 1,
        "kind": "archlucid.assessments.fortySevenQualityCapLedger.v1",
        "fnd": "FND-208",
        "anchorDesk": "docs/assessments/FRESH_DESK_2026_11_15_FULL_RESCORE.md",
        "anchorScoredUtc": "2026-11-15T16:20:00Z",
        "totalWeight": 120,
        "qualities": qualities,
    }


def build_substrate_packet(*, cited_profile_key: str) -> dict[str, object]:
    tb595 = json.loads(ABLATION_SUMMARY.read_text(encoding="utf-8"))
    profile = next(
        (row for row in tb595.get("profiles", []) if row.get("profileKey") == cited_profile_key),
        None,
    )
    if profile is None:
        raise RuntimeError(f"TB-595 profile missing: {cited_profile_key}")

    body_without_hash = {
        "schemaVersion": 1,
        "kind": "archlucid.assessments.scoredAiSubstratePacket.v1",
        "fnd": "FND-209",
        "anchorDesk": "docs/assessments/FRESH_DESK_2026_11_15_FULL_RESCORE.md",
        "pathRankingEngine": {
            "weightsUnchanged": True,
            "implementation": "ArchLucid.Application/InfraEvidence/SecureNowArchitect/PathRankingEngine.cs",
        },
        "secureNow": {
            "explanationSubstrate": "stored paths plus Azure OpenAI or simulator",
            "pathExplanationService": "ArchLucid.Application/InfraEvidence/SecurityEvidencePathExplanationService.cs",
            "separateModelRoute": False,
        },
        "archLucid": {
            "platformOpenAi": True,
            "retrievalPipeline": "ArchLucid.Retrieval/Queries/RetrievalQueryService.cs",
            "pilotStrictGate": "ArchLucid.Application/Runs/Orchestration/RealCommitAgentOutputQualityGateEvaluator.cs",
            "agentPolicyPackRetrieval": "ArchLucid.AgentRuntime/AgentPolicyPackRetrievalAppender.cs",
        },
        "retrievalAdvancedDefaults": {
            "configSection": "Retrieval:Advanced",
            "optionsType": "ArchLucid.Core/Configuration/AdvancedRetrievalOptions.cs",
            "hostedProductionPromotionNote": "docs/library/QUALITY_GATE_PROMOTION_PLAN.md",
        },
        "groundedReviewRetrievalProfile": {
            "fnd": "FND-211",
            "ablationProfileKey": cited_profile_key,
            "tb595HarnessDigest": _tb595_digest(),
            "tb595HarnessPath": "docs/quality/faithfulness-ablation-summary.json",
            "positiveReadinessSupportRatio": profile.get("positiveReadinessSupportRatio"),
            "enableGraphRag": profile.get("enableGraphRag"),
            "enableHyde": profile.get("enableHyde"),
            "enableQueryRewrite": profile.get("enableQueryRewrite"),
            "enableIterativeRetrieveCritiqueRetry": profile.get("enableIterativeRetrieveCritiqueRetry"),
            "groundedReviewOptions": {
                "configSection": "Retrieval:GroundedReview",
                "optionsType": "ArchLucid.Core/Configuration/GroundedReviewRetrievalOptions.cs",
            },
        },
    }
    content_hash = _sha256_hex(body_without_hash)
    return {**body_without_hash, "contentHash": content_hash}


def build_receipt_slots() -> dict[str, object]:
    return {
        "schemaVersion": 1,
        "kind": "archlucid.assessments.ownerProofReceiptSlots.v1",
        "fnd": "FND-210",
        "anchorDesk": "docs/assessments/FRESH_DESK_2026_11_15_FULL_RESCORE.md",
        "slots": {
            "secureNowNonFixtureReaderCapture": {
                "status": "empty",
                "receipt": None,
                "rejects": ["labeled_fixture_walk", "synthetic_fixture_only"],
            },
            "archLucidSealedTenantReview": {
                "status": "empty",
                "receipt": None,
                "rejects": ["sample_spine_only", "demo_manifest_without_finalize"],
            },
        },
        "ledgerQualitiesBoundToSlots": [
            "Time-to-Value",
            "Adoption Friction",
        ],
        "proofOfRoiRemainsOwnerProofWithoutThirdSlot": True,
    }


def main() -> None:
    desk = ANCHOR_DESK.read_text(encoding="utf-8")
    by_name = _parse_desk_tables(desk)
    cited_key = "all-advanced-off"

    ledger = build_ledger(by_name)
    substrate = build_substrate_packet(cited_profile_key=cited_key)
    receipts = build_receipt_slots()

    LEDGER_PATH.write_text(json.dumps(ledger, indent=2, sort_keys=False) + "\n", encoding="utf-8")
    SUBSTRATE_PATH.write_text(json.dumps(substrate, indent=2, sort_keys=False) + "\n", encoding="utf-8")
    RECEIPTS_PATH.write_text(json.dumps(receipts, indent=2, sort_keys=False) + "\n", encoding="utf-8")

    print(f"Wrote {LEDGER_PATH.relative_to(ROOT)} ({len(ledger['qualities'])} qualities)")
    print(f"Wrote {SUBSTRATE_PATH.relative_to(ROOT)} (contentHash={substrate['contentHash'][:12]}…)")
    print(f"Wrote {RECEIPTS_PATH.relative_to(ROOT)}")


if __name__ == "__main__":
    main()