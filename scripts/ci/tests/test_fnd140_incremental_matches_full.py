"""ArchLucid incremental receipts must match full receipts at every checkpoint."""

import sys
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd140_receipt_test_support import build_receipt_project, receipt_document, release_sha  # noqa: E402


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
        cls.release = release_sha()
        cls.dll = build_receipt_project(cls.release)

    def test_incremental_decisions_match_full_at_each_checkpoint(self):
        full = index_checkpoints(receipt_document(self.release, "ArchLucid", "full", self.dll))
        incremental = index_checkpoints(receipt_document(self.release, "ArchLucid", "incremental", self.dll))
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