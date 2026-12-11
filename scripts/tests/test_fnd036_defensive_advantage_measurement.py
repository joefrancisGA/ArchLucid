"""FND-036 defensive advantage measurement contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
MEASURE_BASE = ROOT / "schemas" / "architecture" / "defensive-advantage-measurement"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
MEASURE_MODULE = ROOT / "scripts" / "integration" / "fnd036_defensive_advantage_measurement.py"


def _load_measure():
    spec = importlib.util.spec_from_file_location("fnd036_defensive_advantage_measurement", MEASURE_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


measure_mod = _load_measure()


class DefensiveAdvantageMeasurementSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((MEASURE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = measure_mod.build_sample_offline_fixture_defensive_advantage_measurement(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["reportingOnly"])

    def test_offline_fixture_censored_majority(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = measure_mod.build_sample_offline_fixture_defensive_advantage_measurement(declared)
        self.assertEqual(document["measurementVerdict"]["verdict"], "censored_majority")
        self.assertGreater(document["summary"]["censoredOutcomeCount"], 0)

    def test_defense_win_run_yields_advantage(self) -> None:
        run = {
            "runId": "run:unit-defense-win",
            "status": "completed",
            "outcome": "defense_wins",
        }
        observation = measure_mod.observation_from_experiment_run(run)
        metrics = measure_mod.compute_advantage_metrics([observation])
        verdict = measure_mod.derive_measurement_verdict(metrics)
        self.assertEqual(observation["censorshipStatus"], "observed")
        self.assertEqual(verdict["verdict"], "advantage_demonstrated")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (MEASURE_BASE / "fixtures" / "invalid-missing-observations.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()