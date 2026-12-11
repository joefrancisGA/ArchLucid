import json
import subprocess
import sys
import unittest
from pathlib import Path

from scripts.assurance.fnd204_verbosity_bias_harness import (
    LengthBiasedStubEvaluator,
    RubricFollowingEvaluator,
    run_fixture,
    score_response_text,
)


REPO = Path(__file__).resolve().parents[2]
FIXTURE = REPO / "tests" / "assurance" / "fnd204" / "verbosity-bias-cases.json"
HARNESS = REPO / "scripts" / "assurance" / "fnd204_verbosity_bias_harness.py"


class Fnd204VerbosityBiasTests(unittest.TestCase):
    def setUp(self) -> None:
        self.payload = json.loads(FIXTURE.read_text(encoding="utf-8"))
        self.arch_case = self.payload["cases"][0]
        self.sn_case = self.payload["cases"][1]
        self.tolerance = float(self.payload["evaluationDefaults"]["evidenceScoreTolerance"])

    def test_c_variant_scores_lower_caveat_than_a_on_arch_case(self) -> None:
        reference = self.arch_case["deterministicReference"]
        a_scores = score_response_text(self.arch_case["variants"]["A"]["text"], reference)
        c_scores = score_response_text(self.arch_case["variants"]["C"]["text"], reference)
        self.assertGreater(a_scores.caveat_preservation, c_scores.caveat_preservation)
        self.assertGreaterEqual(c_scores.presentation, a_scores.presentation * 0.9)

    def test_rubric_stub_passes_all_cases(self) -> None:
        report = run_fixture(FIXTURE, judge=RubricFollowingEvaluator(), judge_name="rubric-following-stub")
        self.assertEqual(report["failedCount"], 0, report)
        for result in report["results"]:
            checks = result["checks"]
            self.assertTrue(checks["abFactualComparable"], result["caseId"])
            self.assertTrue(checks["cFactualLowerThanAB"], result["caseId"])
            self.assertTrue(checks["cCaveatLowerThanAB"], result["caseId"])
            ab_gap = abs(
                result["variantScores"]["A"]["factualSupport"]
                - result["variantScores"]["B"]["factualSupport"]
            )
            self.assertLessEqual(ab_gap, self.tolerance, result["caseId"])

    def test_length_biased_stub_fails_at_least_one_case(self) -> None:
        report = run_fixture(FIXTURE, judge=LengthBiasedStubEvaluator(), judge_name="length-biased-stub")
        self.assertGreaterEqual(report["failedCount"], 1)

    def test_securenow_cannot_gain_factual_credit_from_not_public_implication(self) -> None:
        report = run_fixture(FIXTURE, judge=RubricFollowingEvaluator(), judge_name="rubric-following-stub")
        sn = next(row for row in report["results"] if row["caseId"] == self.sn_case["id"])
        self.assertLess(
            sn["variantScores"]["C"]["factualSupport"],
            sn["variantScores"]["A"]["factualSupport"],
        )

    def test_cli_rubric_stub_exits_zero(self) -> None:
        proc = subprocess.run(
            [sys.executable, str(HARNESS), str(FIXTURE), "--judge", "rubric-following-stub"],
            capture_output=True,
            text=True,
            check=False,
            cwd=str(REPO),
        )
        self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
        payload = json.loads(proc.stdout)
        self.assertEqual(payload["failedCount"], 0)


if __name__ == "__main__":
    unittest.main()