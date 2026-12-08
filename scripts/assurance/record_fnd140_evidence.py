#!/usr/bin/env python3
"""Record committed FND-140 product receipt evidence for a release SHA."""

import hashlib
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SUITE = ROOT / "tests/assurance/fnd140/waiver-worlds.json"
SUITE_PIN = "53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931"
HARNESS = ROOT / "scripts/assurance/evaluate_conditional_risk_acceptance.py"
GENERATE = ROOT / "scripts/assurance/generate_fnd140_product_receipts.sh"


def digest(document: object) -> str:
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


def main() -> int:
    release = subprocess.run(
        ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.strip()
    out_dir = ROOT / "docs/assurance/evidence/fnd140" / release
    out_dir.mkdir(parents=True, exist_ok=True)

    env = {**dict(**__import__("os").environ), "REVISION": release, "OUT_DIR": str(out_dir / "receipts")}
    subprocess.run(["bash", str(GENERATE)], cwd=ROOT, check=True, env=env)

    pins = {}
    args = [
        sys.executable,
        str(HARNESS),
        "--suite",
        str(SUITE),
        "--suite-sha256",
        SUITE_PIN,
        "--release-sha",
        release,
        "compare",
    ]
    for product in ("ArchLucid", "SecureNow"):
        for mode in ("full", "incremental"):
            label = f"{product}:{mode}"
            path = out_dir / "receipts" / f"{product}-{mode}-receipt.json"
            document = json.loads(path.read_text(encoding="utf-8"))
            pin = digest(document)
            pins[label] = pin
            args.extend(["--receipt", str(path), pin])

    compared = subprocess.run(args, check=True, capture_output=True, text=True)
    report = json.loads(compared.stdout)
    manifest = {
        "schemaVersion": 1,
        "scope": "fnd140-synthetic-risk-acceptance",
        "suiteSha256": SUITE_PIN,
        "releaseSha": release,
        "receiptSha256": pins,
        "oracleCompareStatus": report["status"],
        "promotionAuthorized": report["promotionAuthorized"],
        "receiptProducer": "Fnd140-ConditionalRiskAcceptance-v1",
        "archlucidBoundary": "Fnd140ProductReceiptEvaluator",
        "secureNowBoundary": "SecureNow.ConditionalRiskAcceptance.Fnd138Fnd139SharedBoundary.v1",
    }
    latest_pointer = ROOT / "docs/assurance/evidence/fnd140/LATEST"
    latest_pointer.write_text(release + "\n", encoding="utf-8")
    (out_dir / "manifest.json").write_text(
        json.dumps(manifest, indent=2, sort_keys=True) + "\n",
        encoding="utf-8",
    )
    (out_dir / "comparison.json").write_text(compared.stdout if compared.stdout.endswith("\n") else compared.stdout + "\n")
    print(json.dumps(manifest, indent=2, sort_keys=True))
    return 0 if report["status"] == "pass" else 1


if __name__ == "__main__":
    sys.exit(main())