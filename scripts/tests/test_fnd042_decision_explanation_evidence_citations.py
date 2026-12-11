"""FND-042 decision explanation evidence citations contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
EXPL_BASE = ROOT / "schemas" / "architecture" / "decision-explanation-evidence-citations"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
EXPL_MODULE = ROOT / "scripts" / "integration" / "fnd042_decision_explanation_evidence_citations.py"


def _load_expl():
    spec = importlib.util.spec_from_file_location(
        "fnd042_decision_explanation_evidence_citations", EXPL_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


expl_mod = _load_expl()


class DecisionExplanationEvidenceCitationsSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((EXPL_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = expl_mod.build_sample_offline_fixture_decision_explanation(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["reproducibleExplanationOnly"])

    def test_offline_fixture_citations_required(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = expl_mod.build_sample_offline_fixture_decision_explanation(declared)
        self.assertEqual(document["explanationVerdict"]["verdict"], "citations_required")
        memory_disclosures = [
            row for row in document["limitationDisclosures"] if row["category"] == "memory_review_gate"
        ]
        self.assertEqual(len(memory_disclosures), 1)

    def test_rationale_blocks_link_citations(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = expl_mod.build_sample_offline_fixture_decision_explanation(declared)
        citation_ids = {row["citationId"] for row in document["evidenceCitations"]}

        for block in document["rationaleBlocks"]:
            self.assertTrue(citation_ids.issuperset(set(block["evidenceCitationIds"])))

    def test_blocked_memory_yields_insufficient_evidence(self) -> None:
        rationale = expl_mod.standard_rationale_blocks()
        citations = expl_mod.standard_evidence_citations(evaluated_at="2026-12-11T12:00:00Z")
        verdict = expl_mod.derive_explanation_verdict(
            memory_verdict="blocked",
            rationale_blocks=rationale,
            evidence_citations=citations,
        )
        self.assertEqual(verdict["verdict"], "insufficient_evidence")

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (EXPL_BASE / "fixtures" / "invalid-missing-evidence-citations.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()