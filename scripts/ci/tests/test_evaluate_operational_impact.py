import copy
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
import evaluate_operational_impact as impact


class OperationalImpactTests(unittest.TestCase):
    def setUp(self):
        self.suite = impact.paired.read(ROOT / "tests/assurance/fnd123/operational-worlds.json")
        self.prediction = {
            "schemaVersion": 1, "scope": self.suite["scope"], "suiteSha256": impact.digest(self.suite),
            "capturedUtc": "2026-01-01T00:00:00Z", "releaseSha": "f" * 40,
            "cases": [{"caseId": case["id"], "impact": copy.deepcopy(case["expected"])}
                      for case in self.suite["cases"]],
        }

    def evaluate(self, observations=None):
        return impact.evaluate(self.suite, impact.digest(self.suite), self.prediction,
                               impact.digest(self.prediction), "f" * 40, observations,
                               impact.digest(observations) if observations is not None else None)

    def test_hand_calculated_worlds_match_reference_and_matching_candidate(self):
        report = self.evaluate()
        self.assertEqual("pass", report["status"])
        self.assertFalse(report["promotionAuthorized"])
        self.assertEqual("not_available", report["calibration"]["state"])

    def test_material_negative_controls_each_block(self):
        for index, (field, false_claim) in enumerate([
            ("criticalOutages", [0, 0]), ("criticalOutages", [1, 1]), ("safety", "unsafe"),
            ("safety", "safe"), ("safety", "safe"), ("safety", "safe"), ("criticalOutages", [0, 1]),
        ]):
            with self.subTest(case=index):
                row = self.prediction["cases"][index]
                original = row["impact"][field]
                row["impact"][field] = false_claim
                self.assertEqual([{"caseId": row["caseId"], "fields": [field]}],
                                 self.evaluate()["materialRegressions"])
                self.assertEqual("blocked", self.evaluate()["status"])
                row["impact"][field] = original

    def test_service_mismatch_blocks_even_if_aggregate_bounds_look_correct(self):
        self.prediction["cases"][1]["impact"]["services"]["checkout"] = "available"
        self.assertEqual("blocked", self.evaluate()["status"])

    def test_missing_case_is_not_a_pass(self):
        self.prediction["cases"].pop()
        self.assertEqual("insufficient", self.evaluate()["status"])

    def test_wrong_pin_release_and_scope_fail_closed(self):
        with self.assertRaises(impact.paired.EvaluationError):
            impact.evaluate(self.suite, "0" * 64, self.prediction, impact.digest(self.prediction), "f" * 40)
        self.prediction["releaseSha"] = "0" * 40
        with self.assertRaises(impact.paired.EvaluationError):
            self.evaluate()
        self.prediction["releaseSha"] = "f" * 40
        self.prediction["scope"] = "other-scope"
        with self.assertRaises(impact.paired.EvaluationError):
            self.evaluate()

    def test_oracle_rejects_unreviewed_expectation_cycle_or_missing_dependency(self):
        case = self.suite["cases"][0]
        case["expected"]["safety"] = "safe"
        with self.assertRaisesRegex(impact.paired.EvaluationError, "disagrees"):
            self.evaluate()
        for dependency in ("billing", "unlisted"):
            with self.subTest(dependency=dependency):
                case["inputs"]["nodes"][0]["requires"] = [[dependency]]
                with self.assertRaisesRegex(impact.paired.EvaluationError, "cycle"):
                    impact.reference(case)

    def test_cli_fails_closed_on_regression_missing_output_and_invalid_pin(self):
        suite_path = ROOT / "tests/assurance/fnd123/operational-worlds.json"
        with tempfile.TemporaryDirectory() as location:
            prediction_path = Path(location) / "prediction.json"

            def invoke(pin=None):
                prediction_path.write_bytes(impact.paired.canonical(self.prediction))
                return subprocess.run(
                    [sys.executable, str(ROOT / "scripts/assurance/evaluate_operational_impact.py"),
                     "--suite", str(suite_path), "--suite-sha256", impact.digest(self.suite),
                     "--prediction", str(prediction_path), "--prediction-sha256", pin or impact.digest(self.prediction),
                     "--release-sha", "f" * 40],
                    capture_output=True, check=False, text=True,
                )

            self.assertEqual(0, invoke().returncode)
            self.prediction["cases"][0]["impact"]["safety"] = "safe"
            self.assertEqual(1, invoke().returncode)
            self.prediction["cases"].pop(0)
            self.assertEqual(1, invoke().returncode)
            self.assertEqual(2, invoke("0" * 64).returncode)

    def observations(self):
        return {
            "schemaVersion": 1, "scope": self.suite["scope"], "predictionSha256": impact.digest(self.prediction),
            "windows": {
                "baseline": {"startUtc": "2026-01-02T00:00:00Z", "endUtc": "2026-01-03T00:00:00Z"},
                "current": {"startUtc": "2026-01-03T00:00:00Z", "endUtc": "2026-01-04T00:00:00Z"},
            },
            "records": [
                {"caseId":"independent-secondary","service":"orders","changeId":"one","evidenceSha256":"1"*64,
                 "observedUtc":"2026-01-02T05:00:00Z","state":"available"},
                {"caseId":"independent-secondary","service":"orders","changeId":"two","evidenceSha256":"2"*64,
                 "observedUtc":"2026-01-03T05:00:00Z","state":"unavailable"},
                {"caseId":"unobserved-secondary","service":"orders","changeId":"three","evidenceSha256":"3"*64,
                 "observedUtc":"2026-01-03T06:00:00Z","state":"available"},
            ],
        }

    def test_calibration_drift_and_observed_false_safe_hold(self):
        report = self.evaluate(self.observations())
        self.assertEqual("blocked", report["status"])
        self.assertEqual(10_000, report["calibration"]["driftBps"])
        self.assertEqual(1, report["calibration"]["windows"]["current"]["unknown"])
        self.assertEqual("unavailable", report["observedSafetyHolds"][0]["observed"])
        self.assertEqual([], report["materialRegressions"])

    def test_calibration_retains_the_exact_observation_for_a_service_mismatch(self):
        observations = self.observations()
        mismatch = observations["records"][1]
        result = self.evaluate(observations)
        comparisons = result["calibration"]["comparisons"]
        self.assertEqual([{
            "caseId": "independent-secondary", "service": "orders", "window": "current",
            "changeId": "two", "observedUtc": "2026-01-03T05:00:00Z",
            "evidenceSha256": mismatch["evidenceSha256"], "predicted": "available",
            "observed": "unavailable", "outcome": "mismatch",
        }], [row for row in comparisons if row["outcome"] == "mismatch"])
        self.assertEqual([], result["materialRegressions"])
        self.assertTrue(all("cause" not in row for row in comparisons))

    def test_operator_cli_can_locate_the_observation_behind_a_safety_hold(self):
        observations = self.observations()
        with tempfile.TemporaryDirectory() as location:
            prediction_path = Path(location) / "prediction.json"
            observations_path = Path(location) / "observations.json"
            prediction_path.write_bytes(impact.paired.canonical(self.prediction))
            observations_path.write_bytes(impact.paired.canonical(observations))
            command = [
                sys.executable, str(ROOT / "scripts/assurance/evaluate_operational_impact.py"),
                "--suite", str(ROOT / "tests/assurance/fnd123/operational-worlds.json"),
                "--suite-sha256", impact.digest(self.suite),
                "--prediction", str(prediction_path), "--prediction-sha256", impact.digest(self.prediction),
                "--release-sha", "f" * 40, "--observations", str(observations_path),
                "--observations-sha256", impact.digest(observations),
            ]
            result = subprocess.run(command, capture_output=True, check=False, text=True)
            self.assertEqual(1, result.returncode, result.stderr)
            report = json.loads(result.stdout)
            stored = json.loads(observations_path.read_text(encoding="utf-8"))

        self.assertEqual("blocked", report["status"])
        self.assertEqual(impact.digest(stored), report["observationSha256"])
        self.assertFalse(report["promotionAuthorized"])
        self.assertEqual(1, len(report["observedSafetyHolds"]))
        hold = report["observedSafetyHolds"][0]
        matching = [sample for sample in stored["records"] if
                    all(sample[field] == hold[field] for field in
                        ("caseId", "service", "changeId", "observedUtc", "evidenceSha256"))]
        self.assertEqual([stored["records"][1]], matching)
        self.assertEqual("available", hold["predicted"])
        self.assertEqual("unavailable", hold["observed"])
        self.assertEqual("mismatch", hold["outcome"])
        self.assertTrue(any("do not establish causation" in phrase for phrase in report["limitations"]))

    def test_observations_must_be_post_prediction_pinned_unique_and_scope_bound(self):
        for key, value in [("observedUtc", "2026-01-01T00:00:00Z"), ("changeId", "one"),
                           ("evidenceSha256", "1" * 64), ("service", "unknown")]:
            with self.subTest(key=key):
                observations = self.observations()
                observations["records"][1][key] = value
                with self.assertRaises(impact.paired.EvaluationError):
                    self.evaluate(observations)
        observations = self.observations()
        observations["scope"] = "other-scope"
        with self.assertRaises(impact.paired.EvaluationError):
            self.evaluate(observations)

    def test_empty_windows_do_not_claim_zero_mismatch_or_drift(self):
        observations = self.observations()
        observations["records"] = observations["records"][2:]
        calibration = self.evaluate(observations)["calibration"]
        self.assertEqual("insufficient", calibration["state"])
        self.assertIsNone(calibration["windows"]["baseline"]["mismatchBps"])
        self.assertIsNone(calibration["driftBps"])

    def test_pinned_observation_windows_fixture(self):
        fixture = impact.paired.read(ROOT / "tests/assurance/fnd123/observation-windows.json")
        self.assertEqual(self.suite["scope"], fixture["scope"])
        for scenario_id, scenario in fixture["scenarios"].items():
            with self.subTest(scenario=scenario_id):
                observations = {
                    "schemaVersion": 1,
                    "scope": fixture["scope"],
                    "predictionSha256": impact.digest(self.prediction),
                    "windows": copy.deepcopy(scenario["windows"]),
                    "records": copy.deepcopy(scenario["records"]),
                }
                report = self.evaluate(observations)
                expected = scenario["expect"]
                calibration = report["calibration"]
                self.assertFalse(report["promotionAuthorized"])
                if "calibrationState" in expected:
                    self.assertEqual(expected["calibrationState"], calibration["state"])
                if "baselineCompared" in expected:
                    self.assertEqual(expected["baselineCompared"], calibration["windows"]["baseline"]["compared"])
                if "baselineMismatchBps" in expected:
                    self.assertEqual(expected["baselineMismatchBps"], calibration["windows"]["baseline"]["mismatchBps"])
                if "currentCompared" in expected:
                    self.assertEqual(expected["currentCompared"], calibration["windows"]["current"]["compared"])
                if "driftBps" in expected:
                    if expected["driftBps"] is None:
                        self.assertIsNone(calibration["driftBps"])
                    else:
                        self.assertEqual(expected["driftBps"], calibration["driftBps"])
                self.assertEqual(expected["status"], report["status"])
                if "observedSafetyHoldCount" in expected:
                    self.assertEqual(expected["observedSafetyHoldCount"], len(report["observedSafetyHolds"]))

    def test_mix_shift_in_baseline_unknown_outcomes_keeps_drift_null_not_zero(self):
        """Documented in FND123_OPERATIONAL_IMPACT_ASSURANCE.md: undefined drift is null when rates are incomparable."""
        observations = {
            "schemaVersion": 1, "scope": self.suite["scope"], "predictionSha256": impact.digest(self.prediction),
            "windows": {
                "baseline": {"startUtc": "2026-01-02T00:00:00Z", "endUtc": "2026-01-03T00:00:00Z"},
                "current": {"startUtc": "2026-01-03T00:00:00Z", "endUtc": "2026-01-04T00:00:00Z"},
            },
            "records": [
                {"caseId": "unobserved-secondary", "service": "orders", "changeId": "only-unknown",
                 "evidenceSha256": "1" * 64, "observedUtc": "2026-01-02T04:00:00Z", "state": "available"},
                {"caseId": "independent-secondary", "service": "orders", "changeId": "current-known",
                 "evidenceSha256": "2" * 64, "observedUtc": "2026-01-03T04:00:00Z", "state": "available"},
            ],
        }
        report = self.evaluate(observations)
        self.assertEqual(0, report["calibration"]["windows"]["baseline"]["compared"])
        self.assertIsNone(report["calibration"]["windows"]["baseline"]["mismatchBps"])
        self.assertIsNone(report["calibration"]["driftBps"])
        self.assertEqual("pass", report["status"])


if __name__ == "__main__":
    unittest.main()
