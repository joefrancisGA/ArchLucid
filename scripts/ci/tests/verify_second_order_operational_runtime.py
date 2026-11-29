"""Verify FND-150's supported contingency projections through the existing FND-123 binary."""

import argparse
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_second_order_risk as second_order
from test_evaluate_second_order_risk import FILE, PIN, REVISION

BATCH_SIZE = 32  # Existing FND-123 process limit.


def verify(dotnet, assembly):
    _, _, projections = second_order.prepare(second_order.wire.read(FILE), PIN)
    second_order.rules.require(projections, "no native scenarios")
    for start in range(0, len(projections), BATCH_SIZE):
        batch = projections[start:start + BATCH_SIZE]
        raw = second_order.wire.canonical({"schemaVersion": 1, "scope": "fnd123-synthetic-operations",
                                          "releaseSha": REVISION, "suiteSha256": PIN, "nonce": f"{start:064x}",
                                          "cases": [case for case, _ in batch]})
        process = subprocess.run([dotnet, assembly], input=raw, capture_output=True, timeout=20, check=True)
        decoded = second_order.wire.decode(process.stdout, "native response")
        second_order.rules.fields(decoded, "schemaVersion requestSha256 cases", "native response")
        second_order.wire._version(decoded["schemaVersion"], "native response")
        second_order.rules.require(decoded["requestSha256"] == second_order.wire.sha(raw), "native request digest mismatch")
        expected = {case["caseId"]: value for case, value in batch}
        rows = second_order.rules.seq(decoded["cases"], BATCH_SIZE, "native cases")
        second_order.rules.require(len(rows) == len(batch), "native case count mismatch")
        seen = set()
        for row in rows:
            second_order.rules.fields(row, "caseId impact", "native case")
            key = second_order.rules.token(row["caseId"], "native case id")
            second_order.rules.require(key in expected and key not in seen, "unknown or duplicate native case")
            second_order.rules.require(row["impact"] == expected[key], "native contingency disagrees with oracle: " + key)
            seen.add(key)
    return len(projections)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", required=True, type=Path)
    parser.add_argument("--assembly", required=True, type=Path)
    args = parser.parse_args()
    count = verify(args.dotnet.resolve(strict=True), args.assembly.resolve(strict=True))
    print(f"{count} scope-pinned contingency cases matched the existing .NET operational evaluator.")
