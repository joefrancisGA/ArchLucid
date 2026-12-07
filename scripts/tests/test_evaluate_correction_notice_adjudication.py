#!/usr/bin/env python3
"""FND-111: human_adjudication_pending blocks notice-required (Python mirror of C# preview)."""

import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import (  # noqa: E402
    Materiality,
    NoticeObligation,
    ReviewedCorrection,
    preview_distinct_notices,
    preview_notice,
)

CASES_PATH = Path("tests/assurance/fnd111/notice-preview-parity-cases.json")
DISTINCT_CASES_PATH = Path("tests/assurance/fnd111/notice-preview-distinct-parity-cases.json")

MATERIALITY_BY_CASE_NAME = {
    "VerifiedMaterial": Materiality.VERIFIED_MATERIAL,
    "VerifiedNoChange": Materiality.VERIFIED_NO_CHANGE,
    "Inconclusive": Materiality.INCONCLUSIVE,
}

OBLIGATION_BY_CASE_NAME = {
    "RecordedNone": NoticeObligation.RECORDED_NONE,
    "RecordedRequired": NoticeObligation.RECORDED_REQUIRED,
    "Unresolved": NoticeObligation.UNRESOLVED,
}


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


    def test_json_oracle_matches_preview_distinct_notices(self) -> None:
        document = json.loads(DISTINCT_CASES_PATH.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        for case_row in document["cases"]:
            scope = (
                case_row["tenantId"],
                case_row["workspaceId"],
                case_row["projectId"],
            )
            corrections = [
                ReviewedCorrection(
                    scope=scope,
                    correction_id=case_row["correctionId"],
                    materiality=MATERIALITY_BY_CASE_NAME[row["materiality"]],
                    obligation=OBLIGATION_BY_CASE_NAME[row["obligation"]],
                    scope_verified=row["scopeVerified"],
                    human_adjudication_pending=row["humanAdjudicationPending"],
                )
                for row in case_row["corrections"]
            ]
            distinct = preview_distinct_notices(corrections)
            key = (*scope, case_row["correctionId"])
            self.assertEqual(
                distinct[key],
                case_row["expect"],
                msg=f"Case {case_row['id']}",
            )

    def test_json_oracle_matches_preview_notice(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        for case_row in document["cases"]:
            recommendation = preview_notice(
                MATERIALITY_BY_CASE_NAME[case_row["materiality"]],
                OBLIGATION_BY_CASE_NAME[case_row["obligation"]],
                scope_verified=case_row["scopeVerified"],
                human_adjudication_pending=case_row["humanAdjudicationPending"],
            )
            self.assertEqual(
                recommendation,
                case_row["expect"],
                msg=f"Case {case_row['id']}",
            )


if __name__ == "__main__":
    unittest.main()