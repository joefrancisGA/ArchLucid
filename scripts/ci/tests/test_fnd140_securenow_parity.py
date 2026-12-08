"""SecureNow receipts must match ArchLucid for the same harness request (shared boundary)."""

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
RELEASE = subprocess.run(
    ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
    check=True,
    capture_output=True,
    text=True,
).stdout.strip()


def digest(document: object) -> str:
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd140SecureNowParityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        subprocess.run(
            ["dotnet", "build", str(PROJECT), "-c", "Release", f"-p:EngineRevision={RELEASE}"],
            cwd=ROOT,
            check=True,
            capture_output=True,
        )
        cls.dll = (
            ROOT
            / "scripts/assurance/fnd140-conditional-receipt/bin/Release/net10.0/ArchLucidConditionalRiskReceipt.dll"
        )

    def receipt(self, product: str, mode: str) -> dict:
        request = subprocess.run(
            [
                "python3",
                str(HARNESS),
                "--suite",
                str(SUITE),
                "--suite-sha256",
                SUITE_PIN,
                "--release-sha",
                RELEASE,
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

    def test_securenow_matches_archlucid_except_product_label(self):
        for mode in ("full", "incremental"):
            archlucid = self.receipt("ArchLucid", mode)
            securenow = self.receipt("SecureNow", mode)
            securenow["product"] = "ArchLucid"
            self.assertEqual(digest(archlucid), digest(securenow), mode)


if __name__ == "__main__":
    unittest.main()