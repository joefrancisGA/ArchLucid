"""FND-025 threat intelligence adapter contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
CONTRACT_BASE = ROOT / "schemas" / "architecture" / "threat-intelligence-adapter-contract"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
CONTRACT_MODULE = ROOT / "scripts" / "integration" / "fnd025_threat_intelligence_adapter_contract.py"


def _load_contract():
    spec = importlib.util.spec_from_file_location(
        "fnd025_threat_intelligence_adapter_contract", CONTRACT_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


contract_mod = _load_contract()


class ThreatIntelligenceAdapterContractSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((CONTRACT_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = contract_mod.build_sample_offline_fixture_adapter_contract(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["feedAdapterCount"], 1)
        self.assertEqual(document["summary"]["validIndicatorCount"], 1)
        self.assertEqual(document["summary"]["rejectedIndicatorCount"], 1)

    def test_staleness_marks_expired(self) -> None:
        status = contract_mod.evaluate_indicator_staleness(
            observed_at_iso="2026-12-01T00:00:00Z",
            evaluated_at_iso="2026-12-11T05:00:00Z",
            max_age_seconds=86400,
        )
        self.assertEqual(status, "expired")

    def test_license_rejection(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = contract_mod.build_threat_intelligence_adapter_contract_document(
            tenant_id=declared["tenantId"],
            workspace_id=declared["workspaceId"],
            project_id=declared["projectId"],
            evaluated_at="2026-12-11T05:00:00Z",
            feed_adapters=[
                {
                    "adapterId": "adapter:no-redistribution",
                    "providerKind": "commercial_feed",
                    "license": {
                        "licenseRef": "license:internal-only",
                        "redistributionAllowed": False,
                        "attributionRequired": True,
                    },
                    "provenance": {
                        "sourceLabel": "vendor:example",
                        "feedRef": "feeds/vendor/example",
                        "retrievedAt": "2026-12-11T04:00:00Z",
                        "freshnessStatus": "fresh",
                    },
                    "stalenessPolicy": {
                        "maxIndicatorAgeSeconds": 3600,
                        "rejectExpiredIndicators": True,
                    },
                }
            ],
            indicators=[
                {
                    "indicatorId": "ioc:1",
                    "adapterId": "adapter:no-redistribution",
                    "indicatorKind": "ipv4",
                    "value": "198.51.100.4",
                    "observedAt": "2026-12-11T04:30:00Z",
                    "validationStatus": "unknown",
                    "stalenessStatus": "unknown",
                }
            ],
        )
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["indicators"][0]["validationStatus"], "rejected_license")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (CONTRACT_BASE / "fixtures" / "invalid-missing-feed-adapters.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()