"""FND-019 topology temporal history contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
TEMPORAL_BASE = ROOT / "schemas" / "architecture" / "topology-temporal-history"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ONTOLOGY_SCHEMA = ROOT / "schemas" / "architecture" / "topology-graph-ontology" / "1.0.0.schema.json"
TEMPORAL_MODULE = ROOT / "scripts" / "integration" / "fnd019_topology_temporal_history.py"


def _load_temporal():
    spec = importlib.util.spec_from_file_location("fnd019_topology_temporal_history", TEMPORAL_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


temporal_mod = _load_temporal()


class TopologyTemporalHistorySchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((TEMPORAL_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        ontology_schema = json.loads(ONTOLOGY_SCHEMA.read_text(encoding="utf-8"))
        cls.ontology_validator = Draft202012Validator(ontology_schema, format_checker=FormatChecker())

    def _fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_temporal_report_from_reconciliation_fixtures(self) -> None:
        earlier = self._fixture("declared-topology-graph.json")
        later = self._fixture("observed-topology-graph.json")
        self.assertEqual([], list(self.ontology_validator.iter_errors(earlier)))
        self.assertEqual([], list(self.ontology_validator.iter_errors(later)))

        report = temporal_mod.build_topology_temporal_history_report(
            earlier,
            later,
            evaluated_at="2026-12-10T12:10:00Z",
            temporal_history_report_id="eeeeeeee-eeee-4eee-8eee-eeeeeeeeeeee",
        )
        errors = list(self.validator.iter_errors(report))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(report["summary"]["modifiedNodes"], 1)
        self.assertGreaterEqual(report["summary"]["addedEdges"], 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (TEMPORAL_BASE / "fixtures" / "invalid-missing-later-captured.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_reject_reversed_capture_order(self) -> None:
        earlier = self._fixture("observed-topology-graph.json")
        later = self._fixture("declared-topology-graph.json")

        with self.assertRaisesRegex(ValueError, "Later graph capture"):
            temporal_mod.build_topology_temporal_history_report(
                earlier,
                later,
                evaluated_at="2026-12-10T12:10:00Z",
            )


if __name__ == "__main__":
    unittest.main()