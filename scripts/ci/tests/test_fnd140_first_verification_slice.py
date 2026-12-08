"""First product verification slice: three worlds from FND140_CONDITIONAL_RISK_ACCEPTANCE.md."""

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

SLICE_WORLDS = ("control-loss", "expanded-surface", "quiet-expiry")


def load_suite_expectations() -> dict[str, dict[int, dict]]:
    suite = json.loads(SUITE.read_text(encoding="utf-8"))
    expectations: dict[str, dict[int, dict]] = {}
    for world in suite["worlds"]:
        world_id = world["id"]
        if world_id not in SLICE_WORLDS:
            continue
        expectations[world_id] = {}
        for checkpoint in world["checkpoints"]:
            expectations[world_id][checkpoint["at"]] = checkpoint["expected"]
    return expectations


def find_checkpoint(receipt: dict, world_id: str, at: int) -> dict:
    for world in receipt["worlds"]:
        if world["worldId"] != world_id:
            continue
        for checkpoint in world["checkpoints"]:
            if checkpoint["at"] == at:
                return checkpoint
    raise AssertionError(f"Missing checkpoint {world_id} at {at}")


class Fnd140FirstVerificationSliceTests(unittest.TestCase):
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
        cls.expectations = load_suite_expectations()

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

    def assert_checkpoint_matches_suite(self, receipt: dict, world_id: str, at: int) -> None:
        checkpoint = find_checkpoint(receipt, world_id, at)
        expected = self.expectations[world_id][at]
        for waiver_id, state in expected["states"].items():
            decision = checkpoint["decisions"][waiver_id]
            self.assertEqual(state, decision["state"], f"{world_id}@{at}/{waiver_id} state")
            self.assertEqual(state == "covered", decision["suppressed"], f"{world_id}@{at}/{waiver_id} suppressed")
        self.assertEqual(sorted(expected["reviews"]), sorted(checkpoint["reviews"]))
        self.assertEqual(sorted(expected["notices"]), sorted(checkpoint["notices"]))

    def test_three_world_slice_full_and_incremental(self):
        cases = [
            ("control-loss", [0, 2, 3]),
            ("expanded-surface", [0, 4]),
            ("quiet-expiry", [0, 4, 5, 6]),
        ]
        for mode in ("full", "incremental"):
            receipt = self.receipt("ArchLucid", mode)
            for world_id, ticks in cases:
                for at in ticks:
                    with self.subTest(mode=mode, world=world_id, at=at):
                        self.assert_checkpoint_matches_suite(receipt, world_id, at)


if __name__ == "__main__":
    unittest.main()