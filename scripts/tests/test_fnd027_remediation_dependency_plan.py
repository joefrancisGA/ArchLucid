"""FND-027 remediation dependency plan contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
PLAN_BASE = ROOT / "schemas" / "architecture" / "remediation-dependency-plan"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
PLAN_MODULE = ROOT / "scripts" / "integration" / "fnd027_remediation_dependency_plan.py"


def _load_plan():
    spec = importlib.util.spec_from_file_location("fnd027_remediation_dependency_plan", PLAN_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


plan_mod = _load_plan()


class RemediationDependencyPlanSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((PLAN_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = plan_mod.build_sample_offline_fixture_remediation_plan(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertEqual(document["summary"]["stepCount"], 3)
        self.assertEqual(
            document["summary"]["orderedStepIds"],
            [
                "step:disable-public-blob",
                "step:bind-private-endpoint",
                "step:verify-policy-binding",
            ],
        )
        self.assertEqual(document["summary"]["conflictCount"], 1)

    def test_cycle_rejected(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")

        with self.assertRaises(ValueError):
            plan_mod.build_remediation_dependency_plan_document(
                tenant_id=declared["tenantId"],
                workspace_id=declared["workspaceId"],
                project_id=declared["projectId"],
                evaluated_at="2026-12-11T07:00:00Z",
                remediation_steps=[
                    {
                        "stepId": "step:a",
                        "title": "A",
                        "actionKind": "unknown",
                        "targetRef": "target:a",
                        "priority": "low",
                    },
                    {
                        "stepId": "step:b",
                        "title": "B",
                        "actionKind": "unknown",
                        "targetRef": "target:b",
                        "priority": "low",
                    },
                ],
                dependencies=[
                    {
                        "dependencyId": "dep:ab",
                        "fromStepId": "step:a",
                        "toStepId": "step:b",
                        "dependencyKind": "prerequisite",
                    },
                    {
                        "dependencyId": "dep:ba",
                        "fromStepId": "step:b",
                        "toStepId": "step:a",
                        "dependencyKind": "prerequisite",
                    },
                ],
            )

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (PLAN_BASE / "fixtures" / "invalid-missing-steps.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()