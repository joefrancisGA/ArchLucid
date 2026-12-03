from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "assurance"))

from score_securenow_free_utility import CASES, CONDITIONS, score


def paired():
    return [{"reviewer": "synthetic", "case": case, "condition": condition,
             "seconds": 15 if condition == "inventory" else 8,
             "decisionCorrect": True, "evidenceCorrect": True, "unsupportedLiveClaim": False}
            for case in CASES for condition in CONDITIONS]


class SecureNowFreeUtilityTests(unittest.TestCase):
    def test_paired_correct_answers_report_the_time_delta(self):
        cases = score(paired())["cases"]
        self.assertEqual(set(CASES), cases.keys())
        self.assertTrue(all(row["comparablePairs"] == 1 and row["medianSecondsSaved"] == 7 for row in cases.values()))

    def test_fast_unsupported_or_uncited_answers_do_not_count_as_speed_wins(self):
        rows = paired()
        rows[1].update(unsupportedLiveClaim=True, seconds=1)
        rows[3].update(evidenceCorrect=False, seconds=1)
        cases = score(rows)["cases"]
        self.assertEqual(1, cases["empty"]["securenow"]["unsupportedLiveClaim"])
        for case in ("empty", "incomplete"):
            self.assertEqual(0, cases[case]["securenow"]["groundedCorrect"])
            self.assertIsNone(cases[case]["medianSecondsSaved"])

    def test_incomplete_and_duplicate_data_do_not_pass(self):
        self.assertEqual({"completeReviewers": 0, "incompleteReviewers": 1, "result": "insufficient", "cases": {}},
                         score(paired()[:-1]))
        with self.assertRaisesRegex(ValueError, "duplicate"):
            score(paired() + paired()[:1])

    def test_no_reviewer_produces_no_result(self):
        self.assertEqual("insufficient", score([])["result"])
