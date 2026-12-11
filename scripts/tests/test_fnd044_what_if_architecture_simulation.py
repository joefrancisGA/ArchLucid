"""FND-044 what-if architecture simulation contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
WHAT_IF_BASE = ROOT / "schemas" / "architecture" / "what-if-architecture-simulation"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
WHAT_IF_MODULE = ROOT / "scripts" / "integration" / "fnd044_what_if_architecture_simulation.py"


def _load_what_if():
    spec = importlib.util.spec_from_file_location(
        "fnd044_what_if_architecture_simulation", WHAT_IF_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


what_if_mod = _load_what_if()


class WhatIfArchitectureSimulationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((WHAT_IF_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = what_if_mod.build_sample_offline_fixture_what_if_architecture_simulation(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["counterfactualOnly"])

    def test_offline_fixture_scoped_preview(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = what_if_mod.build_sample_offline_fixture_what_if_architecture_simulation(declared)
        self.assertEqual(document["simulationVerdict"]["verdict"], "scoped_preview")
        self.assertEqual(document["summary"]["mutationCount"], 1)

    def test_mutations_are_dry_run(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = what_if_mod.build_sample_offline_fixture_what_if_architecture_simulation(declared)
        self.assertTrue(all(row["dryRun"] for row in document["proposedGraphMutations"]))

    def test_full_counterfactual_when_analysis_allows(self) -> None:
        verdict = what_if_mod.derive_simulation_verdict(analysis_verdict="proceed_full_depth")
        mutations = what_if_mod.standard_proposed_graph_mutations(scoped_preview=False)
        self.assertEqual(verdict["verdict"], "full_counterfactual")
        self.assertEqual(len(mutations), 2)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (WHAT_IF_BASE / "fixtures" / "invalid-missing-counterfactual-impacts.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()