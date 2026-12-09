#!/usr/bin/env python3
"""Smoke: FND-196 engineering closeout and ACTIVE backlog hygiene."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND196_ENGINEERING_CLOSEOUT.md"
WORKFLOW = ROOT / ".github" / "workflows" / "fnd196-capability-omission-boot.yml"
CI_CHECK = ROOT / "scripts" / "ci" / "check_fnd196_capability_omission_boot.sh"
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
BOOT_PROOF = (
    ROOT
    / "ArchLucid.Host.Composition"
    / "Startup"
    / "ServiceCollectionExtensions.Fnd196BootProof.cs"
)


class Fnd196EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_ci_and_boot_proof_entry_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        closeout = CLOSEOUT.read_text(encoding="utf-8").lower()
        self.assertIn("engineering complete", closeout)
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(CI_CHECK.is_file())
        ci = CI_CHECK.read_text(encoding="utf-8")
        self.assertIn("Fnd196CapabilityOmissionBootProofTests", ci)
        self.assertIn("check_tb2400_secure_now_compile_boundary.sh", ci)
        boot = BOOT_PROOF.read_text(encoding="utf-8")
        self.assertIn("AddArchLucidThreeCapabilityBootProofServices", boot)
        self.assertIn("AddGovernanceCapability", boot)
        self.assertNotIn("AddAuthorityCapability", boot)

    def test_active_backlog_has_no_fnd196_table_row(self) -> None:
        text = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-196", text, msg="missing ACTIVE closed-FND-196 changelog bullet")
        row = re.search(r"^\|\s*FND-196\s*\|", text, re.MULTILINE)
        self.assertIsNone(row, msg="FND-196 must not remain in the ACTIVE table after engineering closeout")


if __name__ == "__main__":
    unittest.main()