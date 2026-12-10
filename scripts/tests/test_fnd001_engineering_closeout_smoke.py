#!/usr/bin/env python3
"""Smoke: FND-001 capability boundaries ADR and ACTIVE backlog hygiene."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ADR = ROOT / "docs" / "architecture" / "adrs" / "0107-fnd-001-capability-ownership-bounded-contexts.md"
BOUNDARIES = ROOT / "docs" / "architecture" / "FND-001_CAPABILITY_BOUNDARIES.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND001_ENGINEERING_CLOSEOUT.md"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)

ANCHOR_PATHS = [
    "ArchLucid.Provenance/ArchitectureGraphTemporalSnapshotResponse.cs",
    "ArchLucid.Core/Persistence/ApplicationPorts/InfraEvidence/AzureInventoryDefenderAttackPathReadModel.cs",
    "ArchLucid.Core/Findings/FindingEvidenceRefs.cs",
    "ArchLucid.Contracts/Governance/GovernanceApprovalRequest.cs",
    "ArchLucid.Api/Controllers/InfraEvidence/RemediationInstancesController.cs",
]


class Fnd001EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_adr_accepted_and_closeout_present(self) -> None:
        self.assertTrue(ADR.is_file())
        adr_text = ADR.read_text(encoding="utf-8")
        self.assertIn("**Status:** Accepted", adr_text)
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(BOUNDARIES.is_file())
        boundaries = BOUNDARIES.read_text(encoding="utf-8")
        self.assertIn("ADR 0107", boundaries)
        self.assertIn("Accepted", boundaries)

    def test_active_changelog_and_row_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-001", active)
        row_ids = set(_ROW.findall(active))
        self.assertNotIn("FND-001", row_ids)

    def test_source_map_anchors_exist(self) -> None:
        for rel in ANCHOR_PATHS:
            path = ROOT / rel
            self.assertTrue(path.is_file(), msg=rel)


if __name__ == "__main__":
    unittest.main()