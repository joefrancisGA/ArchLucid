#!/usr/bin/env python3
"""Compare two FND-129 count-only receipts for the same pinned synthetic request."""

import argparse
from pathlib import Path
import sys

import evaluate_cumulative_posture_replay as replay
import paired_engine_evaluation as wire

WORLD = "loss-duplicate-late-and-negative-dependency"
GRADUAL = "six-month-gradual-deterioration"
WORLD_SHAPES = {
    WORLD: ((0, 1, 2, 3, 4), 1),
    GRADUAL: ((0, 30, 60, 90, 120, 150, 180), 6),
}
METRIC = "distinct-modeled-asset-count"
MAX_RECEIPT_BYTES = 8 * 1024
PRODUCTS = ("ArchLucid", "SecureNow")


def read_counts(raw, expected_digest, request, world_id=WORLD):
    replay.check(world_id in WORLD_SHAPES, "unsupported count receipt world")
    days, maximum = WORLD_SHAPES[world_id]
    product = request["product"]
    replay.check(len(raw) <= MAX_RECEIPT_BYTES, f"{product}: count receipt too large")
    replay.check(wire.DIGEST.fullmatch(expected_digest) is not None and wire.sha(raw) == expected_digest,
                 f"{product}: receipt SHA-256 mismatch")
    receipt = wire.decode(raw, product)
    replay.versioned(receipt, "scope product worldId metric releaseSha suiteSha256 requestSha256 checkpoints", product)
    expected = {
        "scope": request["scope"], "product": product, "worldId": world_id, "metric": METRIC,
        "releaseSha": request["releaseSha"], "suiteSha256": request["suiteSha256"],
    }
    replay.check(all(receipt[name] == value for name, value in expected.items()),
                 f"{product}: scope, product, metric or revision pin mismatch")
    # The request CLI prints canonical ASCII plus a platform line ending. Hash the entire
    # request envelope, not just the advertised suite pin or the selected world.
    canonical = wire.canonical(request)
    replay.check(receipt["requestSha256"] in {wire.sha(canonical + ending) for ending in (b"\n", b"\r\n")},
                 f"{product}: request SHA-256 does not identify the pinned canonical request")
    rows = wire._rows(receipt["checkpoints"], len(days), f"{product}: checkpoints")
    required = "five" if world_id == WORLD else "seven"
    replay.check(len(rows) == len(days), f"{product}: all {required} checkpoints are required")
    counts = []
    for day, row in zip(days, rows, strict=True):
        replay.shape(row, "day distinctModeledAssetCount", f"{product}: checkpoint")
        replay.integer(row["day"], day, day, f"{product}: checkpoint day")
        label = "single modeled asset count" if world_id == WORLD else "modeled asset count"
        replay.integer(row["distinctModeledAssetCount"], 0, maximum, f"{product}: {label}")
        counts.append(row["distinctModeledAssetCount"])
    return counts


def compare(suite, suite_pin, revision, receipts, world_id=WORLD):
    replay.check(world_id in WORLD_SHAPES, "unsupported count receipt world")
    days, _ = WORLD_SHAPES[world_id]
    counts = [read_counts(*receipts[product], replay.request(suite, suite_pin, revision, product), world_id)
              for product in PRODUCTS]
    checkpoints = [
        {"day": day, "archLucidCount": arch, "secureNowCount": secure, "agreed": arch == secure}
        for day, arch, secure in zip(days, *counts, strict=True)
    ]
    return {
        "schemaVersion": 1, "scope": replay.SCOPE, "worldId": world_id, "metric": METRIC,
        "suiteSha256": suite_pin, "releaseSha": revision,
        "receiptSha256": {product: receipts[product][1] for product in PRODUCTS},
        "status": "pass" if all(row["agreed"] for row in checkpoints) else "blocked",
        "checkpoints": checkpoints, "promotionAuthorized": False,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    parser.add_argument("--world", choices=WORLD_SHAPES, default=WORLD)
    parser.add_argument("--archlucid-receipt", required=True, nargs=2, metavar=("PATH", "SHA256"))
    parser.add_argument("--securenow-receipt", required=True, nargs=2, metavar=("PATH", "SHA256"))
    args = parser.parse_args()
    try:
        receipts = {}
        for product, (path, digest) in zip(PRODUCTS, (args.archlucid_receipt, args.securenow_receipt), strict=True):
            with Path(path).open("rb") as handle:
                receipts[product] = (handle.read(MAX_RECEIPT_BYTES + 1), digest)
        result = compare(wire.read(args.suite), args.suite_sha256, args.release_sha, receipts, args.world)
        print(wire.canonical(result).decode("ascii"))
        return 0 if result["status"] == "pass" else 1
    except (OSError, ValueError, TypeError, OverflowError) as error:
        print(f"Invalid FND-129 count evidence: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
