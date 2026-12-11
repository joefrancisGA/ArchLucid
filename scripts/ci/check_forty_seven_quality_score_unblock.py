#!/usr/bin/env python3
"""FND-208–211 drift guards for cap ledger, substrate packet, receipts, and score-lift claims."""

from __future__ import annotations

import hashlib
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

from forty_seven_quality_cap_classes import (  # noqa: E402
    ALL_CAP_CLASSES,
    cap_blocks_copy_only_score_lift,
    resolve_cap_class,
)
from build_forty_seven_quality_score_unblock_artifacts import (  # noqa: E402
    build_ledger,
    build_receipt_slots,
    build_substrate_packet,
    _parse_desk_tables,
)

LEDGER_PATH = ROOT / "docs" / "assessments" / "forty-seven-quality-cap-ledger.v1.json"
SUBSTRATE_PATH = ROOT / "docs" / "assessments" / "scored-ai-substrate-packet.v1.json"
RECEIPTS_PATH = ROOT / "docs" / "assessments" / "owner-proof-receipt-slots.v1.json"
ANCHOR_DESK = ROOT / "docs" / "assessments" / "FRESH_DESK_2026_11_15_FULL_RESCORE.md"
CHANGELOG = ROOT / "docs" / "CHANGELOG.md"
GROUNDED_OPTIONS = ROOT / "ArchLucid.Core/Configuration/GroundedReviewRetrievalOptions.cs"


def _canonical_hash(payload: dict[str, object]) -> str:
    clone = dict(payload)
    clone.pop("contentHash", None)
    encoded = json.dumps(clone, sort_keys=True, separators=(",", ":")).encode("utf-8")
    return hashlib.sha256(encoded).hexdigest()


def _load_json(path: Path) -> dict[str, object]:
    return json.loads(path.read_text(encoding="utf-8"))


def check_ledger_matches_anchor() -> list[str]:
    errors: list[str] = []
    committed = _load_json(LEDGER_PATH)
    desk = ANCHOR_DESK.read_text(encoding="utf-8")
    expected = build_ledger(_parse_desk_tables(desk))

    if committed.get("totalWeight") != 120:
        errors.append("ledger totalWeight must be 120")

    committed_names = {row["qualityName"] for row in committed.get("qualities", [])}
    if len(committed_names) != 47:
        errors.append(f"ledger must list 47 qualities; got {len(committed_names)}")

    for row in committed.get("qualities", []):
        cap = row.get("capClass")
        if cap not in ALL_CAP_CLASSES:
            errors.append(f"invalid capClass for {row.get('qualityName')}: {cap}")
            continue

        expected_cap = resolve_cap_class(str(row.get("qualityName")))
        if cap != expected_cap:
            errors.append(f"capClass drift for {row.get('qualityName')}: {cap} != {expected_cap}")

    if json.dumps(committed, sort_keys=True) != json.dumps(expected, sort_keys=True):
        errors.append("committed cap ledger does not match anchor desk parser output (re-run build script)")

    return errors


def check_substrate_packet() -> list[str]:
    errors: list[str] = []
    committed = _load_json(SUBSTRATE_PATH)
    profile_key = str(
        committed.get("groundedReviewRetrievalProfile", {}).get("ablationProfileKey") or ""
    )
    expected = build_substrate_packet(cited_profile_key=profile_key or "all-advanced-off")

    stored_hash = str(committed.get("contentHash") or "")
    if not stored_hash:
        errors.append("substrate packet missing contentHash")
    elif stored_hash != _canonical_hash(committed):
        errors.append("substrate contentHash does not match canonical body")

    if json.dumps(committed, sort_keys=True) != json.dumps(expected, sort_keys=True):
        errors.append("substrate packet drift (re-run build script after profile change)")

    if not GROUNDED_OPTIONS.is_file():
        errors.append("GroundedReviewRetrievalOptions.cs missing")
    else:
        options_source = GROUNDED_OPTIONS.read_text(encoding="utf-8")
        if profile_key and profile_key not in options_source:
            errors.append("substrate profile key not referenced in GroundedReviewRetrievalOptions")

    return errors


def check_receipt_slots_empty() -> list[str]:
    errors: list[str] = []
    committed = _load_json(RECEIPTS_PATH)
    expected = build_receipt_slots()

    if json.dumps(committed, sort_keys=True) != json.dumps(expected, sort_keys=True):
        errors.append("owner-proof receipt slots drift (must stay empty until owner fills)")

    for slot_name, slot in committed.get("slots", {}).items():
        if not isinstance(slot, dict):
            errors.append(f"slot {slot_name} is not an object")
            continue

        if slot.get("status") != "empty" or slot.get("receipt") is not None:
            errors.append(f"slot {slot_name} must remain empty in engineering band")

    return errors


def check_score_lift_changelog_claims() -> list[str]:
    """Reject new score-lift notes that claim desk movement on non-honesty cap classes."""

    errors: list[str] = []
    ledger = _load_json(LEDGER_PATH)
    blocked_names = [
        row["qualityName"]
        for row in ledger.get("qualities", [])
        if cap_blocks_copy_only_score_lift(str(row.get("capClass")))
    ]

    changelog = CHANGELOG.read_text(encoding="utf-8")
    round_sections = re.split(r"(?=^## \d{4}-\d{2}-\d{2} - Score lift round )", changelog, flags=re.MULTILINE)

    claim_patterns = [
        re.compile(r"score\s+(?:moves|moved|increase|raised|lifts)", re.IGNORECASE),
        re.compile(r"\d+\s*→\s*\d+"),
        re.compile(r"headline\s+\(A\)", re.IGNORECASE),
    ]

    for section in round_sections:
        header = section.splitlines()[:1]
        if not header or "Score lift round" not in header[0]:
            continue

        round_match = re.search(r"Score lift round (\d+)", header[0])
        if not round_match:
            continue

        round_number = int(round_match.group(1))
        if round_number < 52:
            continue

        for quality_name in blocked_names:
            if quality_name not in section:
                continue

            if any(pattern.search(section) for pattern in claim_patterns):
                errors.append(
                    f"score lift round {round_number} may claim desk movement on cap-blocked quality {quality_name}"
                )

    return errors


def main() -> int:
    errors: list[str] = []
    errors.extend(check_ledger_matches_anchor())
    errors.extend(check_substrate_packet())
    errors.extend(check_receipt_slots_empty())
    errors.extend(check_score_lift_changelog_claims())

    if errors:
        for message in errors:
            print(f"::error::{message}", file=sys.stderr)
        return 1

    print("forty-seven-quality score-unblock guards: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())