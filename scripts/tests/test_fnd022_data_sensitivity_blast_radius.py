"""FND-022 data sensitivity and blast-radius contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
BLAST_BASE = ROOT / "schemas" / "architecture" / "data-sensitivity-blast-radius"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONTOLOGY_SCHEMA = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"
BLAST_MODULE = ROOT / "scripts" / "integration" / "fnd022_data_sensitivity_blast_radius.py"


def _load_blast():
    spec = importlib.util.spec_from_file_location("fnd022_data_sensitivity_blast_radius", BLAST_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


blast_mod = _load_blast()


class DataSensitivityBlastRadiusSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((BLAST_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads(ONTOLOGY_SCHEMA.read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(declared)))

        document = blast_mod.build_sample_declared_graph_blast_radius_document(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["classificationCount"], 2)
        self.assertEqual(document["summary"]["safetyCriticalNodeCount"], 1)
        self.assertGreaterEqual(document["summary"]["dataFlowCount"], 1)

    def test_unresolved_node_refs_flagged(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = blast_mod.build_sample_declared_graph_blast_radius_document(declared)
        document["dataClassifications"].append(
            {
                "classificationId": "class:orphan",
                "nodeId": "node:does-not-exist",
                "sensitivityTier": "unknown",
                "safetyCritical": False,
                "provenance": {
                    "source": "declared",
                    "freshnessStatus": "unknown",
                    "evidenceRefs": ["evidence:test"],
                },
            }
        )
        enriched = blast_mod.enrich_summary_against_topology(document, declared)
        errors = list(self.validator.iter_errors(enriched))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertIn("node:does-not-exist", enriched["summary"]["unresolvedNodeRefs"])

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads((BLAST_BASE / "fixtures" / "invalid-missing-summary.json").read_text(encoding="utf-8"))
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_blast_assessment_from_checkout_origin(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        provenance = {
            "source": "declared",
            "freshnessStatus": "unknown",
            "evidenceRefs": ["evidence:test"],
        }
        classifications = [
            {
                "classificationId": "class:orders",
                "nodeId": "node:data:orders-declared",
                "sensitivityTier": "confidential",
                "safetyCritical": True,
                "provenance": provenance,
            }
        ]
        by_node = {row["nodeId"]: row for row in classifications}
        assessment = blast_mod.compute_reference_blast_radius_assessment(
            declared,
            origin_node_id="node:app:checkout",
            classifications_by_node=by_node,
            max_hops=4,
        )
        self.assertIn("node:data:orders-declared", assessment["impactedNodeIds"])


if __name__ == "__main__":
    unittest.main()