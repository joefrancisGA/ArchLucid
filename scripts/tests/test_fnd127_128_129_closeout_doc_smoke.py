#!/usr/bin/env python3
"""Smoke: FND-127/128/129 closeout doc links and core assets exist on trunk."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND127_128_129_ENGINEERING_CLOSEOUT.md"
WORLDS = ROOT / "tests" / "assurance" / "fnd129" / "posture-worlds.json"
DETERIORATION = ROOT / "ArchLucid.Core" / "InfraEvidence" / "SecureNowPostureDeterioration.cs"
ASSET_DELTA = ROOT / "ArchLucid.Core" / "InfraEvidence" / "PostureExposureAssetDelta.cs"


def test_closeout_and_assets_present() -> None:
    text = CLOSEOUT.read_text(encoding="utf-8")
    assert "G-ASSURANCE-39" in text and "G-ASSURANCE-40" in text and "G-ASSURANCE-41" in text
    assert WORLDS.is_file(), "posture-worlds.json missing"
    assert DETERIORATION.is_file(), "SecureNowPostureDeterioration missing"
    assert ASSET_DELTA.is_file(), "PostureExposureAssetDelta missing"
    assert "PostureExposureAssetDelta" in text
    assert "fnd128-posture-alert-handoff.yml" in text
    assert "Fnd129SecureNowPostureSqlReplayTests" in text