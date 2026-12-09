"""Original approval digests must not change across checkpoints in product receipts."""

import json
import sys
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd140_receipt_test_support import (
    build_receipt_project,
    harness_request,
    produce_receipt,
    release_sha,
)


class Fnd140ApprovalDigestImmutableTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.release = release_sha()
        cls.dll = build_receipt_project(cls.release)

    def receipt(self, mode: str) -> dict:
        raw = produce_receipt(self.dll, "ArchLucid", harness_request(self.release, "ArchLucid", mode))
        return json.loads(raw.decode("utf-8"))

    def test_approval_sha256_stable_per_waiver_across_checkpoints(self):
        for mode in ("full", "incremental"):
            receipt = self.receipt(mode)
            for world in receipt["worlds"]:
                per_waiver: dict[str, set[str]] = {}
                for checkpoint in world["checkpoints"]:
                    for waiver_id, decision in checkpoint["decisions"].items():
                        digest = decision["approvalSha256"]
                        per_waiver.setdefault(waiver_id, set()).add(digest)
                for waiver_id, digests in per_waiver.items():
                    with self.subTest(mode=mode, world=world["worldId"], waiver=waiver_id):
                        self.assertEqual(1, len(digests), f"approvalSha256 drift: {digests}")


if __name__ == "__main__":
    unittest.main()