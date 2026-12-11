"""FND-040 multi-model routing fallbacks contract tests."""
from __future__ import annotations

import importlib.util
import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
ROUTING_BASE = ROOT / "schemas" / "architecture" / "multi-model-routing-fallbacks"
RECON_FIXTURES = ROOT / "schemas" / "architecture" / "topology-reconciliation" / "fixtures"
ROUTING_MODULE = ROOT / "scripts" / "integration" / "fnd040_multi_model_routing_fallbacks.py"


def _load_routing():
    spec = importlib.util.spec_from_file_location("fnd040_multi_model_routing_fallbacks", ROUTING_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


routing_mod = _load_routing()


class MultiModelRoutingFallbacksSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        schema = json.loads((ROUTING_BASE / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())

    def _topology_fixture(self, name: str) -> dict:
        return json.loads((RECON_FIXTURES / name).read_text(encoding="utf-8"))

    def test_sample_document_validates(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = routing_mod.build_sample_offline_fixture_multi_model_routing(declared)
        errors = list(self.validator.iter_errors(document))
        self.assertEqual(errors, [], msg=str(errors))
        self.assertTrue(document["evaluationGatedOnly"])

    def test_offline_fixture_uses_fallback(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = routing_mod.build_sample_offline_fixture_multi_model_routing(declared)
        self.assertEqual(document["routingDecision"]["verdict"], "fallback_active")
        self.assertEqual(document["routingDecision"]["selectedRouteId"], "route:fallback-grok")

    def test_fail_closed_when_governance_blocked(self) -> None:
        routes = routing_mod.standard_provider_routes(governance_verdict="needs_hardening")
        decision = routing_mod.derive_routing_decision(routes, governance_verdict="blocked")
        self.assertEqual(decision["verdict"], "fail_closed")

    def test_fallback_chains_fail_closed_on_exhaustion(self) -> None:
        declared = self._topology_fixture("declared-topology-graph.json")
        document = routing_mod.build_sample_offline_fixture_multi_model_routing(declared)
        self.assertTrue(all(row["failClosedOnExhaustion"] for row in document["fallbackChains"]))

    def test_invalid_fixture_rejected(self) -> None:
        invalid = json.loads(
            (ROUTING_BASE / "fixtures" / "invalid-missing-provider-routes.json").read_text(encoding="utf-8")
        )
        self.assertTrue(list(self.validator.iter_errors(invalid)))


if __name__ == "__main__":
    unittest.main()