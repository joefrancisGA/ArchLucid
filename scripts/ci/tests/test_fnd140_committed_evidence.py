"""Replay committed FND-140 receipt pins and oracle compare."""

import hashlib
import json
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HARNESS = ROOT / "scripts/assurance/evaluate_conditional_risk_acceptance.py"
SUITE = ROOT / "tests/assurance/fnd140/waiver-worlds.json"
SUITE_PIN = "53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931"
PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"
EVIDENCE_ROOT = ROOT / "docs/assurance/evidence/fnd140"


def digest(document: object) -> str:
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd140CommittedEvidenceTests(unittest.TestCase):
    def test_committed_receipt_pins_replay(self):
        manifest_paths = list(EVIDENCE_ROOT.glob("*/manifest.json"))
        self.assertGreaterEqual(len(manifest_paths), 1, "Expected at least one committed FND-140 evidence manifest.")
        latest_manifest = max(manifest_paths, key=lambda path: path.parent.stat().st_mtime)
        manifest = json.loads(latest_manifest.read_text(encoding="utf-8"))
        self.assertEqual("pass", manifest["oracleCompareStatus"])
        release = manifest["releaseSha"]
        evidence_dir = latest_manifest.parent
        pins = manifest["receiptSha256"]

        subprocess.run(
            ["dotnet", "build", str(PROJECT), "-c", "Release", f"-p:EngineRevision={release}"],
            cwd=ROOT,
            check=True,
            capture_output=True,
        )
        dll = (
            ROOT
            / "scripts/assurance/fnd140-conditional-receipt/bin/Release/net10.0/ArchLucidConditionalRiskReceipt.dll"
        )

        args = [
            "python3",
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
                request = subprocess.run(
                    [
                        "python3",
                        str(HARNESS),
                        "--suite",
                        str(SUITE),
                        "--suite-sha256",
                        SUITE_PIN,
                        "--release-sha",
                        release,
                        "request",
                        "--product",
                        product,
                        "--mode",
                        mode,
                    ],
                    check=True,
                    capture_output=True,
                )
                replayed = subprocess.run(
                    ["dotnet", str(dll), SUITE_PIN, product],
                    input=request.stdout,
                    check=True,
                    capture_output=True,
                )
                document = json.loads(replayed.stdout.decode("utf-8"))
                self.assertEqual(pins[label], digest(document))
                path = evidence_dir / "receipts" / f"{product}-{mode}-receipt.json"
                self.assertEqual(pins[label], digest(json.loads(path.read_text(encoding="utf-8"))))
                args.extend(["--receipt", str(path), pins[label]])

        compared = subprocess.run(args, check=True, capture_output=True, text=True)
        report = json.loads(compared.stdout)
        self.assertEqual("pass", report["status"])


if __name__ == "__main__":
    unittest.main()