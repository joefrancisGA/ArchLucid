"""FND-057 open-core licensing decision contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
LIC_BASE = ROOT / "schemas" / "architecture" / "open-core-licensing-decision"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
LIC_MODULE = ROOT / "scripts" / "integration" / "fnd057_open_core_licensing_decision.py"


def _load_licensing():
    spec = importlib.util.spec_from_file_location(
        "fnd057_open_core_licensing_decision", LIC_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


lic_mod = _load_licensing()


class OpenCoreLicensingDecisionSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((LIC_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = lic_mod.build_sample_offline_fixture_open_core_licensing_decision(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["openCoreLicensingDecisionPlanningOnly"])

    def test_offline_fixture_licensing_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = lic_mod.build_sample_offline_fixture_open_core_licensing_decision(declared)
        self.assertEqual(document["licensingVerdict"]["verdict"], "licensing_gap")

    def test_roi_metrics_ready_yields_licensing_ready(self) -> None:
        verdict = lic_mod.derive_licensing_verdict(roi_metrics_verdict="roi_metrics_ready")
        self.assertEqual(verdict["verdict"], "licensing_decision_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (LIC_BASE / "fixtures" / "invalid-missing-licensing-aspects.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()