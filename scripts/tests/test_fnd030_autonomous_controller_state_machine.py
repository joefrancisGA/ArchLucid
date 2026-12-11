"""FND-030 autonomous controller state machine contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
CONTROLLER_BASE = ROOT / "schemas" / "architecture" / "autonomous-controller-state-machine"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
CONTROLLER_MODULE = ROOT / "scripts" / "integration" / "fnd030_autonomous_controller_state_machine.py"


def _load_controller():
    spec = importlib.util.spec_from_file_location(
        "fnd030_autonomous_controller_state_machine", CONTROLLER_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


controller_mod = _load_controller()


class AutonomousControllerStateMachineSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((CONTROLLER_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = controller_mod.build_sample_offline_fixture_controller(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["cycleCount"], 3)
        self.assertTrue(document["simulationOnly"])
        self.assertEqual(document["authorityBounds"]["autonomyTier"], "stage_only")

    def test_authority_exceeded_cycle_detected(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = controller_mod.build_sample_offline_fixture_controller(declared)
        exceeded = [
            row for row in document["controllerCycles"] if row["cycleIntegrityStatus"] == "authority_exceeded"
        ]
        self.assertEqual(len(exceeded), 1)

    def test_blocked_executor_intent_detected(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = controller_mod.build_sample_offline_fixture_controller(declared)
        blocked = [
            row for row in document["controllerCycles"] if row["cycleIntegrityStatus"] == "blocked_executor_intent"
        ]
        self.assertEqual(len(blocked), 1)
        self.assertEqual(blocked[0]["cycleId"], "cycle:paused-second-intent")

    def test_idempotency_keys_counted(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = controller_mod.build_sample_offline_fixture_controller(declared)
        self.assertEqual(document["summary"]["idempotencyKeyCount"], 10)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (CONTROLLER_BASE / "fixtures" / "invalid-missing-authority-bounds.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()