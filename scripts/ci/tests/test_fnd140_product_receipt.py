"""CI: FND-140 product receipt producer must match the independent waiver-worlds oracle."""

import hashlib
import json
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HARNESS = ROOT / "scripts" / "assurance" / "evaluate_conditional_risk_acceptance.py"
SUITE = ROOT / "tests" / "assurance" / "fnd140" / "waiver-worlds.json"
SUITE_PIN = "53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931"
PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"
REVISION = subprocess.run(
    ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
    check=True,
    capture_output=True,
    text=True,
).stdout.strip()


def digest(document):
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd140ProductReceiptTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        subprocess.run(
            [
                "dotnet",
                "build",
                str(PROJECT),
                "-c",
                "Release",
                f"-p:EngineRevision={REVISION}",
            ],
            cwd=ROOT,
            check=True,
            capture_output=True,
        )
        cls.dll = (
            ROOT
            / "scripts/assurance/fnd140-conditional-receipt/bin/Release/net10.0/ArchLucidConditionalRiskReceipt.dll"
        )

    def receipt(self, product, mode):
        request = subprocess.run(
            [
                "python3",
                str(HARNESS),
                "--suite",
                str(SUITE),
                "--suite-sha256",
                SUITE_PIN,
                "--release-sha",
                REVISION,
                "request",
                "--product",
                product,
                "--mode",
                mode,
            ],
            check=True,
            capture_output=True,
        )
        produced = subprocess.run(
            ["dotnet", str(self.dll), SUITE_PIN, product],
            input=request.stdout,
            check=True,
            capture_output=True,
        )
        return json.loads(produced.stdout.decode("utf-8"))

    def test_four_product_receipts_match_reviewed_expectations(self):
        receipts = []
        args = [
            "python3",
            str(HARNESS),
            "--suite",
            str(SUITE),
            "--suite-sha256",
            SUITE_PIN,
            "--release-sha",
            REVISION,
            "compare",
        ]
        for product in ("ArchLucid", "SecureNow"):
            for mode in ("full", "incremental"):
                document = self.receipt(product, mode)
                receipts.append((document, digest(document)))

        with tempfile.TemporaryDirectory() as temp:
            for (document, pin), name in zip(
                receipts,
                (
                    "ArchLucid-full",
                    "ArchLucid-incremental",
                    "SecureNow-full",
                    "SecureNow-incremental",
                ),
            ):
                path = Path(temp) / f"{name}.json"
                path.write_text(
                    json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True),
                    encoding="ascii",
                )
                args.extend(["--receipt", str(path), pin])

            compared = subprocess.run(args, check=True, capture_output=True)
        report = json.loads(compared.stdout.decode("utf-8"))
        self.assertEqual("pass", report["status"])
        self.assertEqual(4, len(report["runs"]))
        self.assertFalse(report["promotionAuthorized"])


if __name__ == "__main__":
    unittest.main()