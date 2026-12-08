"""Smoke: committed FND-140 evidence manifest exists and references four receipts."""

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "docs/assurance/evidence/fnd140"


class Fnd140EvidenceSmokeTests(unittest.TestCase):
    def test_latest_manifest_has_four_receipt_pins(self):
        manifest_paths = list(EVIDENCE.glob("*/manifest.json"))
        self.assertTrue(manifest_paths, "docs/assurance/evidence/fnd140/<sha>/manifest.json is required")
        # Selecting by directory mtime alone is not stable under typical git checkouts
        # (many entries can share the same mtime). Break ties deterministically by path.
        latest = max(
            manifest_paths,
            key=lambda path: (path.parent.stat().st_mtime, str(path.parent)),
        )
        manifest = json.loads(latest.read_text(encoding="utf-8"))
        self.assertEqual("fnd140-synthetic-risk-acceptance", manifest["scope"])
        self.assertEqual("pass", manifest["oracleCompareStatus"])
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