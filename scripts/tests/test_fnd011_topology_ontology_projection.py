"""Tests for FND-011 -> FND-016 reference topology ontology projection."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ADAPTER_PATH = ROOT / "scripts" / "integration" / "fnd011_snapshot_adapter.py"
PROJECTION_PATH = ROOT / "scripts" / "integration" / "fnd011_topology_ontology_projection.py"
ONTOLOGY_SCHEMA_PATH = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"


def _load_module(path: Path, name: str):
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


adapter_mod = _load_module(ADAPTER_PATH, "fnd011_snapshot_adapter")
projection_mod = _load_module(PROJECTION_PATH, "fnd011_topology_ontology_projection")

RUN = "44444444-4444-4444-8444-444444444444"
SCOPE = {
    "tenantId": "11111111-1111-4111-8111-111111111111",
    "workspaceId": "22222222-2222-4222-8222-222222222222",
    "projectId": "33333333-3333-4333-8333-333333333333",
}
GRAPH = {
    "schemaVersion": 1,
    "graphSnapshotId": "55555555-5555-4555-8555-555555555555",
    "contextSnapshotId": "66666666-6666-4666-8666-666666666666",
    "runId": RUN,
    "createdUtc": "2026-11-22T08:00:00Z",
    "nodes": [
        {"nodeId": "tb1", "nodeType": "TrustBoundary"},
        {"nodeId": "app1", "nodeType": "TopologyResource"},
        {"nodeId": "actor1", "nodeType": "Actor"},
    ],
    "edges": [
        {"fromNodeId": "tb1", "toNodeId": "app1", "edgeType": "CONNECTS_TO"},
        {"fromNodeId": "app1", "toNodeId": "actor1", "edgeType": "DEPENDS_ON"},
    ],
    "warnings": [],
}


class Fnd011TopologyOntologyProjectionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads(ONTOLOGY_SCHEMA_PATH.read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _fnd011_envelope(self) -> dict:
        return adapter_mod.adapt_authorized_snapshot(
            GRAPH,
            authorized_scope=SCOPE,
            expected_run_id=RUN,
            evaluated_at="2026-11-22T09:00:00Z",
            source_evidence_refs=["evidence:architecture-run:%s" % RUN],
        )

    def test_projects_adapter_output_and_validates_against_schema(self) -> None:
        fnd011 = self._fnd011_envelope()
        ontology = projection_mod.project_fnd011_snapshot_to_topology_ontology(fnd011)
        errors = list(self.validator.iter_errors(ontology))
        self.assertEqual(errors, [], msg=str(errors))

        kinds = {node["nodeKind"] for node in ontology["nodes"]}
        self.assertEqual(kinds, {"trust_boundary", "infrastructure", "identity"})
        edge_kinds = {edge["edgeKind"] for edge in ontology["edges"]}
        self.assertEqual(edge_kinds, {"connectivity", "depends_on"})
        self.assertEqual(ontology["lineage"]["graphSnapshotId"], fnd011["graphSnapshotId"])
        self.assertTrue(ontology["readOnly"])

    def test_observed_provenance_when_snapshot_carries_evidence_refs(self) -> None:
        fnd011 = self._fnd011_envelope()
        fnd011["nodes"][1]["evidenceRefs"] = ["evidence:inventory:cap-1"]
        ontology = projection_mod.project_fnd011_snapshot_to_topology_ontology(fnd011)
        app_node, = [n for n in ontology["nodes"] if n["nodeId"] == "app1"]
        self.assertEqual(app_node["provenance"]["source"], "observed")
        self.assertEqual(app_node["provenance"]["evidenceRefs"], ["evidence:inventory:cap-1"])

    def test_rejects_non_readonly_snapshot(self) -> None:
        fnd011 = self._fnd011_envelope()
        fnd011["readOnly"] = False

        with self.assertRaisesRegex(ValueError, "readOnly"):
            projection_mod.project_fnd011_snapshot_to_topology_ontology(fnd011)

    def test_unmapped_edge_type_omitted_with_warning(self) -> None:
        fnd011 = self._fnd011_envelope()
        fnd011["edges"].append({"fromNodeId": "app1", "toNodeId": "tb1", "edgeType": "CUSTOM_EDGE"})
        ontology = projection_mod.project_fnd011_snapshot_to_topology_ontology(fnd011)
        self.assertEqual(len(ontology["edges"]), 2)
        self.assertTrue(any("CUSTOM_EDGE" in warning for warning in ontology["warnings"]))


if __name__ == "__main__":
    unittest.main()