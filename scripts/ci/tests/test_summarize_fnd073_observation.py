"""Synthetic controls for the offline telemetry summarizer."""
import importlib.util
from pathlib import Path
import unittest

SCRIPT = Path(__file__).resolve().parents[2] / "assurance/summarize_fnd073_observation.py"
SPEC = importlib.util.spec_from_file_location("fnd073", SCRIPT)
FND073 = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(FND073)


def packet():
    rows = [
        dict(backend="durable", operation=op, count=100,
             buckets=[[100, 55], [200, 96], [400, 99], ["+Inf", 100]], outcomes={status: 100})
        for op, status in (("admit", "allowed"), ("adjudicate", "processed"))
    ]
    return dict(schema_version=1, revision="a" * 40, deployment="synthetic",
                start_utc="2026-01-01T00:00:00Z", end_utc="2026-01-01T01:00:00Z",
                scrapes_complete=True, quarantine_enforced=True, backends=["durable"], latency=rows,
                quarantine_review=dict(distinct=8, reviewed=4, confirmed_false=1, unresolved=1))


class Fnd073ObservationTests(unittest.TestCase):
    def setUp(self):
        self.data = packet()
        self.row = self.data["latency"][0]

    def result(self):
        return next(row for row in FND073.summarize(self.data)["latency"] if row["operation"] == "admit")

    def test_keeps_pinned_latency_and_reviewed_cohort_uncertainty(self):
        report = FND073.summarize(self.data)
        self.assertEqual(report["revision"], "a" * 40)
        self.assertEqual(self.result()["p95"], dict(lower_ms=100, upper_ms=200, estimate_ms=197.561))
        self.assertEqual(self.result()["budget_evidence"], "within_budget")
        self.assertEqual(report["quarantine_review"]["review_coverage"], 0.5)
        self.assertEqual(report["quarantine_review"]["reviewed_cohort_false_fraction_bounds"], [0.25, 0.5])

    def test_estimate_below_budget_can_still_straddle_it(self):
        self.row["buckets"] = [[200, 94], [300, 99], ["+Inf", 100]]
        self.assertEqual(self.result()["p95"]["estimate_ms"], 220)
        self.assertEqual(self.result()["budget_evidence"], "unresolved_bucket")

    def test_over_budget_does_not_require_finite_upper_bucket(self):
        self.row["buckets"] = [[250, 94], ["+Inf", 100]]
        self.assertEqual(self.result()["budget_evidence"], "above_budget")
        self.assertIsNone(self.result()["p95"]["estimate_ms"])

    def test_incomplete_scrapes_and_zero_samples_never_pass(self):
        self.data["scrapes_complete"] = False
        self.assertEqual(self.result()["budget_evidence"], "incomplete_scrapes")
        self.assertIsNone(self.result()["p95"])
        self.data["scrapes_complete"] = True
        self.row.update(count=0, buckets=[[100, 0], ["+Inf", 0]], outcomes={})
        self.assertEqual(self.result()["budget_evidence"], "no_samples")

    def test_separate_counter_disagreement_does_not_pass(self):
        self.row["outcomes"] = {"allowed": 97, "error": 2}
        self.assertEqual(self.result()["budget_evidence"], "counter_mismatch")
        self.assertEqual(self.result()["outcomes"]["error"], 2)

    def test_rejects_bad_finite_bucket_and_mismatched_infinity_count(self):
        self.row["buckets"] = [[180, 16], [150, 97], ["+Inf", 100]]
        with self.assertRaisesRegex(FND073.EvidenceError, "invalid_bucket_bounds"):
            self.result()
        self.row["buckets"] = [[180, 16], [220, 97], ["+Inf", 99]]
        with self.assertRaisesRegex(FND073.EvidenceError, "histogram_count_mismatch"):
            self.result()

    def test_rejects_duplicate_backend_operation(self):
        self.data["latency"][1] = self.row
        with self.assertRaisesRegex(FND073.EvidenceError, "latency_coverage"):
            self.result()

    def test_unreviewed_cases_are_not_reported_as_zero_false_fraction(self):
        self.data["quarantine_review"].update(reviewed=0, confirmed_false=0, unresolved=0)
        result = FND073.summarize(self.data)["quarantine_review"]
        self.assertEqual(result["review_coverage"], 0)
        self.assertIsNone(result["reviewed_cohort_false_fraction_bounds"])
        self.data["quarantine_review"]["confirmed_false"] = 1
        with self.assertRaisesRegex(FND073.EvidenceError, "review_count_mismatch"):
            self.result()

    def test_rejects_unsupported_provider_outcome_and_reversed_window(self):
        self.row["outcomes"] = {"private-provider-name": 100}
        with self.assertRaisesRegex(FND073.EvidenceError, "invalid_outcomes"):
            self.result()
        self.data["end_utc"] = self.data["start_utc"]
        with self.assertRaisesRegex(FND073.EvidenceError, "invalid_utc_window"):
            self.result()
