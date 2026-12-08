#!/usr/bin/env python3
"""FND-122: pinned JSON fixtures (rollback, preflight, approval catalog)."""

import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/tests"))

from fnd_offline_oracle_schema_guard import assert_supported_schema  # noqa: E402
CONTROLS_PATH = ROOT / "tests/assurance/fnd122/rollback-readiness-negative-controls.json"
EVALUATOR_PATH = ROOT / "tests/assurance/fnd122/rollback-readiness-evaluator-cases.json"
PREFLIGHT_PATH = ROOT / "tests/assurance/fnd122/operational-plan-preflight-oracle-cases.json"
APPROVAL_PATH = ROOT / "tests/assurance/fnd122/operational-plan-approval-scenarios.json"
HOST_DEFECTS_PATH = ROOT / "tests/assurance/fnd122/host-review-authority-defects.json"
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
        assert_supported_schema(document)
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
        assert_supported_schema(document)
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


    def test_preflight_oracle_schema_and_ids(self) -> None:
        document = json.loads(PREFLIGHT_PATH.read_text(encoding="utf-8"))
        assert_supported_schema(document)
        ids: set[str] = set()
        for case_row in document["cases"]:
            case_id = case_row["id"]
            self.assertNotIn(case_id, ids)
            ids.add(case_id)
            self.assertIn("mutation", case_row)
            self.assertIn("state", case_row["expect"])
            self.assertIn("authorizesExecution", case_row["expect"])
            self.assertFalse(case_row["expect"]["authorizesExecution"], msg=case_id)

        pairing = PAIRING_PATH.read_text(encoding="utf-8")
        for case_id in ids:
            self.assertIn(f"`{case_id}`", pairing, msg=f"ASSURANCE_PAIRING.md missing preflight '{case_id}'")

    def test_approval_scenario_catalog_schema(self) -> None:
        document = json.loads(APPROVAL_PATH.read_text(encoding="utf-8"))
        assert_supported_schema(document)
        ids: set[str] = set()
        for scenario in document["scenarios"]:
            scenario_id = scenario["id"]
            self.assertNotIn(scenario_id, ids)
            ids.add(scenario_id)
            expect = scenario["expect"]
            self.assertIn("succeeded", expect)
            self.assertIn("persistsApprovalReceipt", expect)
            if expect.get("succeeded"):
                self.assertFalse(expect.get("authorizesExecution", False), scenario_id)

        pairing = PAIRING_PATH.read_text(encoding="utf-8")
        for scenario_id in ids:
            self.assertIn(f"`{scenario_id}`", pairing, msg=f"ASSURANCE_PAIRING.md missing approval '{scenario_id}'")


    def test_host_review_authority_defect_catalog(self) -> None:
        document = json.loads(HOST_DEFECTS_PATH.read_text(encoding="utf-8"))
        assert_supported_schema(document)
        ids: set[str] = set()
        for row in document["defects"]:
            defect_id = row["id"]
            self.assertNotIn(defect_id, ids)
            ids.add(defect_id)
        self.assertEqual(7, len(ids))

        pairing = PAIRING_PATH.read_text(encoding="utf-8")
        for defect_id in ids:
            self.assertIn(f"`{defect_id}`", pairing, msg=f"ASSURANCE_PAIRING.md missing host defect '{defect_id}'")


if __name__ == "__main__":
    unittest.main()