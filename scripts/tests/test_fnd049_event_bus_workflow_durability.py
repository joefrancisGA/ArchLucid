"""FND-049 event bus workflow durability contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
DUR_BASE = ROOT / "schemas" / "architecture" / "event-bus-workflow-durability"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
DUR_MODULE = ROOT / "scripts" / "integration" / "fnd049_event_bus_workflow_durability.py"


def _load_durability():
    spec = importlib.util.spec_from_file_location(
        "fnd049_event_bus_workflow_durability", DUR_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


dur_mod = _load_durability()


class EventBusWorkflowDurabilitySchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((DUR_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = dur_mod.build_sample_offline_fixture_event_bus_workflow_durability(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["workflowDurabilityPlanningOnly"])

    def test_offline_fixture_durability_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = dur_mod.build_sample_offline_fixture_event_bus_workflow_durability(declared)
        self.assertEqual(document["durabilityVerdict"]["verdict"], "durability_gap")
        self.assertGreaterEqual(document["summary"]["outboxPolicyCount"], 1)

    def test_governance_ready_yields_plan_ready(self) -> None:
        verdict = dur_mod.derive_durability_verdict(secrets_governance_verdict="governance_ready")
        self.assertEqual(verdict["verdict"], "durability_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (DUR_BASE / "fixtures" / "invalid-missing-durability-policies.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()