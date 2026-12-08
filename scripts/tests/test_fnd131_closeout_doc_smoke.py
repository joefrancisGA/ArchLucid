#!/usr/bin/env python3
"""Smoke: FND-131 closeout doc links and core assets exist on trunk."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND131_ENGINEERING_CLOSEOUT.md"
PRODUCER = ROOT / "ArchLucid.Core" / "InfraEvidence" / "Temporal" / "RetainedSecurityEvidencePathTemporalProducer.cs"
ADAPTER = ROOT / "ArchLucid.Application" / "InfraEvidence" / "Temporal" / "TemporalPathEvidence.cs"


def test_closeout_and_assets_present() -> None:
    text = CLOSEOUT.read_text(encoding="utf-8")
    assert "G-ASSURANCE-43" in text
    assert PRODUCER.is_file()
    assert ADAPTER.is_file()
    assert "TemporalAttackPathCompatibilityClassifier" in text
    assert "IntendedReachabilityEngine" in text