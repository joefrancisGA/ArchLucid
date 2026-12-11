"""FND-018 topology reconciliation report contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
RECON_BASE = ROOT / "schemas" / "architecture" / "topology-reconciliation"
ONTOLOGY_BASE = ROOT / "schemas" / "architecture" / "topology-graph-ontology"
RECONCILER_PATH = ROOT / "scripts" / "integration" / "fnd018_topology_reconciliation.py"


def _load_reconciler():
    spec = importlib.util.spec_from_file_location("fnd018_topology_reconciliation", RECONCILER_PATH)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


reconciler = _load_reconciler()


class TopologyReconciliationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((RECON_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads((ONTOLOGY_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def fixture(self, name: str) -> dict:
        return json.loads((RECON_BASE / "fixtures" / name).read_text(encoding="utf-8"))

    def test_reference_reconciler_output_validates(self) -> None:
        declared = self.fixture("declared-topology-graph.json")
        observed = self.fixture("observed-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(declared)))
        self.assertEqual([], list(self.ontology_validator.iter_errors(observed)))

        report = reconciler.reconcile_topology_ontology_graphs(
            declared,
            observed,
            evaluated_at="2026-12-10T12:05:00Z",
            reconciliation_report_id="dddddddd-dddd-4ddd-8ddd-dddddddddddd",
        )
        errors = list(self.validator.iter_errors(report))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(report["summary"]["driftNodes"], 1)
        self.assertEqual(report["summary"]["alignedNodes"], 1)
        self.assertGreaterEqual(report["summary"]["observedOnlyEdges"], 1)

    def test_invalid_not_read_only_rejected(self) -> None:
        self.assertTrue(list(self.validator.iter_errors(self.fixture("invalid-not-read-only.json"))))

    def test_reject_scope_mismatch(self) -> None:
        declared = self.fixture("declared-topology-graph.json")
        observed = self.fixture("observed-topology-graph.json")
        observed = dict(observed)
        observed["projectId"] = "99999999-9999-4999-8999-999999999999"

        with self.assertRaisesRegex(ValueError, "scope"):
            reconciler.reconcile_topology_ontology_graphs(
                declared,
                observed,
                evaluated_at="2026-12-10T12:05:00Z",
            )


if __name__ == "__main__":
    unittest.main()