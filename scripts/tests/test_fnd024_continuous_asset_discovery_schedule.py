"""FND-024 continuous asset discovery schedule contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
SCHEDULE_BASE = ROOT / "schemas" / "architecture" / "continuous-asset-discovery-schedule"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
SCHEDULE_MODULE = ROOT / "scripts" / "integration" / "fnd024_continuous_asset_discovery_schedule.py"


def _load_schedule():
    spec = importlib.util.spec_from_file_location(
        "fnd024_continuous_asset_discovery_schedule", SCHEDULE_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


schedule_mod = _load_schedule()


class ContinuousAssetDiscoveryScheduleSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((SCHEDULE_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = schedule_mod.build_sample_offline_fixture_schedule_document(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["slaCount"], 2)
        self.assertEqual(document["summary"]["enabledTriggerCount"], 2)
        self.assertEqual(document["summary"]["enabledDiscoveryLaneCount"], 1)
        self.assertTrue(document["readOnly"])

    def test_summary_recomputed(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = schedule_mod.build_sample_offline_fixture_schedule_document(declared)
        document["triggers"][0]["enabled"] = False
        document["summary"] = schedule_mod.summarize_discovery_schedule_document(document)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["enabledTriggerCount"], 1)

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (SCHEDULE_BASE / "fixtures" / "invalid-missing-cost-caps.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_builder_rejects_empty_triggers(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")

        with self.assertRaises(ValueError):
            schedule_mod.build_continuous_asset_discovery_schedule_document(
                tenant_id=declared["tenantId"],
                workspace_id=declared["workspaceId"],
                project_id=declared["projectId"],
                evaluated_at="2026-12-11T04:00:00Z",
                freshness_slas=[
                    {
                        "slaId": "sla:only",
                        "targetKind": "topology_graph",
                        "maxAgeSeconds": 60,
                        "priority": "low",
                    }
                ],
                triggers=[],
                backpressure_policy={
                    "maxConcurrentRuns": 1,
                    "queueDepthCap": 1,
                    "deferralStrategy": "fail_fast",
                },
                cost_caps={"maxApiCallsPerHour": 1, "maxResourceHoursPerDay": 0.1},
            )


if __name__ == "__main__":
    unittest.main()