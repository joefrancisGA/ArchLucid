"""ArchLucid incremental receipts must match full receipts at every checkpoint."""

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


def index_checkpoints(receipt: dict) -> dict[str, dict[int, dict]]:
    indexed: dict[str, dict[int, dict]] = {}
    for world in receipt["worlds"]:
        world_id = world["worldId"]
        indexed[world_id] = {}
        for checkpoint in world["checkpoints"]:
            indexed[world_id][checkpoint["at"]] = checkpoint
    return indexed


class Fnd140IncrementalMatchesFullTests(unittest.TestCase):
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

    def receipt(self, mode: str) -> dict:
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
                "ArchLucid",
                "--mode",
                mode,
            ],
            check=True,
            capture_output=True,
        )
        produced = subprocess.run(
            ["dotnet", str(self.dll), SUITE_PIN, "ArchLucid"],
            input=request.stdout,
            check=True,
            capture_output=True,
        )
        return json.loads(produced.stdout.decode("utf-8"))

    def test_incremental_decisions_match_full_at_each_checkpoint(self):
        full = index_checkpoints(self.receipt("full"))
        incremental = index_checkpoints(self.receipt("incremental"))
        self.assertEqual(set(full), set(incremental))
        for world_id in full:
            self.assertEqual(set(full[world_id]), set(incremental[world_id]))
            for at, full_checkpoint in full[world_id].items():
                incremental_checkpoint = incremental[world_id][at]
                with self.subTest(world=world_id, at=at):
                    self.assertEqual(full_checkpoint["decisions"], incremental_checkpoint["decisions"])
                    self.assertEqual(full_checkpoint["reviews"], incremental_checkpoint["reviews"])
                    self.assertEqual(full_checkpoint["notices"], incremental_checkpoint["notices"])


if __name__ == "__main__":
    unittest.main()