"""FND-035 adversarial evaluation harness contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
EVAL_BASE = ROOT / "schemas" / "architecture" / "adversarial-evaluation-harness"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
EVAL_MODULE = ROOT / "scripts" / "integration" / "fnd035_adversarial_evaluation_harness.py"


def _load_eval():
    spec = importlib.util.spec_from_file_location("fnd035_adversarial_evaluation_harness", EVAL_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


eval_mod = _load_eval()


class AdversarialEvaluationHarnessSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((EVAL_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = eval_mod.build_sample_offline_fixture_adversarial_evaluation(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["authorizedSimulationOnly"])
        self.assertEqual(len(document["experimentCohorts"]), 1)

    def test_runs_blocked_when_verification_gate_blocked(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = eval_mod.build_sample_offline_fixture_adversarial_evaluation(declared)
        self.assertTrue(all(row["status"] == "blocked" for row in document["experimentRuns"]))
        self.assertEqual(document["evaluationVerdict"]["verdict"], "blocked")

    def test_reproducible_cohort_seed_present(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = eval_mod.build_sample_offline_fixture_adversarial_evaluation(declared)
        cohort = document["experimentCohorts"][0]
        self.assertIn("reproducibilitySeed", cohort)
        self.assertGreaterEqual(cohort["scenarioCount"], 1)

    def test_authorization_envelope_required_fields(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = eval_mod.build_sample_offline_fixture_adversarial_evaluation(declared)
        envelope = document["authorizationEnvelope"]
        self.assertIn("authorizationId", envelope)
        self.assertIn("authorizedScope", envelope)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads((EVAL_BASE / "fixtures" / "invalid-missing-cohorts.json").read_text(encoding="utf-8"))
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()