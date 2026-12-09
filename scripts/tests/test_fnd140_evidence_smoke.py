"""Smoke: committed FND-140 evidence manifest exists and references four receipts."""

import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
if str(ROOT / "scripts/ci/tests") not in sys.path:
    sys.path.insert(0, str(ROOT / "scripts/ci/tests"))

from fnd140_receipt_test_support import EVIDENCE_ROOT, LATEST_POINTER, load_latest_evidence_dir  # noqa: E402


class Fnd140EvidenceSmokeTests(unittest.TestCase):
    def test_latest_pointer_and_manifest_have_four_receipt_pins(self):
        self.assertTrue(LATEST_POINTER.is_file(), "docs/assurance/evidence/fnd140/LATEST is required")
        pinned = LATEST_POINTER.read_text(encoding="utf-8").strip()
        self.assertEqual(40, len(pinned))
        evidence_dir = load_latest_evidence_dir()
        self.assertEqual(EVIDENCE_ROOT / pinned, evidence_dir)
        manifest = json.loads((evidence_dir / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual("fnd140-synthetic-risk-acceptance", manifest["scope"])
        self.assertEqual("pass", manifest["oracleCompareStatus"])
        self.assertEqual(pinned, manifest["releaseSha"])
        pins = manifest["receiptSha256"]
        for key in (
            "ArchLucid:full",
            "ArchLucid:incremental",
            "SecureNow:full",
            "SecureNow:incremental",
        ):
            self.assertEqual(64, len(pins[key]))


if __name__ == "__main__":
    unittest.main()