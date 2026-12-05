"""Validates the FND-178 cohort manifest shape (offline; no cohort data required yet)."""
import json
import unittest
from pathlib import Path

MANIFEST = Path(__file__).resolve().parents[2] / "assurance/regression-evidence/fnd178-finding-identity-cohort.json"


class Fnd178CohortManifestTests(unittest.TestCase):
    def test_manifest_is_well_formed(self):
        doc = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(doc["schemaVersion"], "fnd178-cohort/v1")
        self.assertIn(doc["status"], {"template", "authorized"})
        self.assertIsInstance(doc["cohorts"], list)


if __name__ == "__main__":
    unittest.main()