#!/usr/bin/env python3
"""FND-122: rollback readiness JSON fixtures (controls + evaluator oracle)."""

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CONTROLS_PATH = ROOT / "tests/assurance/fnd122/rollback-readiness-negative-controls.json"
EVALUATOR_PATH = ROOT / "tests/assurance/fnd122/rollback-readiness-evaluator-cases.json"
PAIRING_PATH = ROOT / "tests/assurance/fnd122/ASSURANCE_PAIRING.md"

CONTROL_EXPECT_KEYS = {
    "dossierRecoveryEstablished",
    "timingAndRollbackReady",
    "honestyHolds",
}
EVALUATOR_EXPECT_KEYS = {"window", "rollback", "timingAndRollbackReady"}


class Fnd122RollbackHonestySmokeTests(unittest.TestCase):
    def test_negative_controls_schema_and_ids(self) -> None:
        document = json.loads(CONTROLS_PATH.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        ids: set[str] = set()
        for control in document["controls"]:
            control_id = control["id"]
            self.assertNotIn(control_id, ids)
            ids.add(control_id)
            for key in CONTROL_EXPECT_KEYS:
                self.assertIn(key, control["expect"], msg=f"Control '{control_id}' missing expect.{key}")

        pairing = PAIRING_PATH.read_text(encoding="utf-8")
        for control_id in ids:
            self.assertIn(f"`{control_id}`", pairing, msg=f"ASSURANCE_PAIRING.md missing control '{control_id}'")

    def test_evaluator_oracle_schema_and_ids(self) -> None:
        document = json.loads(EVALUATOR_PATH.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        self.assertIn("planningStartUtc", document)
        ids: set[str] = set()
        for case_row in document["cases"]:
            case_id = case_row["id"]
            self.assertNotIn(case_id, ids)
            ids.add(case_id)
            self.assertIsInstance(case_row["variant"], str)
            for key in EVALUATOR_EXPECT_KEYS:
                self.assertIn(key, case_row["expect"], msg=f"Case '{case_id}' missing expect.{key}")

        pairing = PAIRING_PATH.read_text(encoding="utf-8")
        for case_id in ids:
            self.assertIn(f"`{case_id}`", pairing, msg=f"ASSURANCE_PAIRING.md missing case '{case_id}'")


if __name__ == "__main__":
    unittest.main()