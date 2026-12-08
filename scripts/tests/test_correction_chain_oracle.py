#!/usr/bin/env python3
"""FND-109/110/111: correction-chain JSON oracle — materiality assess + notice preview distinct."""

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
from evaluate_materiality_assessment import (  # noqa: E402
    CampaignMateriality,
    FindingObservation,
    assess_campaign,
)

CHAIN_CASES = Path("tests/assurance/fnd109_110_111/correction-chain-oracle-cases.json")

OBLIGATION_BY_CASE_NAME = {
    "RecordedNone": NoticeObligation.RECORDED_NONE,
    "RecordedRequired": NoticeObligation.RECORDED_REQUIRED,
    "Unresolved": NoticeObligation.UNRESOLVED,
}

MATERIALITY_BY_ENUM = {
    "VerifiedMaterial": Materiality.VERIFIED_MATERIAL,
    "VerifiedNoChange": Materiality.VERIFIED_NO_CHANGE,
    "Inconclusive": Materiality.INCONCLUSIVE,
}


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


def observations(rows: list[dict]) -> list[FindingObservation]:
    return [FindingObservation(finding_id=row["findingId"], severity=row["severity"]) for row in rows]


class CorrectionChainOracleTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CHAIN_CASES.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_json_chain_matches_assess_and_preview_distinct(self) -> None:
        document = json.loads(CHAIN_CASES.read_text(encoding="utf-8"))
        _assert_schema(document)

        for case_row in document["cases"]:
            case_id = case_row["id"]
            materiality, pending, notice, _ = assess_campaign(
                original=observations(case_row["original"]),
                corrected=observations(case_row["corrected"]),
                has_comparable_evidence_coverage=case_row["hasComparableEvidenceCoverage"],
                obligation=OBLIGATION_BY_CASE_NAME[case_row["obligation"]],
                scope_verified=case_row["scopeVerified"],
            )

            self.assertEqual(case_row["expectMateriality"], materiality.value, msg=case_id)
            self.assertEqual(case_row["expectHumanAdjudicationPending"], pending, msg=case_id)
            self.assertEqual(case_row["expectNotice"], notice, msg=case_id)

            materiality_enum = MATERIALITY_BY_ENUM[case_row["expectMateriality"]]
            obligation_enum = OBLIGATION_BY_CASE_NAME[case_row["obligation"]]
            scope_verified = case_row["scopeVerified"]

            if scope_verified:
                scope = (
                    case_row["tenantId"],
                    case_row["workspaceId"],
                    case_row["projectId"],
                )
                distinct = preview_distinct_notices([
                    ReviewedCorrection(
                        scope=scope,
                        correction_id="campaign-correction-oracle",
                        materiality=materiality_enum,
                        obligation=obligation_enum,
                        scope_verified=True,
                        human_adjudication_pending=pending,
                    ),
                ])

                bucket = next(iter(distinct.values()))
                self.assertEqual(case_row["expectPreviewDistinctBucket"], bucket, msg=case_id)
            else:
                offline_notice = preview_notice(
                    materiality_enum,
                    obligation_enum,
                    scope_verified=False,
                    human_adjudication_pending=pending,
                )
                self.assertEqual(case_row["expectNotice"], offline_notice, msg=case_id)

    def test_assess_and_distinct_agree_on_notice_for_material_escalation(self) -> None:
        materiality, pending, notice, _ = assess_campaign(
            original=[FindingObservation("severe", "Info")],
            corrected=[FindingObservation("severe", "Critical")],
            has_comparable_evidence_coverage=True,
            obligation=NoticeObligation.RECORDED_NONE,
            scope_verified=True,
        )

        self.assertEqual(materiality, CampaignMateriality.VERIFIED_MATERIAL)
        self.assertTrue(pending)
        self.assertEqual(notice, "review-required")


if __name__ == "__main__":
    unittest.main()