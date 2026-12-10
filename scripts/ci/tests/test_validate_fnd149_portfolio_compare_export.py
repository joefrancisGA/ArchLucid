import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import validate_fnd149_portfolio_compare_export as suite

REVISION = "c" * 40
RUN_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"


def _minimal_document(**overrides):
    document = {
        "schemaVersion": 1,
        "scope": suite.EXPORT_SCOPE,
        "releaseSha": REVISION,
        "runId": RUN_ID,
        "secondOrderBlocksRecommendation": False,
        "advisoryGaps": [],
        "secondOrderAdvisoryGaps": [],
        "perOptionConcentrationContingencySimulations": [],
        "perOptionConcentrationGraphPreviews": [],
    }
    document.update(overrides)
    return document


class ValidateFnd149PortfolioCompareExportTests(unittest.TestCase):
    def test_validate_export_accepts_canonical_empty_slices(self):
        report = suite.validate_export(_minimal_document(), REVISION)
        self.assertEqual("pass", report["status"])
        self.assertEqual(suite.EXPORT_SCOPE, report["scope"])
        self.assertFalse(report["promotionAuthorized"])

    def test_validate_export_rejects_simulation_gap_without_rows(self):
        document = _minimal_document(advisoryGaps=["second_order_per_option_contingency_simulated"])
        with self.assertRaisesRegex(suite.wire.EvaluationError, "contingency_simulated"):
            suite.validate_export(document, REVISION)

    def test_validate_export_rejects_preview_gap_without_rows(self):
        document = _minimal_document(advisoryGaps=["second_order_per_option_concentration_preview_rerun"])
        with self.assertRaisesRegex(suite.wire.EvaluationError, "preview_rerun"):
            suite.validate_export(document, REVISION)

    def test_validate_export_accepts_per_option_slices_with_matching_advisory_gaps(self):
        document = _minimal_document(
            advisoryGaps=[
                "second_order_per_option_contingency_simulated",
                "second_order_per_option_concentration_preview_rerun",
            ],
            perOptionConcentrationContingencySimulations=[
                {
                    "optionId": "resource:a",
                    "matchedContingencyDeltas": [
                        {"unavailableDependencyIds": ["dep-1"], "definiteNewCriticalOutages": ["svc-1"]},
                    ],
                    "evidenceGaps": [],
                },
            ],
            perOptionConcentrationGraphPreviews=[
                {
                    "optionId": "resource:b",
                    "concentrationAdvisoryGaps": ["concentration_completeness:bounded"],
                    "evidenceGaps": ["portfolio_option_graph_resources_unmapped"],
                },
            ],
        )
        report = suite.validate_export(document, REVISION)
        self.assertEqual("pass", report["status"])


if __name__ == "__main__":
    unittest.main()