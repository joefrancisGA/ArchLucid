#!/usr/bin/env python3
"""FND-111: JSON oracle parity for preview_notice (mirrors C# notice-preview-parity harness)."""

import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, "scripts/assurance")

from evaluate_correction_notice import Materiality, NoticeObligation, preview_notice  # noqa: E402

CASES_PATH = Path("tests/assurance/fnd111/notice-preview-parity-cases.json")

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


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class NoticePreviewParityTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_json_oracle_matches_preview_notice(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)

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