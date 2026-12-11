"""FND-020 attack path representation contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ATTACK_PATH_BASE = ROOT / "schemas" / "architecture" / "attack-path-representation"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONTOLOGY_SCHEMA = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"
ATTACK_PATH_MODULE = ROOT / "scripts" / "integration" / "fnd020_attack_path_representation.py"


def _load_attack_path():
    spec = importlib.util.spec_from_file_location("fnd020_attack_path_representation", ATTACK_PATH_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


attack_path_mod = _load_attack_path()


class AttackPathRepresentationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ATTACK_PATH_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads(ONTOLOGY_SCHEMA.read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def _fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_explicit_hops_from_declared_graph(self) -> None:
        graph = self._fixture("declared-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(graph)))

        document = attack_path_mod.build_attack_path_representation_from_hops(
            graph,
            [
                {
                    "fromNodeId": "node:app:checkout",
                    "toNodeId": "node:data:orders-declared",
                    "edgeKind": "depends_on",
                }
            ],
            evaluated_at="2026-12-11T00:10:00Z",
            attack_path_id="dddddddd-dddd-4ddd-8ddd-dddddddddddd",
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["pathFeasibility"], "feasible")
        self.assertEqual(len(document["hops"]), 1)
        self.assertEqual(document["hops"][0]["confidence"], "medium")

    def test_reference_bfs_prefers_shorter_path(self) -> None:
        graph = self._fixture("observed-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(graph)))

        document = attack_path_mod.find_reference_attack_path_representation(
            graph,
            entry_node_id="node:app:checkout-observed",
            target_node_id="node:data:orders-observed",
            evaluated_at="2026-12-11T00:20:00Z",
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["pathFeasibility"], "feasible")
        self.assertEqual(len(document["hops"]), 1)
        self.assertEqual(document["hops"][0]["edgeKind"], "depends_on")

    def test_infeasible_when_nodes_disconnected(self) -> None:
        graph = self._fixture("declared-topology-graph.json")
        graph = json.loads(json.dumps(graph))
        graph["nodes"].append(
            {
                "nodeId": "node:net:isolated",
                "nodeKind": "network",
                "displayName": "isolated-segment",
                "provenance": {
                    "source": "declared",
                    "freshnessStatus": "unknown",
                    "evidenceRefs": ["evidence:test"],
                },
            }
        )

        document = attack_path_mod.find_reference_attack_path_representation(
            graph,
            entry_node_id="node:app:checkout",
            target_node_id="node:net:isolated",
            evaluated_at="2026-12-11T00:30:00Z",
            max_hops=4,
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["pathFeasibility"], "infeasible")
        self.assertEqual(document["hops"], [])

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ATTACK_PATH_BASE / "fixtures" / "invalid-missing-readonly.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_reject_non_contiguous_hops(self) -> None:
        graph = self._fixture("declared-topology-graph.json")

        with self.assertRaisesRegex(ValueError, "contiguous"):
            attack_path_mod.build_attack_path_representation_from_hops(
                graph,
                [
                    {
                        "fromNodeId": "node:app:checkout",
                        "toNodeId": "node:data:orders-declared",
                        "edgeKind": "depends_on",
                    },
                    {
                        "fromNodeId": "node:app:checkout",
                        "toNodeId": "node:data:orders-declared",
                        "edgeKind": "depends_on",
                    },
                ],
                evaluated_at="2026-12-11T00:40:00Z",
            )


if __name__ == "__main__":
    unittest.main()