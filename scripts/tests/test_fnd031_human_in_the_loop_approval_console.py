"""FND-031 human-in-the-loop approval console contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
CONSOLE_BASE = ROOT / "schemas" / "architecture" / "human-in-the-loop-approval-console"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
CONSOLE_MODULE = ROOT / "scripts" / "integration" / "fnd031_human_in_the_loop_approval_console.py"


def _load_console():
    spec = importlib.util.spec_from_file_location(
        "fnd031_human_in_the_loop_approval_console", CONSOLE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


console_mod = _load_console()


class HumanInTheLoopApprovalConsoleSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((CONSOLE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = console_mod.build_sample_offline_fixture_approval_console(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["advisoryOnly"])
        self.assertGreaterEqual(document["summary"]["impactSummaryCount"], 2)

    def test_ready_intent_sod_passes(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = console_mod.build_sample_offline_fixture_approval_console(declared)
        ready_sod = [
            row
            for row in document["sodVerifications"]
            if row.get("linkedIntentId") == "intent:ready-public-access-off"
        ]
        self.assertEqual(len(ready_sod), 1)
        self.assertEqual(ready_sod[0]["verificationStatus"], "passed")

    def test_complete_impact_summary_count(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = console_mod.build_sample_offline_fixture_approval_console(declared)
        self.assertEqual(document["summary"]["completeImpactSummaryCount"], 1)
        incomplete = [
            row for row in document["impactSummaries"] if row["coverageStatus"] == "missing_explainability"
        ]
        self.assertEqual(len(incomplete), 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (CONSOLE_BASE / "fixtures" / "invalid-missing-impact-summaries.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()