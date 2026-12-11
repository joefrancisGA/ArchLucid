"""FND-051 disaster recovery and kill switch contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
DR_BASE = ROOT / "schemas" / "architecture" / "disaster-recovery-kill-switch"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
DR_MODULE = ROOT / "scripts" / "integration" / "fnd051_disaster_recovery_kill_switch.py"


def _load_recovery():
    spec = importlib.util.spec_from_file_location(
        "fnd051_disaster_recovery_kill_switch", DR_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


dr_mod = _load_recovery()


class DisasterRecoveryKillSwitchSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((DR_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = dr_mod.build_sample_offline_fixture_disaster_recovery_kill_switch(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["disasterRecoveryKillSwitchPlanningOnly"])

    def test_offline_fixture_recovery_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = dr_mod.build_sample_offline_fixture_disaster_recovery_kill_switch(declared)
        self.assertEqual(document["disasterRecoveryVerdict"]["verdict"], "recovery_gap")
        self.assertGreaterEqual(document["summary"]["killSwitchControlCount"], 1)

    def test_slo_framework_ready_yields_recovery_plan_ready(self) -> None:
        verdict = dr_mod.derive_disaster_recovery_verdict(observability_verdict="slo_framework_ready")
        self.assertEqual(verdict["verdict"], "recovery_plan_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (DR_BASE / "fixtures" / "invalid-missing-recovery-controls.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()