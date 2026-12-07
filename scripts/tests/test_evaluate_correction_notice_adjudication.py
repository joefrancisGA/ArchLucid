#!/usr/bin/env python3
"""FND-111: human_adjudication_pending blocks notice-required (Python mirror of C# preview)."""

import sys
import unittest

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import (  # noqa: E402
    Materiality,
    NoticeObligation,
    ReviewedCorrection,
    preview_distinct_notices,
    preview_notice,
)


class EvaluateCorrectionNoticeAdjudicationTests(unittest.TestCase):
    def test_preview_notice_blocks_notice_required_when_adjudication_pending(self) -> None:
        recommendation = preview_notice(
            Materiality.VERIFIED_MATERIAL,
            NoticeObligation.RECORDED_NONE,
            scope_verified=True,
            human_adjudication_pending=True,
        )
        self.assertEqual(recommendation, "review-required")

    def test_preview_distinct_notices_blocks_notice_required_when_adjudication_pending(self) -> None:
        corrections = [
            ReviewedCorrection(
                scope=("tenant", "workspace", "project"),
                correction_id="corr-1",
                materiality=Materiality.VERIFIED_MATERIAL,
                obligation=NoticeObligation.RECORDED_NONE,
                scope_verified=True,
                human_adjudication_pending=True,
            ),
        ]
        distinct = preview_distinct_notices(corrections)
        self.assertEqual(distinct[("tenant", "workspace", "project", "corr-1")], "review-required")


if __name__ == "__main__":
    unittest.main()