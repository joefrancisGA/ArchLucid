"""Every waiver-world checkpoint must match suite expectations in ArchLucid receipts."""

import json
import sys
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd140_receipt_test_support import SUITE, build_receipt_project, receipt_document, release_sha  # noqa: E402


def load_suite_expectations() -> dict[str, dict[int, dict]]:
    suite = json.loads(SUITE.read_text(encoding="utf-8"))
    expectations: dict[str, dict[int, dict]] = {}
    for world in suite["worlds"]:
        world_id = world["id"]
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


class Fnd140AllWorldsCheckpointTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.release = release_sha()
        cls.dll = build_receipt_project(cls.release)
        cls.expectations = load_suite_expectations()

    def assert_checkpoint_matches_suite(self, receipt: dict, world_id: str, at: int) -> None:
        checkpoint = find_checkpoint(receipt, world_id, at)
        expected = self.expectations[world_id][at]
        for waiver_id, state in expected["states"].items():
            decision = checkpoint["decisions"][waiver_id]
            self.assertEqual(state, decision["state"], f"{world_id}@{at}/{waiver_id} state")
            self.assertEqual(state == "covered", decision["suppressed"], f"{world_id}@{at}/{waiver_id} suppressed")
        self.assertEqual(sorted(expected["reviews"]), sorted(checkpoint["reviews"]))
        self.assertEqual(sorted(expected["notices"]), sorted(checkpoint["notices"]))

    def test_all_worlds_full_and_incremental(self):
        for mode in ("full", "incremental"):
            receipt = receipt_document(self.release, "ArchLucid", mode, self.dll)
            for world_id, ticks in self.expectations.items():
                for at in ticks:
                    with self.subTest(mode=mode, world=world_id, at=at):
                        self.assert_checkpoint_matches_suite(receipt, world_id, at)


if __name__ == "__main__":
    unittest.main()