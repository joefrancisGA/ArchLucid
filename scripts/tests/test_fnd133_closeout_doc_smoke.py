#!/usr/bin/env python3
"""Smoke: FND-133 engineering closeout assets exist on trunk."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND133_ENGINEERING_CLOSEOUT.md"
MANIFEST = ROOT / "tests" / "assurance" / "fnd133" / "cohort-enrollment-manifest.json"
TICKET_BINDING = ROOT / "ArchLucid.Application" / "Alerts" / "GovernedMaintenanceShadowTicketBinding.cs"
MAINTENANCE_GATE = ROOT / "ArchLucid.Core" / "InfraEvidence" / "Temporal" / "MaintenanceAwareTemporalRecollectionGate.cs"
PLACEMENT_RESOLVER = ROOT / "ArchLucid.Application" / "InfraEvidence" / "MaintenanceCapturePlacementResolver.cs"


def test_closeout_and_assets_present() -> None:
    text = CLOSEOUT.read_text(encoding="utf-8")
    assert "G-ASSURANCE-45" in text
    assert MANIFEST.is_file()
    assert TICKET_BINDING.is_file()
    assert MAINTENANCE_GATE.is_file()
    assert PLACEMENT_RESOLVER.is_file()
    assert "MaintenanceCapturePlacementResolver" in text
    assert "GovernedMaintenanceShadowCohort" in text
    assert "engineering tracking **closed**" in text.lower()
    assert "g-assurance-45" in text.lower()