#!/usr/bin/env python3
"""Smoke: FND-130 closeout doc links and core assets exist on trunk."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND130_ENGINEERING_CLOSEOUT.md"
PRODUCER = ROOT / "ArchLucid.Core" / "InfraEvidence" / "Temporal" / "AzureInventorySnapshotTemporalProducer.cs"


def test_closeout_and_assets_present() -> None:
    text = CLOSEOUT.read_text(encoding="utf-8")
    assert "G-ASSURANCE-42" in text
    assert PRODUCER.is_file(), "AzureInventorySnapshotTemporalProducer missing"
    assert "AzureInventorySnapshotMaterializer" in text
    assert "Substantiated" in text