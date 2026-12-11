"""FND-050 observability and SLO framework contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
OBS_BASE = ROOT / "schemas" / "architecture" / "observability-slo-framework"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
OBS_MODULE = ROOT / "scripts" / "integration" / "fnd050_observability_slo_framework.py"


def _load_observability():
    spec = importlib.util.spec_from_file_location(
        "fnd050_observability_slo_framework", OBS_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


obs_mod = _load_observability()


class ObservabilitySloFrameworkSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((OBS_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = obs_mod.build_sample_offline_fixture_observability_slo_framework(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["observabilitySloFrameworkPlanningOnly"])

    def test_offline_fixture_observability_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = obs_mod.build_sample_offline_fixture_observability_slo_framework(declared)
        self.assertEqual(document["observabilityVerdict"]["verdict"], "observability_gap")
        self.assertGreaterEqual(document["summary"]["latencySloCount"], 1)

    def test_durability_plan_ready_yields_slo_framework_ready(self) -> None:
        verdict = obs_mod.derive_observability_verdict(durability_verdict="durability_plan_ready")
        self.assertEqual(verdict["verdict"], "slo_framework_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (OBS_BASE / "fixtures" / "invalid-missing-slo-targets.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()