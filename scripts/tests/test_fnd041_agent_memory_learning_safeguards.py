"""FND-041 agent memory learning safeguards contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
MEMORY_BASE = ROOT / "schemas" / "architecture" / "agent-memory-learning-safeguards"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
MEMORY_MODULE = ROOT / "scripts" / "integration" / "fnd041_agent_memory_learning_safeguards.py"


def _load_memory():
    spec = importlib.util.spec_from_file_location(
        "fnd041_agent_memory_learning_safeguards", MEMORY_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


memory_mod = _load_memory()


class AgentMemoryLearningSafeguardsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((MEMORY_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = memory_mod.build_sample_offline_fixture_agent_memory_learning_safeguards(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["evidenceGatedLearningOnly"])

    def test_offline_fixture_human_review_required(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = memory_mod.build_sample_offline_fixture_agent_memory_learning_safeguards(declared)
        self.assertEqual(document["memoryLearningVerdict"]["verdict"], "human_review_required")
        self.assertGreater(document["summary"]["pendingFeedbackCount"], 0)

    def test_update_policies_require_evidence(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = memory_mod.build_sample_offline_fixture_agent_memory_learning_safeguards(declared)
        self.assertTrue(all(row["requiresEvidenceCitation"] for row in document["updatePolicies"]))
        self.assertFalse(any(row["allowUnattributedRetrieval"] for row in document["updatePolicies"]))

    def test_fail_closed_routing_blocks_learning(self) -> None:
        drift = memory_mod.standard_drift_controls(routing_verdict="fail_closed")
        verdict = memory_mod.derive_memory_learning_verdict(
            routing_verdict="fail_closed",
            drift_controls=drift,
        )
        self.assertEqual(verdict["verdict"], "blocked")

    def test_poisoning_controls_fail_closed(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = memory_mod.build_sample_offline_fixture_agent_memory_learning_safeguards(declared)
        self.assertTrue(all(row["failClosed"] for row in document["poisoningControls"]))

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (MEMORY_BASE / "fixtures" / "invalid-missing-update-policies.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()