"""FND-033 change conflict and concurrency manager contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
MANAGER_BASE = ROOT / "schemas" / "architecture" / "change-conflict-concurrency-manager"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
MANAGER_MODULE = ROOT / "scripts" / "integration" / "fnd033_change_conflict_concurrency_manager.py"


def _load_manager():
    spec = importlib.util.spec_from_file_location(
        "fnd033_change_conflict_concurrency_manager", MANAGER_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


manager_mod = _load_manager()


class ChangeConflictConcurrencyManagerSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((MANAGER_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = manager_mod.build_sample_offline_fixture_conflict_manager(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryOnly"])
        self.assertGreaterEqual(document["summary"]["conflictFindingCount"], 2)

    def test_detects_concurrent_edits(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = manager_mod.build_sample_offline_fixture_conflict_manager(declared)
        kinds = {row["conflictKind"] for row in document["conflictFindings"]}
        self.assertIn("concurrent_edit", kinds)

    def test_detects_stale_baseline(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = manager_mod.build_sample_offline_fixture_conflict_manager(declared)
        stale = [row for row in document["conflictFindings"] if row["conflictKind"] == "stale_baseline"]
        self.assertEqual(len(stale), 1)
        self.assertIn("intent:stale", stale[0]["affectedIntentIds"])

    def test_recommends_merge_and_cancel_for_concurrency(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = manager_mod.build_sample_offline_fixture_conflict_manager(declared)
        action_kinds = {row["actionKind"] for row in document["resolutionRecommendations"]}
        self.assertIn("merge", action_kinds)
        self.assertIn("cancel", action_kinds)
        self.assertIn("refresh_baseline", action_kinds)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (MANAGER_BASE / "fixtures" / "invalid-missing-change-intents.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()