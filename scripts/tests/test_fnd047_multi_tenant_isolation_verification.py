"""FND-047 multi-tenant isolation verification contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ISO_BASE = ROOT / "schemas" / "architecture" / "multi-tenant-isolation-verification"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ISO_MODULE = ROOT / "scripts" / "integration" / "fnd047_multi_tenant_isolation_verification.py"


def _load_isolation():
    spec = importlib.util.spec_from_file_location(
        "fnd047_multi_tenant_isolation_verification", ISO_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


iso_mod = _load_isolation()


class MultiTenantIsolationVerificationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ISO_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = iso_mod.build_sample_offline_fixture_multi_tenant_isolation_verification(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["tenantIsolationVerificationPlanningOnly"])

    def test_offline_fixture_verification_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = iso_mod.build_sample_offline_fixture_multi_tenant_isolation_verification(declared)
        self.assertEqual(document["verificationVerdict"]["verdict"], "verification_gap")
        self.assertGreaterEqual(document["summary"]["crossTenantCaseCount"], 2)

    def test_frontier_ready_yields_plan_ready(self) -> None:
        verdict = iso_mod.derive_verification_verdict(optimizer_verdict="frontier_ready")
        self.assertEqual(verdict["verdict"], "verification_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ISO_BASE / "fixtures" / "invalid-missing-isolation-test-cases.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()