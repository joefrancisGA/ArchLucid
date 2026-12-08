"""SecureNow receipts must match ArchLucid for the same harness request (shared boundary)."""

import hashlib
import json
import sys
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd140_receipt_test_support import build_receipt_project, receipt_document, release_sha  # noqa: E402


def digest(document: object) -> str:
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd140SecureNowParityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.release = release_sha()
        cls.dll = build_receipt_project(cls.release)

    def test_securenow_matches_archlucid_except_product_label(self):
        for mode in ("full", "incremental"):
            archlucid = receipt_document(self.release, "ArchLucid", mode, self.dll)
            securenow = receipt_document(self.release, "SecureNow", mode, self.dll)
            securenow["product"] = "ArchLucid"
            self.assertEqual(digest(archlucid), digest(securenow), mode)


if __name__ == "__main__":
    unittest.main()