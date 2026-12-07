#!/usr/bin/env python3
"""FND-109 + FND-111 joint mini-fixture: materiality gate + notice preview."""

import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import Materiality, NoticeObligation, preview_notice  # noqa: E402
from evaluate_materiality_assessment import CampaignMateriality, FindingObservation, assess_campaign  # noqa: E402

MINI_FIXTURE_PATH = Path("tests/assurance/fnd109_111/joint-materiality-notice-mini.json")

OBLIGATION_BY_NAME = {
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


class Fnd109Fnd111JointMaterialityNoticeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(MINI_FIXTURE_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_mini_fixture_materiality_and_notice_alignment(self) -> None:
        document = json.loads(MINI_FIXTURE_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)

        for row in document["cases"]:
            obligation = OBLIGATION_BY_NAME[row.get("obligation", "RecordedNone")]
            materiality, pending, notice, _ = assess_campaign(
                original=[FindingObservation(row["findingId"], row["originalSeverity"])],
                corrected=[FindingObservation(row["findingId"], row["correctedSeverity"])],
                has_comparable_evidence_coverage=row.get("hasComparableEvidenceCoverage", True),
                obligation=obligation,
                scope_verified=row.get("scopeVerified", True),
            )

            self.assertEqual(row["expectPending"], pending, msg=row["findingId"])
            self.assertEqual(row["expectNotice"], notice, msg=row["findingId"])

            notice_materiality = {
                CampaignMateriality.VERIFIED_MATERIAL: Materiality.VERIFIED_MATERIAL,
                CampaignMateriality.VERIFIED_NO_CHANGE: Materiality.VERIFIED_NO_CHANGE,
                CampaignMateriality.INCONCLUSIVE: Materiality.INCONCLUSIVE,
            }[materiality]

            self.assertEqual(
                preview_notice(
                    notice_materiality,
                    obligation,
                    scope_verified=True,
                    human_adjudication_pending=pending,
                ),
                row["expectPreview"],
                msg=row["findingId"],
            )


if __name__ == "__main__":
    unittest.main()