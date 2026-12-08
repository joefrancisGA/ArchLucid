#!/usr/bin/env python3
"""FND-109: JSON oracle parity for evaluate_materiality_assessment.py."""

import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import NoticeObligation  # noqa: E402
from evaluate_materiality_assessment import (  # noqa: E402
    CampaignMateriality,
    FindingObservation,
    assess_campaign,
)

CASES_PATH = Path("tests/assurance/fnd109/materiality-assessment-oracle-cases.json")

OBLIGATION_BY_CASE_NAME = {
    "RecordedNone": NoticeObligation.RECORDED_NONE,
    "RecordedRequired": NoticeObligation.RECORDED_REQUIRED,
    "Unresolved": NoticeObligation.UNRESOLVED,
}


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


def observations(rows: list[dict]) -> list[FindingObservation]:
    return [
        FindingObservation(
            finding_id=row["findingId"],
            severity=row["severity"],
        )
        for row in rows
    ]


class EvaluateMaterialityAssessmentTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_json_oracle_matches_assess_campaign(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)

        for case_row in document["cases"]:
            materiality, pending, notice, criteria_version = assess_campaign(
                original=observations(case_row["original"]),
                corrected=observations(case_row["corrected"]),
                has_comparable_evidence_coverage=case_row["hasComparableEvidenceCoverage"],
                obligation=OBLIGATION_BY_CASE_NAME[case_row["obligation"]],
                scope_verified=case_row["scopeVerified"],
            )

            self.assertEqual(
                case_row["expectMateriality"],
                materiality.value,
                msg=case_row["id"],
            )
            self.assertEqual(case_row["expectHumanAdjudicationPending"], pending, msg=case_row["id"])
            self.assertEqual(case_row["expectNotice"], notice, msg=case_row["id"])
            self.assertTrue(criteria_version.strip(), msg=case_row["id"])

    def test_severity_escalation_is_verified_material(self) -> None:
        materiality, pending, notice, _ = assess_campaign(
            original=[FindingObservation("a", "Info")],
            corrected=[FindingObservation("a", "Critical")],
            has_comparable_evidence_coverage=True,
            obligation=NoticeObligation.RECORDED_NONE,
            scope_verified=True,
        )

        self.assertEqual(materiality, CampaignMateriality.VERIFIED_MATERIAL)
        self.assertTrue(pending)
        self.assertEqual(notice, "review-required")


if __name__ == "__main__":
    unittest.main()