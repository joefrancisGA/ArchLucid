#!/usr/bin/env python3
"""FND-109 + FND-111 joint mini-fixture: materiality gate blocks notice-required."""

import unittest

import sys
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import Materiality, NoticeObligation, preview_notice  # noqa: E402
from evaluate_materiality_assessment import CampaignMateriality, FindingObservation, assess_campaign  # noqa: E402

MINI_FIXTURE_PATH = Path("tests/assurance/fnd109_111/joint-materiality-notice-mini.json")


class Fnd109Fnd111JointMaterialityNoticeTests(unittest.TestCase):
    def test_pending_adjudication_forces_review_required_notice(self) -> None:
        document = __import__("json").loads(MINI_FIXTURE_PATH.read_text(encoding="utf-8"))
        row = document["cases"][0]

        materiality, pending, notice, _ = assess_campaign(
            original=[FindingObservation(row["findingId"], row["originalSeverity"])],
            corrected=[FindingObservation(row["findingId"], row["correctedSeverity"])],
            has_comparable_evidence_coverage=True,
            obligation=NoticeObligation.RECORDED_NONE,
            scope_verified=True,
        )

        self.assertTrue(pending)
        self.assertEqual(notice, "review-required")
        notice_materiality = {
            CampaignMateriality.VERIFIED_MATERIAL: Materiality.VERIFIED_MATERIAL,
            CampaignMateriality.VERIFIED_NO_CHANGE: Materiality.VERIFIED_NO_CHANGE,
            CampaignMateriality.INCONCLUSIVE: Materiality.INCONCLUSIVE,
        }[materiality]

        self.assertEqual(
            preview_notice(
                notice_materiality,
                NoticeObligation.RECORDED_NONE,
                scope_verified=True,
                human_adjudication_pending=pending,
            ),
            "review-required",
        )


if __name__ == "__main__":
    unittest.main()