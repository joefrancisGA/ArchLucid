"""FND-058 supply-chain signed artifacts contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
SCA_BASE = ROOT / "schemas" / "architecture" / "supply-chain-signed-artifacts"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
SCA_MODULE = ROOT / "scripts" / "integration" / "fnd058_supply_chain_signed_artifacts.py"


def _load_supply_chain():
    spec = importlib.util.spec_from_file_location(
        "fnd058_supply_chain_signed_artifacts", SCA_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


sca_mod = _load_supply_chain()


class SupplyChainSignedArtifactsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((SCA_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = sca_mod.build_sample_offline_fixture_supply_chain_signed_artifacts(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["supplyChainSignedArtifactsPlanningOnly"])

    def test_offline_fixture_supply_chain_gap(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = sca_mod.build_sample_offline_fixture_supply_chain_signed_artifacts(declared)
        self.assertEqual(document["supplyChainVerdict"]["verdict"], "supply_chain_gap")

    def test_licensing_ready_yields_supply_chain_ready(self) -> None:
        verdict = sca_mod.derive_supply_chain_verdict(licensing_verdict="licensing_decision_ready")
        self.assertEqual(verdict["verdict"], "supply_chain_ready")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (SCA_BASE / "fixtures" / "invalid-missing-supply-chain-artifacts.json").read_text(
                encoding="utf-8"
            )
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()