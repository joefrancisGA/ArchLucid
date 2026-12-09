#!/usr/bin/env python3
"""Smoke: FND-136 engineering closeout assets exist on trunk."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND136_ENGINEERING_CLOSEOUT.md"
BASIS = ROOT / "ArchLucid.Contracts" / "Governance" / "RiskExceptionConditionalApprovalBasis.cs"
VIEW = ROOT / "ArchLucid.Contracts" / "Governance" / "RiskExceptionConditionalApprovalHistoryView.cs"
WORKFLOW = ROOT / ".github" / "workflows" / "fnd136-conditional-approval-history.yml"


def test_closeout_and_assets_present() -> None:
    text = CLOSEOUT.read_text(encoding="utf-8")
    assert "engineering tracking **closed**" in text.lower()
    assert BASIS.is_file()
    assert VIEW.is_file()
    assert WORKFLOW.is_file()
    assert "GetConditionalApprovalHistoryAsync" in text
    assert "conditional-approval-history" in text