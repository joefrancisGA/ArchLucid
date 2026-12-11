"""FND-021 control and policy knowledge graph contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
KNOWLEDGE_BASE = ROOT / "schemas" / "architecture" / "control-policy-knowledge-graph"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONTOLOGY_SCHEMA = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"
KNOWLEDGE_MODULE = ROOT / "scripts" / "integration" / "fnd021_control_policy_knowledge_graph.py"


def _load_knowledge():
    spec = importlib.util.spec_from_file_location("fnd021_control_policy_knowledge_graph", KNOWLEDGE_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


knowledge_mod = _load_knowledge()


class ControlPolicyKnowledgeGraphSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((KNOWLEDGE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads(ONTOLOGY_SCHEMA.read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(declared)))

        document = knowledge_mod.build_sample_declared_graph_knowledge_document(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["controlCount"], 2)
        self.assertEqual(document["summary"]["implementedBindings"], 1)
        self.assertEqual(document["summary"]["partialBindings"], 1)
        self.assertEqual(document["summary"]["unresolvedTopologyTargets"], [])

    def test_unresolved_topology_targets_flagged(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = knowledge_mod.build_sample_declared_graph_knowledge_document(declared)
        document["coverageBindings"].append(
            {
                "bindingId": "bind:orphan",
                "controlId": "control:encrypt-data-at-rest",
                "topologyTargetRef": "node:missing:target",
                "coverageStatus": "gap",
                "confidence": "low",
                "provenance": {
                    "source": "declared",
                    "freshnessStatus": "unknown",
                    "evidenceRefs": ["evidence:test"],
                },
            }
        )

        enriched = knowledge_mod.enrich_summary_against_topology(document, declared)
        errors = list(self.validator.iter_errors(enriched))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertIn("node:missing:target", enriched["summary"]["unresolvedTopologyTargets"])

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (KNOWLEDGE_BASE / "fixtures" / "invalid-missing-summary.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_orphan_control_ref_in_summary(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = knowledge_mod.build_control_policy_knowledge_graph_document(
            tenant_id=declared["tenantId"],
            workspace_id=declared["workspaceId"],
            project_id=declared["projectId"],
            evaluated_at="2026-12-11T02:00:00Z",
            controls=[
                {
                    "controlId": "control:only-one",
                    "title": "Only control",
                    "controlKind": "governance",
                    "lifecycleStatus": "active",
                    "ownerRef": "owner:test",
                    "provenance": {
                        "source": "declared",
                        "freshnessStatus": "unknown",
                        "evidenceRefs": ["evidence:test"],
                    },
                }
            ],
            coverage_bindings=[
                {
                    "bindingId": "bind:bad",
                    "controlId": "control:does-not-exist",
                    "topologyTargetRef": "node:app:checkout",
                    "coverageStatus": "gap",
                    "confidence": "unknown",
                    "provenance": {
                        "source": "declared",
                        "freshnessStatus": "unknown",
                        "evidenceRefs": ["evidence:test"],
                    },
                }
            ],
        )
        self.assertEqual(document["summary"]["orphanControlRefs"], ["control:does-not-exist"])


if __name__ == "__main__":
    unittest.main()