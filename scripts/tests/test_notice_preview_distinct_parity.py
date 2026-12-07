#!/usr/bin/env python3
"""FND-111: JSON oracle parity for preview_distinct_notices (mirrors C# harness)."""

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
)

DISTINCT_CASES = Path("tests/assurance/fnd111/notice-preview-distinct-parity-cases.json")

MATERIALITY_BY_ENUM = {
    "VerifiedMaterial": Materiality.VERIFIED_MATERIAL,
    "VerifiedNoChange": Materiality.VERIFIED_NO_CHANGE,
    "Inconclusive": Materiality.INCONCLUSIVE,
}

OBLIGATION_BY_ENUM = {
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


class NoticePreviewDistinctParityTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(DISTINCT_CASES.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_json_oracle_matches_preview_distinct(self) -> None:
        document = json.loads(DISTINCT_CASES.read_text(encoding="utf-8"))
        _assert_schema(document)

        for case_row in document["cases"]:
            case_id = case_row["id"]
            scope = (
                case_row["tenantId"],
                case_row["workspaceId"],
                case_row["projectId"],
            )
            correction_id = case_row["correctionId"]
            corrections = [
                ReviewedCorrection(
                    scope=scope,
                    correction_id=correction_id,
                    materiality=MATERIALITY_BY_ENUM[row["materiality"]],
                    obligation=OBLIGATION_BY_ENUM[row["obligation"]],
                    scope_verified=row["scopeVerified"],
                    human_adjudication_pending=row["humanAdjudicationPending"],
                )
                for row in case_row["corrections"]
            ]

            distinct = preview_distinct_notices(corrections)
            key = (*scope, correction_id)
            self.assertIn(key, distinct, msg=case_id)
            self.assertEqual(case_row["expect"], distinct[key], msg=case_id)

    def test_preview_distinct_rejects_unverified_scope(self) -> None:
        scope = ("11111111-1111-1111-1111-111111111199", "22222222-2222-2222-2222-222222222199", "33333333-3333-3333-3333-333333333399")
        corrections = [
            ReviewedCorrection(
                scope=scope,
                correction_id="corr-unverified",
                materiality=Materiality.VERIFIED_MATERIAL,
                obligation=NoticeObligation.RECORDED_NONE,
                scope_verified=False,
                human_adjudication_pending=False,
            ),
        ]

        with self.assertRaises(ValueError):
            preview_distinct_notices(corrections)


if __name__ == "__main__":
    unittest.main()