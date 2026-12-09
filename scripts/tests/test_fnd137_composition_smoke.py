#!/usr/bin/env python3
"""Smoke: FND-137 revalidation components are registered in run lifecycle composition."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
COMPOSITION = (
    ROOT
    / "ArchLucid.Host.Composition"
    / "Startup"
    / "Modules"
    / "RunLifecycleOrchestrationCompositionRegistrar.FindingsQuery.cs"
)

REQUIRED_REGISTRATIONS = (
    "ConditionalRiskAcceptanceRevalidationListener",
    "RiskExceptionConditionalApprovalRecordedPublisher",
    "IConditionalRiskAcceptanceRevalidationClockListener",
    "ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator",
    "ConditionalRiskAcceptancePostSelectionLifecycleService",
    "ConditionalRiskAcceptanceApprovedConditionsProducer",
    "ConditionalRiskAcceptanceLifecycleReadService",
)


class Fnd137CompositionSmokeTests(unittest.TestCase):
    def test_findings_query_registrar_wires_revalidation_stack(self) -> None:
        text = COMPOSITION.read_text(encoding="utf-8")
        for token in REQUIRED_REGISTRATIONS:
            with self.subTest(token=token):
                self.assertIn(token, text)


if __name__ == "__main__":
    unittest.main()