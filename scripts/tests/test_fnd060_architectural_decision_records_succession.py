"""FND-060 architectural decision records succession contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
SUCC_BASE = ROOT / "schemas" / "architecture" / "architectural-decision-records-succession"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
SUCC_MODULE = ROOT / "scripts" / "integration" / "fnd060_architectural_decision_records_succession.py"


def _load_succession():
    spec = importlib.util.spec_from_file_location(
        "fnd060_architectural_decision_records_succession", SUCC_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


succ_mod = _load_succession()


class ArchitecturalDecisionRecordsSuccessionSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((SUCC_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = succ_mod.build_sample_offline_fixture_architectural_decision_records_succession(
            declared
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["architecturalDecisionRecordsSuccessionPlanningOnly"])

    def test_offline_fixture_succession_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = succ_mod.build_sample_offline_fixture_architectural_decision_records_succession(
            declared
        )
        self.assertEqual(document["successionVerdict"]["verdict"], "succession_gap")

    def test_benchmark_kit_ready_yields_succession_ready(self) -> None:
        verdict = succ_mod.derive_succession_verdict(benchmark_kit_verdict="benchmark_kit_ready")
        self.assertEqual(verdict["verdict"], "succession_framework_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (
                SUCC_BASE / "fixtures" / "invalid-missing-succession-framework-elements.json"
            ).read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()