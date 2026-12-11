"""FND-026 defensive hypothesis falsification contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
FALSIFICATION_BASE = ROOT / "schemas" / "architecture" / "defensive-hypothesis-falsification"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
FALSIFICATION_MODULE = ROOT / "scripts" / "integration" / "fnd026_defensive_hypothesis_falsification.py"


def _load_falsification():
    spec = importlib.util.spec_from_file_location(
        "fnd026_defensive_hypothesis_falsification", FALSIFICATION_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


falsification_mod = _load_falsification()


class DefensiveHypothesisFalsificationSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((FALSIFICATION_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = falsification_mod.build_sample_offline_fixture_falsification_document(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["hypothesisCount"], 2)
        self.assertEqual(document["summary"]["falsifiedHypothesisCount"], 1)
        self.assertEqual(document["summary"]["supportedHypothesisCount"], 1)

    def test_builder_rejects_single_member_competing_set(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")

        with self.assertRaises(ValueError):
            falsification_mod.build_defensive_hypothesis_falsification_document(
                tenant_id=declared["tenantId"],
                workspace_id=declared["workspaceId"],
                project_id=declared["projectId"],
                evaluated_at="2026-12-11T06:00:00Z",
                competing_hypothesis_sets=[
                    {
                        "setId": "set:bad",
                        "title": "Too few members",
                        "hypothesisIds": ["hyp:a"],
                    }
                ],
                hypotheses=[
                    {
                        "hypothesisId": "hyp:a",
                        "setId": "set:bad",
                        "statement": "Single hypothesis",
                        "vulnerabilityClass": "unknown",
                        "status": "open",
                        "confidence": "low",
                    },
                    {
                        "hypothesisId": "hyp:b",
                        "setId": "set:other",
                        "statement": "Unrelated",
                        "vulnerabilityClass": "unknown",
                        "status": "open",
                        "confidence": "low",
                    },
                ],
            )

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (FALSIFICATION_BASE / "fixtures" / "invalid-single-hypothesis-set.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))

    def test_apply_checks_updates_summary(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = falsification_mod.build_sample_offline_fixture_falsification_document(declared)
        document["falsificationChecks"].append(
            {
                "checkId": "check:make-inconclusive",
                "hypothesisId": "hyp:private-blob-mis-tagged",
                "checkKind": "boundary_test",
                "result": "inconclusive",
                "evaluatedAt": "2026-12-11T06:00:00Z",
                "evidenceRefs": ["evidence:test"],
            }
        )
        document["hypotheses"][1]["status"] = "open"
        enriched = falsification_mod.apply_falsification_checks(document)
        errors = list(self.validator.iter_errors(enriched))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(enriched["hypotheses"][1]["status"], "supported")


if __name__ == "__main__":
    unittest.main()