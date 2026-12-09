#!/usr/bin/env python3
"""Smoke: inventory FND-191 data-flow floor collector companion oracle."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd191-collector-companion-oracle.json"
WORKFLOW_FIXTURE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd191-logic-app-workflow-reader-get.json"
PROGRESS = ROOT / "docs" / "assurance" / "FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_PROGRESS.md"
FIREWALL_PARTIAL = (
    ROOT
    / "ArchLucid.Integrations.AzureExtractor"
    / "HostedAzureInventoryNetworkAssociationBuilder.FirewallRoutedSubnets.cs"
)


class Fnd191InventoryCollectorCompanionSmokeTests(unittest.TestCase):
    def test_companion_oracle_lists_floor_association_types(self) -> None:
        self.assertTrue(ORACLE.is_file())
        payload = json.loads(ORACLE.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        required = payload.get("requiredAssociationTypes", [])
        self.assertIn("firewallToSubnet", required)
        self.assertIn("peToSubnet", required)
        self.assertIn("appServiceToSubnet", required)
        self.assertTrue(FIREWALL_PARTIAL.is_file())
        gaps = payload.get("documentedExplicitGaps", [])
        self.assertTrue(any("logic" in gap.lower() for gap in gaps))

        fixture_name = payload.get("logicAppWorkflowFixture")
        self.assertIsInstance(fixture_name, str)
        # Ensure the oracle doesn't drift away from the expected fixture.
        self.assertEqual(fixture_name, WORKFLOW_FIXTURE.name)

        workflow_fixture = WORKFLOW_FIXTURE.with_name(fixture_name)
        self.assertTrue(workflow_fixture.is_file())
        # Guard against path changes that accidentally point at a different file.
        self.assertEqual(workflow_fixture, WORKFLOW_FIXTURE)

        workflow = json.loads(workflow_fixture.read_text(encoding="utf-8"))
        self.assertIn("document", workflow)

        self.assertTrue(PROGRESS.is_file())
        progress_text = PROGRESS.read_text(encoding="utf-8").lower()
        self.assertRegex(progress_text, r"\bengineering\s+closed\b")


if __name__ == "__main__":
    unittest.main()