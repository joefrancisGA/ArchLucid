"""FND-023 identity privilege and trust graph contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
TRUST_BASE = ROOT / "schemas" / "architecture" / "identity-privilege-trust-graph"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONTOLOGY_SCHEMA = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"
TRUST_MODULE = ROOT / "scripts" / "integration" / "fnd023_identity_privilege_trust_graph.py"


def _load_trust():
    spec = importlib.util.spec_from_file_location("fnd023_identity_privilege_trust_graph", TRUST_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


trust_mod = _load_trust()


class IdentityPrivilegeTrustGraphSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((TRUST_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads(ONTOLOGY_SCHEMA.read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(declared)))

        document = trust_mod.build_sample_declared_graph_identity_trust_document(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["principalCount"], 3)
        self.assertGreaterEqual(document["summary"]["delegationCount"], 2)
        self.assertEqual(document["summary"]["unresolvedTopologyNodeRefs"], [])

    def test_lateral_assessment_reaches_operator(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = trust_mod.build_sample_declared_graph_identity_trust_document(declared)
        assessments = document["lateralMovementAssessments"]
        self.assertEqual(1, len(assessments))
        self.assertIn("principal:user:operator", assessments[0]["reachablePrincipalIds"])

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads((TRUST_BASE / "fixtures" / "invalid-missing-summary.json").read_text(encoding="utf-8"))
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_unresolved_topology_node_refs_flagged(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = trust_mod.build_sample_declared_graph_identity_trust_document(declared)
        document["principals"].append(
            {
                "principalId": "principal:orphan",
                "principalKind": "unknown",
                "displayName": "orphan",
                "topologyNodeId": "node:missing",
                "ownerRef": "owner:test",
                "provenance": {
                    "source": "declared",
                    "freshnessStatus": "unknown",
                    "evidenceRefs": ["evidence:test"],
                },
            }
        )
        enriched = trust_mod.enrich_summary_against_topology(document, declared)
        errors = list(self.validator.iter_errors(enriched))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertIn("node:missing", enriched["summary"]["unresolvedTopologyNodeRefs"])


if __name__ == "__main__":
    unittest.main()