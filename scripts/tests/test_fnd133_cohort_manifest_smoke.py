#!/usr/bin/env python3
"""Smoke: pinned FND-133 cohort enrollment manifest structure."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "tests" / "assurance" / "fnd133" / "cohort-enrollment-manifest.json"


class Fnd133CohortManifestSmokeTests(unittest.TestCase):
    def test_manifest_pins_allowlist_and_policy_pin_expectations(self) -> None:
        document = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        self.assertGreaterEqual(len(document["allowlistedTargets"]), 1)
        rows = document["expectedPassRows"]
        self.assertGreaterEqual(len(rows), 3)
        ids = {row["id"] for row in rows}
        self.assertIn("policy-pin-drift", ids)
        for row in rows:
            expect = row["expect"]
            self.assertIn("coalescingPreviewAuthorized", expect)
            self.assertIn("reason", expect)
            self.assertEqual(row["preview"], "WouldCoalesce")


if __name__ == "__main__":
    unittest.main()