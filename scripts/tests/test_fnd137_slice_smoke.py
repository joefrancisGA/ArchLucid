"""Smoke checks that FND-137 engineering slice artifacts are present on trunk paths."""

from __future__ import annotations

import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]

REQUIRED_PATHS = (
    "docs/assurance/FND137_ENGINEERING_SLICE.md",
    "docs/assurance/FND137_ENGINEERING_CLOSEOUT.md",
    ".github/workflows/fnd137-revalidation-selection.yml",
    "ArchLucid.Persistence/Migrations/456_RiskExceptionConditionalRevalidationIndex.sql",
    "ArchLucid.Application/Governance/RiskExceptions/ConditionalRiskAcceptanceRevalidationSelector.cs",
    "ArchLucid.Application/Governance/RiskExceptions/IRiskExceptionConditionalApprovalRecordedListener.cs",
    "ArchLucid.Application/Governance/RiskExceptions/ConditionalRiskAcceptanceFindingLiveRiskResolver.cs",
    "ArchLucid.Application/Governance/RiskExceptions/IConditionalRiskAcceptanceRevalidationClockListener.cs",
    "ArchLucid.Application/Governance/RiskExceptions/RiskExceptionConditionalApprovalRecordedPublisher.cs",
    "ArchLucid.Application.Tests/Governance/ConditionalRiskAcceptanceRevalidationListenerTests.cs",
)


class Fnd137SliceSmokeTests(unittest.TestCase):
    def test_required_slice_artifacts_exist(self) -> None:
        missing = [rel for rel in REQUIRED_PATHS if not (REPO_ROOT / rel).is_file()]
        self.assertEqual([], missing, f"missing FND-137 slice files: {missing}")


if __name__ == "__main__":
    unittest.main()