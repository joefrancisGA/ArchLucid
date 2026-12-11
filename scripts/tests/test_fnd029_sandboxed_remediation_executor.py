"""FND-029 sandboxed remediation executor contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
EXECUTOR_BASE = ROOT / "schemas" / "architecture" / "sandboxed-remediation-executor"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
EXECUTOR_MODULE = ROOT / "scripts" / "integration" / "fnd029_sandboxed_remediation_executor.py"


def _load_executor():
    spec = importlib.util.spec_from_file_location(
        "fnd029_sandboxed_remediation_executor", EXECUTOR_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


executor_mod = _load_executor()


class SandboxedRemediationExecutorSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((EXECUTOR_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = executor_mod.build_sample_offline_fixture_executor(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["intentCount"], 3)
        self.assertEqual(document["summary"]["readyIntentCount"], 1)
        self.assertEqual(document["summary"]["blockedIntentCount"], 2)
        self.assertFalse(document["liveExecution"])

    def test_ready_intent_matches_approved_binding(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = executor_mod.build_sample_offline_fixture_executor(declared)
        ready = [row for row in document["executionIntents"] if row["gateStatus"] == "ready_for_sandbox"]
        self.assertEqual(len(ready), 1)
        self.assertEqual(ready[0]["intentId"], "intent:ready-public-access-off")

    def test_invalid_binding_blocked(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = executor_mod.build_sample_offline_fixture_executor(declared)
        invalid_binding = [
            row for row in document["executionIntents"] if row["gateStatus"] == "blocked_invalid_binding"
        ]
        self.assertEqual(len(invalid_binding), 1)

    def test_network_policy_blocks_unsafe_profile(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = executor_mod.build_sample_offline_fixture_executor(declared)
        network_blocked = [
            row for row in document["executionIntents"] if row["gateStatus"] == "blocked_network_policy"
        ]
        self.assertEqual(len(network_blocked), 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (EXECUTOR_BASE / "fixtures" / "invalid-missing-sandbox-profiles.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()