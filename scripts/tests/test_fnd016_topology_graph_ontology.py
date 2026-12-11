"""FND-016 enterprise topology graph ontology contract tests."""
import json
import unittest
from pathlib import Path
from jsonschema import Draft202012Validator, FormatChecker

BASE = Path(__file__).resolve().parents[2] / "schemas/architecture/topology-graph-ontology"


class TopologyGraphOntologySchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        schema = json.loads((BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def fixture(self, name):
        return json.loads((BASE / "fixtures" / name).read_text(encoding="utf-8"))

    def test_valid_minimal_graph(self):
        self.assertFalse(list(self.validator.iter_errors(self.fixture("valid-minimal-graph.json"))))

    def test_write_enabled_rejected(self):
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-write-enabled.json"))))

    def test_missing_tenant_rejected(self):
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-missing-tenant.json"))))

    def test_unknown_node_kind_rejected(self):
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-unknown-node-kind.json"))))

    def test_observed_without_evidence_rejected(self):
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-observed-without-evidence.json"))))

    def test_inferred_cannot_claim_current_freshness(self):
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-inferred-claims-current.json"))))

    def test_unknown_schema_version_rejected(self):
        item = self.fixture("valid-minimal-graph.json")
        item["schemaVersion"] = "2.0.0"
        self.assertTrue(list(self.validator.iter_errors(item)))

    def test_depends_on_edge_documents_dependency_direction(self):
        item = self.fixture("valid-minimal-graph.json")
        depends_on, = [edge for edge in item["edges"] if edge["edgeKind"] == "depends_on"]
        self.assertEqual(depends_on["fromNodeId"], "node:app:checkout")
        self.assertEqual(depends_on["toNodeId"], "node:data:orders")


if __name__ == "__main__":
    unittest.main()