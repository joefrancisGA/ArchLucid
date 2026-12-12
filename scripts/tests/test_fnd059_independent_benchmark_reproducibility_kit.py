"""FND-059 independent benchmark reproducibility kit contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
BENCH_BASE = ROOT / "schemas" / "architecture" / "independent-benchmark-reproducibility-kit"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
BENCH_MODULE = ROOT / "scripts" / "integration" / "fnd059_independent_benchmark_reproducibility_kit.py"


def _load_benchmark():
    spec = importlib.util.spec_from_file_location(
        "fnd059_independent_benchmark_reproducibility_kit", BENCH_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


bench_mod = _load_benchmark()


class IndependentBenchmarkReproducibilityKitSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((BENCH_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = bench_mod.build_sample_offline_fixture_independent_benchmark_reproducibility_kit(
            declared
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["independentBenchmarkReproducibilityKitPlanningOnly"])

    def test_offline_fixture_benchmark_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = bench_mod.build_sample_offline_fixture_independent_benchmark_reproducibility_kit(
            declared
        )
        self.assertEqual(document["benchmarkKitVerdict"]["verdict"], "benchmark_gap")

    def test_supply_chain_ready_yields_benchmark_kit_ready(self) -> None:
        verdict = bench_mod.derive_benchmark_kit_verdict(supply_chain_verdict="supply_chain_ready")
        self.assertEqual(verdict["verdict"], "benchmark_kit_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (BENCH_BASE / "fixtures" / "invalid-missing-benchmark-kit-artifacts.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()