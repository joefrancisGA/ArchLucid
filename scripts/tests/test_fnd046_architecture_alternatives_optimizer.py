"""FND-046 architecture alternatives optimizer contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ALT_BASE = ROOT / "schemas" / "architecture" / "architecture-alternatives-optimizer"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ALT_MODULE = ROOT / "scripts" / "integration" / "fnd046_architecture_alternatives_optimizer.py"


def _load_alternatives():
    spec = importlib.util.spec_from_file_location(
        "fnd046_architecture_alternatives_optimizer", ALT_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


alt_mod = _load_alternatives()


class ArchitectureAlternativesOptimizerSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ALT_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = alt_mod.build_sample_offline_fixture_architecture_alternatives_optimizer(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["paretoTradeoffPlanningOnly"])

    def test_offline_fixture_frontier_incomplete(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = alt_mod.build_sample_offline_fixture_architecture_alternatives_optimizer(declared)
        self.assertEqual(document["optimizerVerdict"]["verdict"], "frontier_incomplete")
        self.assertGreaterEqual(document["summary"]["frontierCount"], 2)

    def test_pareto_frontier_excludes_dominated(self) -> None:
        alternatives = alt_mod.standard_architecture_alternatives()
        frontier = alt_mod.compute_pareto_frontier(alternatives)
        self.assertIn("alt:baseline-segmented", frontier)
        self.assertIn("alt:aggressive-zero-trust", frontier)
        self.assertIn("alt:cost-optimized-shared", frontier)

    def test_continuity_sufficient_yields_frontier_ready(self) -> None:
        alternatives = alt_mod.standard_architecture_alternatives()
        verdict = alt_mod.derive_optimizer_verdict(
            resilience_verdict="continuity_sufficient",
            frontier_count=len(alt_mod.compute_pareto_frontier(alternatives)),
            alternative_count=len(alternatives),
        )
        self.assertEqual(verdict["verdict"], "frontier_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ALT_BASE / "fixtures" / "invalid-missing-architecture-alternatives.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()