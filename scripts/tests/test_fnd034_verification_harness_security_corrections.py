"""FND-034 verification harness security corrections contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
HARNESS_BASE = ROOT / "schemas" / "architecture" / "verification-harness-security-corrections"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
HARNESS_MODULE = ROOT / "scripts" / "integration" / "fnd034_verification_harness_security_corrections.py"


def _load_harness():
    spec = importlib.util.spec_from_file_location(
        "fnd034_verification_harness_security_corrections", HARNESS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


harness_mod = _load_harness()


class VerificationHarnessSecurityCorrectionsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((HARNESS_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = harness_mod.build_sample_offline_fixture_verification_harness(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["offlineHarnessOnly"])
        self.assertEqual(len(document["verificationSuites"]), 5)

    def test_includes_all_required_suite_kinds(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = harness_mod.build_sample_offline_fixture_verification_harness(declared)
        kinds = {row["suiteKind"] for row in document["verificationSuites"]}
        self.assertEqual(
            kinds,
            {
                "static_analysis",
                "dynamic_test",
                "regression_test",
                "exploitability_check",
                "rollback_test",
            },
        )

    def test_exploitability_blocked_when_conflicts_present(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = harness_mod.build_sample_offline_fixture_verification_harness(declared)
        exploit = next(
            row for row in document["verificationSuites"] if row["suiteKind"] == "exploitability_check"
        )
        self.assertEqual(exploit["status"], "blocked")
        self.assertEqual(document["releaseGateVerdict"]["verdict"], "blocked")

    def test_static_and_regression_pass_offline(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = harness_mod.build_sample_offline_fixture_verification_harness(declared)
        static_row = next(row for row in document["verificationSuites"] if row["suiteKind"] == "static_analysis")
        regression_row = next(
            row for row in document["verificationSuites"] if row["suiteKind"] == "regression_test"
        )
        self.assertEqual(static_row["status"], "passed")
        self.assertEqual(regression_row["status"], "passed")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (HARNESS_BASE / "fixtures" / "invalid-missing-verification-suites.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()