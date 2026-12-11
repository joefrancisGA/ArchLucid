"""FND-048 secure secrets connector credentials contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
SECRETS_BASE = ROOT / "schemas" / "architecture" / "secure-secrets-connector-credentials"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
SECRETS_MODULE = ROOT / "scripts" / "integration" / "fnd048_secure_secrets_connector_credentials.py"


def _load_secrets():
    spec = importlib.util.spec_from_file_location(
        "fnd048_secure_secrets_connector_credentials", SECRETS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


secrets_mod = _load_secrets()


class SecureSecretsConnectorCredentialsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((SECRETS_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = secrets_mod.build_sample_offline_fixture_secure_secrets_connector_credentials(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["scopedCredentialPlanningOnly"])

    def test_offline_fixture_governance_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = secrets_mod.build_sample_offline_fixture_secure_secrets_connector_credentials(declared)
        self.assertEqual(document["secretsGovernanceVerdict"]["verdict"], "governance_gap")
        self.assertGreaterEqual(document["summary"]["shortLivedPolicyCount"], 2)

    def test_verification_plan_ready_yields_governance_ready(self) -> None:
        verdict = secrets_mod.derive_secrets_governance_verdict(verification_verdict="verification_plan_ready")
        self.assertEqual(verdict["verdict"], "governance_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (SECRETS_BASE / "fixtures" / "invalid-missing-credential-policies.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()