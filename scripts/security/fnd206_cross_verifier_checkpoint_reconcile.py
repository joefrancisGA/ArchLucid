#!/usr/bin/env python3
"""FND-206 cross-verifier signed checkpoint reconciliation (evaluation harness only)."""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any


def reconcile_observations(
    left: dict[str, Any],
    right: dict[str, Any],
    *,
    journal_identity: str,
) -> dict[str, Any]:
    """Compare two authenticated observations for the same journal identity."""
    left_journal = left.get("journalIdentity")
    right_journal = right.get("journalIdentity")

    if left_journal != journal_identity or right_journal != journal_identity:
        return {
            "outcome": "scope_mismatch",
            "agreement": "unverified",
            "detail": "observations are not for the same journal identity",
        }

    left_seq = int(left["sequence"])
    right_seq = int(right["sequence"])
    left_digest = str(left["headSha256"]).lower()
    right_digest = str(right["headSha256"]).lower()

    if left_seq == right_seq:
        if left_digest == right_digest:
            return {"outcome": "same_sequence_match", "agreement": "verified", "sequence": left_seq}

        return {
            "outcome": "fork_alert",
            "agreement": "fork_detected",
            "sequence": left_seq,
            "leftDigest": left_digest,
            "rightDigest": right_digest,
        }

    earlier, later = (left, right) if left_seq < right_seq else (right, left)
    if str(later.get("previousSha256", "")).lower() != str(earlier["headSha256"]).lower():
        return {
            "outcome": "incompatible_ancestry",
            "agreement": "fork_detected",
            "earlierSequence": int(earlier["sequence"]),
            "laterSequence": int(later["sequence"]),
        }

    return {
        "outcome": "extension_verified",
        "agreement": "verified",
        "earlierSequence": int(earlier["sequence"]),
        "laterSequence": int(later["sequence"]),
    }


def load_observation(path: Path) -> dict[str, Any]:
    return json.loads(path.read_text(encoding="utf-8"))


def main() -> None:
    import argparse

    parser = argparse.ArgumentParser()
    parser.add_argument("left")
    parser.add_argument("right")
    parser.add_argument("--journal-identity", required=True)
    args = parser.parse_args()
    result = reconcile_observations(
        load_observation(Path(args.left)),
        load_observation(Path(args.right)),
        journal_identity=args.journal_identity,
    )
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()