"""Exercise the built FND-087 CLI against the independent worked-ordering fixture."""
from copy import deepcopy
from decimal import Decimal
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
FIXTURE = ROOT / "ArchLucid.Application.Tests/InfraEvidence/Fixtures/RemediationRiskRanking.v1.json"
FIXTURE_SHA256 = "c00c7e4a6012709d86e88063ae43aaf62ec09f93cc7d4b63d74e943ef422a21e"
RUNNER = Path(sys.argv.pop(1)).resolve() if __name__ == "__main__" and len(sys.argv) > 1 else None


def make_input(worked):
    shared = worked["sharedEvidence"]
    evidence = {key: shared[key] for key in ("exploitability", "businessCriticality", "blastRadius", "automation",
                                             "verifiedCompensatingControls")}
    metadata = [{"key": key, "value": shared[source]} for key, source in (
        ("knownExploitation", "knownExploitation"), ("identityControlPlaneImpact", "identityImpact"),
        ("dataSensitivity", "dataSensitivity"))]
    return {
        "schemaVersion": 1, "cohortId": "worked-ranking", "evidenceClass": "synthetic",
        "profiles": [
            {"id": profile["id"], "weightOverrides": profile["weightOverrides"] or {}, "findings": [
                {**finding, **evidence, "metadata": metadata, "hasActiveException": False,
                 "legacyCompensatingControlsPresent": False} for finding in worked["findings"]]}
            for profile in worked["profiles"]
        ],
    }


class CalibrationCliTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        if RUNNER is None or not RUNNER.is_file():
            raise RuntimeError("Provide the compiled RemediationRankingCalibration.dll as the first argument.")
        raw = FIXTURE.read_bytes().replace(b"\r\n", b"\n")
        if hashlib.sha256(raw).hexdigest() != FIXTURE_SHA256:
            raise RuntimeError("The independent worked cohort does not match its pin.")
        cls.worked = json.loads(raw, parse_float=Decimal)

    def setUp(self):
        self.cohort = make_input(json.loads(FIXTURE.read_bytes()))

    def run_cli(self, cohort=None, *, pin=None, raw=None):
        if raw is None:
            raw = json.dumps(self.cohort if cohort is None else cohort, indent=2).encode("utf-8")
        actual_pin = hashlib.sha256(raw).hexdigest()
        with tempfile.TemporaryDirectory() as scratch:
            path = Path(scratch) / "input.json"
            path.write_bytes(raw)
            result = subprocess.run(["dotnet", str(RUNNER), str(path), "--sha256", pin or actual_pin],
                                    capture_output=True, text=True, timeout=10, check=False)
            self.assertEqual(raw, path.read_bytes())
            self.assertEqual(["input.json"], [file.name for file in Path(scratch).iterdir()])
        return result, actual_pin

    def report(self, cohort=None):
        proc, digest = self.run_cli(cohort)
        self.assertEqual(0, proc.returncode, proc.stderr)
        self.assertEqual("", proc.stderr)
        report = json.loads(proc.stdout, parse_float=Decimal)
        self.assertEqual(digest, report["cohortSha256"])
        self.assertIs(report["activationAuthorized"], False)
        return report

    def test_worked_score_tiers_bounds_and_order_reversals(self):
        report = self.report()
        self.assertEqual("IE15-priority-v1", report["legacyRule"])
        self.assertEqual("IE15-priority-v2-shadow", report["advisoryRule"])
        observed = {profile["id"]: profile for profile in report["profiles"]}
        for expected in self.worked["profiles"]:
            profile = observed[expected["id"]]
            self.assertEqual("compared", profile["status"])
            self.assertEqual(expected["legacyOrder"], profile["legacyTiers"])
            self.assertEqual(expected["urgencyOrder"], profile["urgencyTiers"])
            self.assertEqual(expected["executionOrder"], profile["executionRiskTiers"])
            rows = {finding["id"]: finding for finding in profile["findings"]}
            for key, values in expected["expected"].items():
                self.assertEqual(values["legacy"], rows[key]["legacyScore"])
                self.assert_axis(rows[key]["urgency"], values, "urgencyPoints", expected["urgencyWeightTotal"])
                self.assert_axis(rows[key]["executionRisk"], values, "executionRisk", 1)

        default = observed["default"]
        self.assertEqual({"comparableFindings": 4, "strictReversals": 2,
                          "legacyTiesResolved": 0, "urgencyTiesIntroduced": 2}, default["comparison"])
        rows = {row["id"]: row for row in default["findings"]}
        self.assertEqual(2, rows["elevated-exposure"]["urgencyRankChange"])
        self.assertIsNone(rows["unverified-exposure"]["comparableLegacyRank"])
        self.assertIsNone(rows["unverified-exposure"]["urgencyRankChange"])
        self.assertEqual("Missing", rows["unverified-rollback"]["executionRisk"]["unresolved"][0]["evidence"])
        self.assertNotIn("tenantId", json.dumps(report, default=str))

    def assert_axis(self, observed, expected, score_key, denominator):
        point = expected.get(score_key)
        bounds = expected.get(score_key + "Range", [point, point])
        if point is None:
            self.assertIsNone(observed["score"])
        else:
            self.assertAlmostEqual(Decimal(point) / denominator, observed["score"], places=26)
        self.assertAlmostEqual(Decimal(bounds[0]) / denominator, observed["lowerBound"], places=26)
        self.assertAlmostEqual(Decimal(bounds[1]) / denominator, observed["upperBound"], places=26)

    def test_input_order_does_not_change_profiles_or_comparisons(self):
        first = self.report()
        changed = deepcopy(self.cohort)
        changed["profiles"].reverse()
        for profile in changed["profiles"]:
            profile["findings"].reverse()
            for finding in profile["findings"]:
                finding["metadata"].reverse()
        second = self.report(changed)
        self.assertNotEqual(first["cohortSha256"], second["cohortSha256"])
        self.assertEqual(first["profiles"], second["profiles"])

    def test_profiles_keep_separate_finding_populations(self):
        self.cohort["profiles"][1]["findings"] = self.cohort["profiles"][1]["findings"][:1]
        profiles = {item["id"]: item for item in self.report()["profiles"]}
        self.assertEqual(5, profiles["default"]["findingCount"])
        self.assertEqual(1, profiles["severity-emphasis"]["findingCount"])
        self.assertEqual(0, profiles["severity-emphasis"]["comparison"]["strictReversals"])

    def test_incompatible_profiles_are_identified_without_defaulting_weights(self):
        self.cohort["profiles"][0]["weightOverrides"] = {"Severity": 1.25}
        self.cohort["profiles"][1]["weightOverrides"] = {"NotAWeight": 0.1}
        self.cohort["profiles"][2]["weightOverrides"] = {"RemediationRisk": 0.1, "remediationrisk": 0.2}
        expected = {"default": "weight_out_of_range", "severity-emphasis": "unknown_weight_factor",
                    "rollback-emphasis": "duplicate_weight_factor"}
        for profile in self.report()["profiles"]:
            self.assertEqual("unsupported_weight_profile", profile["status"])
            self.assertEqual([expected[profile["id"]]], profile["blockers"])
            self.assertNotIn("findings", profile)

    def test_missing_control_conflicting_metadata_and_unknown_automation_are_not_ranked_as_zero(self):
        profile = self.cohort["profiles"][0]
        finding = profile["findings"][0]
        finding["metadata"] = [*finding["metadata"], {"key": "known_exploitation", "value": "true"}]
        finding.update(hasActiveException=True, legacyCompensatingControlsPresent=True,
                       verifiedCompensatingControls=None, automation="unknown-automation-fixture")
        result = self.report()["profiles"][0]
        row = next(row for row in result["findings"] if row["id"] == finding["id"])
        self.assertEqual(Decimal("0.13"), row["legacyScore"])
        self.assertIsNone(row["urgency"]["score"])
        self.assertIsNone(row["executionRiskRank"])
        self.assertEqual({"KnownExploitation": "Conflicting", "CompensatingControls": "Missing"},
                         {item["factor"]: item["evidence"] for item in row["urgency"]["unresolved"]})
        self.assertEqual("Unrecognized", row["executionRisk"]["unresolved"][0]["evidence"])
        self.assertNotIn("unknown-automation-fixture", json.dumps(result, default=str))

    def test_axis_without_weights_has_no_point_or_interval(self):
        self.cohort["profiles"][0]["weightOverrides"] = {"RemediationComplexity": 0, "RemediationRisk": 0}
        profile = self.report()["profiles"][0]
        self.assertFalse(profile["executionRiskTiers"])
        for row in profile["findings"]:
            self.assertEqual("unweighted_axis", row["executionRisk"]["status"])
            self.assertIsNone(row["executionRisk"]["lowerBound"])
            self.assertIsNone(row["executionRisk"]["upperBound"])

    def with_review_cutoff(self):
        profile = self.cohort["profiles"][0]
        profile["reviewCutoff"] = {"capacity": 2, "candidateWeightOverrides": {"InternetExposure": 0.1, "Severity": 0.7}}
        template = profile["findings"][0]
        common = dict(rollbackDefined=True)
        profile["findings"] = [
            {**template, **common, "id": "retained", "severity": "critical", "exposure": "high",
             "reviewPriority": True},
            {**template, **common, "id": "observed", "severity": "low", "exposure": "high",
             "reachability": "verified_reachable", "reachabilityEvidenceRef": "proof-1", "reviewPriority": False},
            {**template, **common, "id": "entrant", "severity": "high", "exposure": "medium",
             "reviewPriority": True},
        ]
        profile["weightOverrides"] = {"Severity": 0, "InternetExposure": 0.1}
        # The baseline ties two High-exposure rows, but that tier fits entirely in K=2.
        return profile

    def test_review_cutoff_surfaces_verified_displacement_despite_priority_gain(self):
        profile = self.with_review_cutoff()
        full_report = self.report()
        report = full_report["profiles"][0]["reviewCutoff"]
        self.assertEqual("compared", report["status"])
        self.assertEqual(2, report["capacity"])
        self.assertEqual([{"id": "observed", "reachability": "verified_reachable"}], report["displaced"])
        self.assertEqual([{"id": "entrant", "reachability": "unknown"}], report["entered"])
        self.assertEqual(1, report["baselineReviewPriorities"])
        self.assertEqual(2, report["candidateReviewPriorities"])
        self.assertEqual(Decimal("0.7"), report["candidateEffectiveWeights"]["Severity"])
        self.assertNotIn("proof-1", json.dumps(full_report, default=str))
        profile["findings"].reverse()
        self.assertEqual(report, self.report()["profiles"][0]["reviewCutoff"])

    def test_review_cutoff_withholds_membership_when_a_tie_straddles_capacity(self):
        profile = self.with_review_cutoff()
        profile["reviewCutoff"]["capacity"] = 1
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("ambiguous_cutoff_tie", result["status"])
        self.assertEqual(["observed", "retained"], result["baselineBoundaryTie"])
        self.assertNotIn("displaced", result)

    def test_review_cutoff_does_not_infer_reachability_from_exposure_or_missing_labels(self):
        profile = self.with_review_cutoff()
        del profile["findings"][1]["reachabilityEvidenceRef"]
        del profile["findings"][1]["reviewPriority"]
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual([{"id": "observed", "reachability": "unknown"}], result["displaced"])
        self.assertIsNone(result["baselineReviewPriorities"])

    def test_review_cutoff_rejects_invalid_capacity_and_does_not_default_invalid_weights(self):
        profile = self.with_review_cutoff()
        profile["reviewCutoff"]["capacity"] = 4
        proc, _ = self.run_cli()
        self.assertEqual((2, ""), (proc.returncode, proc.stdout))
        profile["reviewCutoff"]["capacity"] = 2
        profile["reviewCutoff"]["candidateWeightOverrides"]["typo"] = 0.5
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("unsupported_candidate_weight_profile", result["status"])
        self.assertEqual(["unknown_weight_factor"], result["blockers"])
        self.assertNotIn("displaced", result)

    def with_historical_cutoff(self):
        profile = self.with_review_cutoff()
        profile["rankedAt"] = "2026-12-07T12:00:00Z"
        for finding in profile["findings"]:
            finding.update(scoringSnapshotAvailableAt="2026-12-07T11:30:00Z",
                           exposureAvailableAt="2026-12-07T12:00:00Z")
        return profile, profile["findings"][1]

    def test_backfilled_thursday_evidence_does_not_change_monday_scores_or_membership(self):
        _, observed = self.with_historical_cutoff()
        observed.update(reachabilityObservedAt="2026-12-07T10:00:00Z",
                        reachabilityAvailableAt="2026-12-10T14:00:00Z",
                        exposureAvailableAt="2026-12-10T14:00:00Z")
        replay = self.report()["profiles"][0]
        self.assertEqual([{"id": "observed", "reachability": "verified_reachable"}],
                         replay["historicalEvidence"]["laterReachabilityOutcomes"])
        self.assertEqual([{"id": "observed", "field": "exposure", "reason": "after_cutoff"},
                          {"id": "observed", "field": "reachability", "reason": "after_cutoff"}],
                         replay["historicalEvidence"]["withheldInputs"])
        old_row = next(row for row in replay["findings"] if row["id"] == "observed")
        self.assertIn({"factor": "InternetExposure", "evidence": "Missing", "weighted": True},
                      old_row["urgency"]["unresolved"])

        for key in ("exposure", "exposureAvailableAt", "reachability", "reachabilityEvidenceRef",
                    "reachabilityObservedAt", "reachabilityAvailableAt"):
            del observed[key]
        without_future = self.report()["profiles"][0]
        for field in ("legacyTiers", "urgencyTiers", "findings", "reviewCutoff"):
            self.assertEqual(without_future[field], replay[field])
        self.assertEqual([], without_future["historicalEvidence"]["laterReachabilityOutcomes"])

        observed["exposure"] = "high"
        without_timestamp = self.report()["profiles"][0]
        self.assertEqual([{"id": "observed", "field": "exposure", "reason": "availability_unknown"}],
                         without_timestamp["historicalEvidence"]["withheldInputs"])
        self.assertEqual(without_future["findings"], without_timestamp["findings"])
        self.assertEqual(without_future["reviewCutoff"], without_timestamp["reviewCutoff"])

    def test_on_time_exposure_is_usable_but_reachability_needs_on_time_availability(self):
        _, observed = self.with_historical_cutoff()
        observed["reachabilityObservedAt"] = "2026-12-07T10:00:00Z"
        unknown = self.report()["profiles"][0]
        self.assertEqual([{"id": "observed", "reachability": "unknown"}], unknown["reviewCutoff"]["displaced"])
        self.assertEqual([{"id": "observed", "field": "reachability", "reason": "availability_unknown"}],
                         unknown["historicalEvidence"]["withheldInputs"])
        observed["reachabilityAvailableAt"] = "2026-12-07T12:00:00.0000000Z"
        known = self.report()["profiles"][0]
        self.assertEqual([{"id": "observed", "reachability": "verified_reachable"}], known["reviewCutoff"]["displaced"])
        self.assertEqual(known["legacyTiers"], unknown["legacyTiers"])
        self.assertEqual([], known["historicalEvidence"]["withheldInputs"])

    def test_historical_replay_withholds_comparison_when_base_snapshot_cannot_be_proven(self):
        profile, observed = self.with_historical_cutoff()
        del observed["scoringSnapshotAvailableAt"]
        del observed["reachability"]
        profile["findings"][2]["scoringSnapshotAvailableAt"] = "2026-12-10T12:00:00Z"
        result = self.report()["profiles"][0]
        self.assertEqual("historical_snapshot_unavailable", result["status"])
        self.assertEqual(3, result["findingCount"])
        self.assertEqual([{"id": "entrant", "field": "scoring_snapshot", "reason": "after_cutoff"},
                          {"id": "observed", "field": "scoring_snapshot", "reason": "availability_unknown"}],
                         result["historicalEvidence"]["withheldInputs"])
        self.assertNotIn("reviewCutoff", result)
        self.assertNotIn("findings", result)

    def test_historical_replay_rejects_ambiguous_or_inconsistent_timestamps(self):
        profile, observed = self.with_historical_cutoff()
        profile["rankedAt"] = "2026-12-07T12:00:00"
        proc, _ = self.run_cli()
        self.assertEqual((2, ""), (proc.returncode, proc.stdout))
        del profile["rankedAt"]
        proc, _ = self.run_cli()
        self.assertEqual((2, ""), (proc.returncode, proc.stdout))
        profile["rankedAt"] = "2026-12-07T12:00:00Z"
        observed.update(reachabilityObservedAt="2026-12-10T14:00:00Z",
                        reachabilityAvailableAt="2026-12-07T12:00:00Z")
        proc, _ = self.run_cli()
        self.assertEqual((2, ""), (proc.returncode, proc.stdout))

    def test_historical_miss_diagnostics_distinguish_timing_handoff_and_scoring(self):
        profile, observed = self.with_historical_cutoff()
        profile["weightOverrides"] = {"Severity": 0.7, "InternetExposure": 0.1}
        profile["reviewCutoff"] = {"capacity": 1, "candidateWeightOverrides": profile["weightOverrides"].copy()}
        profile["findings"] = profile["findings"][:1]
        reviewed = {**observed, "reviewPriority": True, "reachabilityDecisive": True,
                    "reachabilityObservedAt": "2026-12-07T10:00:00Z",
                    "reachabilityAvailableAt": "2026-12-07T12:00:00Z"}
        for token, overrides in (
            ("late", {"reachabilityAvailableAt": "2026-12-10T12:00:00Z"}),
            ("handoff", {"rankerExposureTraceComplete": True, "rankerExposureEvidenceRef": "other-proof"}),
            ("scored", {"rankerExposureTraceComplete": True, "rankerExposureEvidenceRef": "proof-1"}),
            ("unknown", {"rankerExposureEvidenceRef": "proof-1"}),
            ("unusable", {"rankerExposureTraceComplete": True, "rankerExposureEvidenceRef": "proof-1",
                          "exposure": "not-a-scoring-value"}),
            ("zero-exposure", {"rankerExposureTraceComplete": True, "rankerExposureEvidenceRef": "proof-1",
                               "exposure": "none"}),
            ("conflict", {"rankerExposureTraceComplete": True, "rankerExposureEvidenceRef": "proof-1",
                          "reachabilityAvailableAt": "2026-12-10T12:00:00Z"}),
            ("other-priority", {"reachabilityDecisive": False}),
            ("unreviewed", {"reviewPriority": None, "reachabilityDecisive": None}),
        ):
            profile["findings"].append({**reviewed, "id": token, **overrides})
        report = self.report()["profiles"][0]
        result = report["reviewCutoff"]
        self.assertEqual("compared", result["status"])
        expected = {
            "belowCutoff": 9, "reviewedBelowCutoff": 8, "missedReviewedPriorities": 8,
            "reviewedPrioritiesWithoutReachabilityAssessment": 0,
            "reachabilityMisses": [
                {"id": "conflict", "stage": "receipt_inconsistent"},
                {"id": "handoff", "stage": "available_not_received"},
                {"id": "late", "stage": "available_after_cutoff"},
                {"id": "scored", "stage": "reached_scoring"},
                {"id": "unknown", "stage": "receipt_unknown"},
                {"id": "unusable", "stage": "receipt_inconsistent"},
                {"id": "zero-exposure", "stage": "receipt_inconsistent"},
            ],
        }
        self.assertEqual({"baseline": expected, "candidate": expected}, result["missDiagnostics"])
        self.assertNotIn("proof-1", json.dumps(report, default=str))

        for finding in profile["findings"]:
            for field in ("rankerExposureTraceComplete", "rankerExposureEvidenceRef", "reachabilityDecisive"):
                finding.pop(field, None)
        without_trace = self.report()["profiles"][0]
        self.assertEqual(report["findings"], without_trace["findings"])
        self.assertEqual([], without_trace["reviewCutoff"]["missDiagnostics"]["baseline"]["reachabilityMisses"])
        for field in ("entered", "displaced", "baselineReviewPriorities", "candidateReviewPriorities"):
            self.assertEqual(result[field], without_trace["reviewCutoff"][field])

    def test_miss_diagnostics_compare_each_side_against_its_own_cutoff(self):
        profile, observed = self.with_historical_cutoff()
        observed.update(reviewPriority=True, reachabilityDecisive=True,
                        reachabilityObservedAt="2026-12-07T10:00:00Z",
                        reachabilityAvailableAt="2026-12-07T12:00:00Z",
                        rankerExposureTraceComplete=True, rankerExposureEvidenceRef="proof-1")
        profile["findings"][2]["reachabilityDecisive"] = True
        diagnostics = self.report()["profiles"][0]["reviewCutoff"]["missDiagnostics"]
        self.assertEqual([{"id": "entrant", "stage": "availability_unknown"}],
                         diagnostics["baseline"]["reachabilityMisses"])
        self.assertEqual([{"id": "observed", "stage": "reached_scoring"}],
                         diagnostics["candidate"]["reachabilityMisses"])

    def with_reachability_sensitivity_experiment(self):
        profile, observed = self.with_historical_cutoff()
        weights = {"Severity": 0.04, "InternetExposure": 0.1, "DataSensitivity": 0}
        profile["weightOverrides"] = weights
        profile["reviewCutoff"]["candidateWeightOverrides"] = weights.copy()
        profile["reviewCutoff"]["verifiedReachabilitySensitivityBonus"] = 0.15
        retained, _, entrant = profile["findings"]
        for finding in (retained, observed):
            finding["businessCriticality"] = "critical"
        observed.update(reachabilityObservedAt="2026-12-07T10:00:00Z",
                        reachabilityAvailableAt="2026-12-07T12:00:00Z")
        entrant.update(reachability="verified_reachable", reachabilityEvidenceRef="entrant-proof",
                       reachabilityObservedAt="2026-12-07T10:00:00Z",
                       reachabilityAvailableAt="2026-12-07T12:00:00Z")
        entrant["metadata"] = [item for item in entrant["metadata"] if item["key"] != "dataSensitivity"] + [
            {"key": "dataSensitivity", "value": "high"},
        ]
        return profile, entrant

    def test_interaction_changes_only_the_candidate_and_reports_verified_displacement(self):
        profile, entrant = self.with_reachability_sensitivity_experiment()
        for token, overrides in (
            ("no-proof", {"reachabilityEvidenceRef": None}),
            ("late", {"reachabilityAvailableAt": "2026-12-10T12:00:00Z"}),
            ("conflict", {"metadata": [*entrant["metadata"], {"key": "data_sensitivity", "value": "none"}]}),
            ("unknown-sensitivity", {"metadata": [item for item in entrant["metadata"] if item["key"] != "dataSensitivity"]}),
        ):
            profile["findings"].append({**entrant, "id": token, **overrides})
        replay = self.report()["profiles"][0]
        cutoff = replay["reviewCutoff"]
        self.assertEqual("compared", cutoff["status"])
        self.assertEqual([{"id": "observed", "reachability": "verified_reachable"}], cutoff["displaced"])
        self.assertEqual([{"id": "entrant", "reachability": "verified_reachable"}], cutoff["entered"])
        self.assertEqual((1, 2), (cutoff["baselineReviewPriorities"], cutoff["candidateReviewPriorities"]))
        experiment = cutoff["interactionExperiment"]
        self.assertEqual(Decimal("0.15"), experiment["configuredBonus"])
        row = next(row for row in replay["findings"] if row["id"] == "entrant")
        self.assertEqual([{"id": "entrant", "scoreBefore": row["legacyScore"],
                           "scoreAfter": row["legacyScore"] + Decimal("0.15"),
                           "appliedBonus": Decimal("0.15")}], experiment["adjustments"])
        self.assertNotIn("entrant-proof", json.dumps(replay, default=str))

        del profile["reviewCutoff"]["verifiedReachabilitySensitivityBonus"]
        control = self.report()["profiles"][0]
        self.assertEqual(replay["findings"], control["findings"])
        self.assertEqual([], control["reviewCutoff"]["displaced"])

    def test_interaction_caps_the_candidate_at_one_and_refuses_mixed_weight_changes(self):
        profile, entrant = self.with_reachability_sensitivity_experiment()
        profile["reviewCutoff"]["verifiedReachabilitySensitivityBonus"] = 1
        cutoff = self.report()["profiles"][0]["reviewCutoff"]
        row = cutoff["interactionExperiment"]["adjustments"][0]
        self.assertEqual(1, row["scoreAfter"])
        self.assertEqual(1 - row["scoreBefore"], row["appliedBonus"])

        profile["findings"].append({**entrant, "id": "second-entrant", "reachabilityEvidenceRef": "second-proof"})
        profile["reviewCutoff"]["capacity"] = 1
        tied = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("ambiguous_cutoff_tie", tied["status"])
        self.assertEqual(["entrant", "second-entrant"], tied["candidateBoundaryTie"])
        self.assertEqual(2, len(tied["interactionExperiment"]["adjustments"]))
        self.assertNotIn("displaced", tied)

        profile["reviewCutoff"]["candidateWeightOverrides"]["Severity"] = 0.1
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("interaction_requires_matched_weights", result["status"])
        self.assertNotIn("displaced", result)

    def test_interaction_requires_a_bounded_opt_in_and_historical_replay(self):
        profile, _ = self.with_reachability_sensitivity_experiment()
        for invalid in (0, -0.1, 1.1):
            profile["reviewCutoff"]["verifiedReachabilitySensitivityBonus"] = invalid
            proc, _ = self.run_cli()
            self.assertEqual((2, ""), (proc.returncode, proc.stdout))
        self.setUp()
        untimed = self.with_review_cutoff()
        untimed["reviewCutoff"]["verifiedReachabilitySensitivityBonus"] = 0.15
        proc, _ = self.run_cli()
        self.assertEqual((2, ""), (proc.returncode, proc.stdout))

    def test_wrong_pin_fails_before_any_scoring(self):
        proc, _ = self.run_cli(pin="0" * 64)
        self.assertEqual(2, proc.returncode)
        self.assertEqual("", proc.stdout)
        self.assertIn("digest", proc.stderr)

    def test_missing_profile_weights_duplicate_json_and_unexpected_fields_fail_closed(self):
        bad = deepcopy(self.cohort)
        del bad["profiles"][0]["weightOverrides"]
        variants = [json.dumps(bad).encode(), b'{"schemaVersion":1,"schemaVersion":1}',
                    json.dumps({**self.cohort, "private_field_fixture": "hidden-value"}).encode()]
        for payload in variants:
            with self.subTest(size=len(payload)):
                proc, _ = self.run_cli(raw=payload)
                self.assertEqual(2, proc.returncode)
                self.assertEqual("", proc.stdout)
                self.assertNotIn("private_field_fixture", proc.stderr)
                self.assertNotIn("hidden-value", proc.stderr)

    def test_duplicate_finding_tokens_within_one_profile_reject_the_export(self):
        self.cohort["profiles"][0]["findings"].append(self.cohort["profiles"][0]["findings"][0])
        proc, _ = self.run_cli()
        self.assertEqual(2, proc.returncode)
        self.assertEqual("", proc.stdout)
        self.assertIn("duplicate finding", proc.stderr)

    def with_below_cutoff_sampling(self, *, capacity=2, seed="recorded-pre-review-seed-v1", just_below=5, deeper=5):
        profile, _ = self.with_historical_cutoff()
        profile["reviewCutoff"]["capacity"] = capacity
        profile["reviewCutoff"]["candidateWeightOverrides"] = profile["weightOverrides"].copy()
        profile["reviewCutoff"]["belowCutoffSampling"] = {
            "seed": seed,
            "justBelowCount": just_below,
            "deeperCount": deeper,
        }
        template = profile["findings"][0]
        common = {"rollbackDefined": True, "scoringSnapshotAvailableAt": "2026-12-07T11:30:00Z",
                  "exposureAvailableAt": "2026-12-07T12:00:00Z"}
        profile["findings"] = profile["findings"][:2]
        profile["findings"].append({**template, **common, "id": "just-below-a", "severity": "medium", "exposure": "low"})
        profile["findings"].append({**template, **common, "id": "just-below-b", "severity": "medium", "exposure": "low"})
        for index in range(8):
            profile["findings"].append({**template, **common, "id": f"deeper-{index:02d}",
                                        "severity": "low", "exposure": "none"})
        return profile

    def sampling_from(self):
        cutoff = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("compared", cutoff["status"])
        return cutoff["belowCutoffSampling"]

    def test_below_cutoff_sampling_excludes_top_k_and_avoids_duplicates(self):
        self.with_below_cutoff_sampling()
        report = self.report()
        profile = report["profiles"][0]
        sampling = profile["reviewCutoff"]["belowCutoffSampling"]
        self.assertEqual("compared", sampling["status"])
        manifest = sampling["auditManifest"]
        selected = [item for band in manifest["selectedIds"].values() for item in band]
        top_k = {row["id"] for row in profile["findings"] if row["legacyRank"] <= profile["reviewCutoff"]["capacity"]}
        self.assertFalse(top_k.intersection(selected))
        self.assertEqual(len(selected), len(set(selected)))
        self.assertEqual(7, len(selected))

    def test_below_cutoff_sampling_is_reproducible_when_inputs_reorder(self):
        profile = self.with_below_cutoff_sampling(seed="reorder-proof-seed")
        first = self.sampling_from()
        profile["findings"].reverse()
        second = self.sampling_from()
        self.assertEqual(first["auditManifest"]["selectedIds"], second["auditManifest"]["selectedIds"])

    def test_below_cutoff_sampling_reports_undersized_bands_without_borrowing(self):
        profile = self.with_below_cutoff_sampling(just_below=5, deeper=5)
        sampling = self.sampling_from()
        shortfalls = sampling["auditManifest"]["shortfalls"]
        self.assertEqual(3, shortfalls["justBelowCutoff"]["shortfall"])
        self.assertNotIn("deeperQueue", shortfalls)
        self.assertEqual(2, len(sampling["auditManifest"]["selectedIds"]["justBelowCutoff"]))
        self.assertEqual(5, len(sampling["auditManifest"]["selectedIds"]["deeperQueue"]))

    def test_below_cutoff_sampling_withholds_on_ambiguous_baseline_cutoff_tie(self):
        profile = self.with_below_cutoff_sampling(capacity=1)
        profile["findings"][0]["severity"] = profile["findings"][1]["severity"] = "critical"
        profile["findings"][0]["exposure"] = profile["findings"][1]["exposure"] = "high"
        cutoff = self.report()["profiles"][0]["reviewCutoff"]
        self.assertEqual("ambiguous_cutoff_tie", cutoff["status"])
        self.assertEqual("withheld", cutoff["belowCutoffSampling"]["status"])
        self.assertEqual("ambiguous_baseline_cutoff_tie", cutoff["belowCutoffSampling"]["reason"])

    def test_reviewer_packet_omits_ranking_and_sampling_fields(self):
        self.with_below_cutoff_sampling()
        packet = self.sampling_from()["reviewerPacket"]
        payload = json.dumps(packet, default=str)
        for forbidden in ("legacyScore", "legacyRank", "urgencyRank", "reviewPriority", "justBelowCutoff",
                          "deeperQueue", "sampling", "candidate", "displaced", "entered"):
            self.assertNotIn(forbidden, payload)

    def test_below_cutoff_sampling_ignores_candidate_weights_and_review_labels(self):
        profile = self.with_below_cutoff_sampling(seed="immutable-selection-seed")
        baseline_manifest = self.sampling_from()["auditManifest"]
        for finding in profile["findings"]:
            finding["reviewPriority"] = True
        self.assertEqual(baseline_manifest, self.sampling_from()["auditManifest"])
        profile["reviewCutoff"]["candidateWeightOverrides"] = {"InternetExposure": 0.11, "Severity": 0.0}
        self.assertEqual(baseline_manifest, self.sampling_from()["auditManifest"])

    def test_sampled_miss_diagnostics_withhold_when_top_k_labels_incomplete(self):
        profile = self.with_below_cutoff_sampling()
        for finding in profile["findings"][:2]:
            finding.pop("reviewPriority", None)
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertIsNotNone(result["topKCoverageGap"])
        self.assertEqual("withheld_incomplete_top_k_labels", result["sampledMissDiagnostics"]["status"])

    def test_sampled_miss_diagnostics_count_reviewed_priorities_by_band(self):
        profile = self.with_below_cutoff_sampling(just_below=2, deeper=2)
        profile["findings"][0]["reviewPriority"] = False
        profile["findings"][1]["reviewPriority"] = False
        manifest = self.sampling_from()["auditManifest"]
        for band, tokens in manifest["selectedIds"].items():
            for index, token in enumerate(tokens):
                finding = next(item for item in profile["findings"] if item["id"] == token)
                finding["reviewPriority"] = index == 0
                if band == "justBelowCutoff" and index == 0:
                    finding["reachabilityDecisive"] = True
        result = self.report()["profiles"][0]["reviewCutoff"]
        self.assertIsNone(result["topKCoverageGap"])
        sampled = result["sampledMissDiagnostics"]
        self.assertEqual("sample_counts_not_extrapolated_to_queue", sampled["note"])
        for band, tokens in manifest["selectedIds"].items():
            self.assertEqual({"selected": len(tokens), "reviewed": len(tokens), "missedPriorities": min(1, len(tokens))},
                             sampled["bandOutcomes"][band])

    def dual_window_template(self):
        template = self.cohort["profiles"][0]["findings"][0]
        common = {
            **template,
            "rollbackDefined": True,
            "scoringSnapshotAvailableAt": "2026-12-07T11:30:00Z",
            "exposureAvailableAt": "2026-12-07T12:00:00Z",
            "hasActiveException": False,
            "legacyCompensatingControlsPresent": False,
        }
        weights = {"Severity": 0.7, "InternetExposure": 0.1}
        payload = {
            "schemaVersion": 1,
            "cohortId": "dual-window-fixture",
            "evidenceClass": "reviewed-export",
            "profiles": [],
            "dualWindowReplay": {
                "capacity": 2,
                "baselineWeightOverrides": weights,
                "candidateWeightOverrides": dict(weights),
                "unionRemainderSampling": {
                    "seed": "dual-window-seed-v1",
                    "justBelowCount": 1,
                    "deeperCount": 1,
                },
                "windows": [],
            },
        }
        return payload, common, weights

    def report_dual(self, payload):
        proc, _ = self.run_cli(payload)
        self.assertEqual(0, proc.returncode, proc.stderr)
        report = json.loads(proc.stdout, parse_float=Decimal)
        self.assertIn("dualWindowReplay", report)
        return report["dualWindowReplay"]

    def test_dual_window_candidate_regression_on_identical_ranker_inputs(self):
        payload, common, weights = self.dual_window_template()
        findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": True},
            {**common, "id": "below-a", "severity": "medium", "exposure": "low", "reviewPriority": False},
            {**common, "id": "below-b", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        window = {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings}
        payload["dualWindowReplay"]["windows"] = [window, {**window, "id": "after"}]
        replay = self.report_dual(payload)
        self.assertEqual("compared", replay["status"])
        before = next(item for item in replay["windows"] if item["id"] == "before")
        within = before["withinWindowComparison"]
        self.assertEqual("compared", within["status"])
        self.assertEqual(0, within["reviewedPriorityDifference"])
        self.assertEqual([], within["reviewedPrioritiesGained"])
        self.assertEqual([], within["reviewedPrioritiesDisplaced"])

    def test_dual_window_hand_calculated_base_rate_drop_with_unchanged_capture_at_k(self):
        payload, common, weights = self.dual_window_template()
        payload["dualWindowReplay"]["capacity"] = 4
        payload["dualWindowReplay"]["unionRemainderSampling"]["justBelowCount"] = 0
        payload["dualWindowReplay"]["unionRemainderSampling"]["deeperCount"] = 0
        before_findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": True},
            {**common, "id": "below-a", "severity": "medium", "exposure": "low", "reviewPriority": True},
            {**common, "id": "below-b", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        after_findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": False},
            {**common, "id": "below-a", "severity": "medium", "exposure": "low", "reviewPriority": False},
            {**common, "id": "below-b", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": before_findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": after_findings},
        ]
        replay = self.report_dual(payload)
        before = next(item for item in replay["windows"] if item["id"] == "before")
        after = next(item for item in replay["windows"] if item["id"] == "after")
        self.assertEqual(Decimal("0.75"), before["cells"]["baseline"]["topKYield"]["yield"])
        self.assertEqual(Decimal("0.25"), after["cells"]["baseline"]["topKYield"]["yield"])
        self.assertEqual("compared", before["priorityRateEstimate"]["status"])
        self.assertGreater(before["priorityRateEstimate"]["point"], after["priorityRateEstimate"]["point"])

    def test_dual_window_base_rate_drop_and_candidate_capture_regression(self):
        payload, common, weights = self.dual_window_template()
        payload["dualWindowReplay"]["baselineWeightOverrides"] = {"Severity": 0.7, "InternetExposure": 0.1}
        payload["dualWindowReplay"]["candidateWeightOverrides"] = {"Severity": 0.0, "InternetExposure": 0.1}
        profile, _ = self.with_historical_cutoff()
        before_findings = profile["findings"]
        after_findings = [
            {**common, "id": "retained", "severity": "critical", "exposure": "high", "reviewPriority": True,
             "scoringSnapshotAvailableAt": "2026-12-07T11:30:00Z", "exposureAvailableAt": "2026-12-07T12:00:00Z"},
            {**common, "id": "observed", "severity": "low", "exposure": "high", "reviewPriority": False,
             "reachability": "verified_reachable", "reachabilityEvidenceRef": "proof-1",
             "reachabilityObservedAt": "2026-12-07T10:00:00Z", "reachabilityAvailableAt": "2026-12-07T12:00:00Z",
             "scoringSnapshotAvailableAt": "2026-12-07T11:30:00Z", "exposureAvailableAt": "2026-12-07T12:00:00Z"},
            {**common, "id": "entrant", "severity": "high", "exposure": "medium", "reviewPriority": False,
             "scoringSnapshotAvailableAt": "2026-12-07T11:30:00Z", "exposureAvailableAt": "2026-12-07T12:00:00Z"},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": before_findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": after_findings},
        ]
        replay = self.report_dual(payload)
        before = next(item for item in replay["windows"] if item["id"] == "before")
        within = before["withinWindowComparison"]
        self.assertLess(within["reviewedPriorityDifference"], 0)
        after = next(item for item in replay["windows"] if item["id"] == "after")
        self.assertLess(after["cells"]["baseline"]["topKYield"]["yield"], before["cells"]["baseline"]["topKYield"]["yield"])

    def test_dual_window_overlapping_top_k_union_and_blinded_packet(self):
        payload, common, _ = self.dual_window_template()
        payload["dualWindowReplay"]["baselineWeightOverrides"] = {"Severity": 0.7, "InternetExposure": 0.1}
        payload["dualWindowReplay"]["candidateWeightOverrides"] = {"Severity": 0.0, "InternetExposure": 0.1}
        profile, _ = self.with_historical_cutoff()
        findings = profile["findings"] + [
            {**common, "id": "below", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
        ]
        replay = self.report_dual(payload)
        blinded = replay["windows"][0]["blindedReview"]
        self.assertGreaterEqual(blinded["auditManifest"]["unionTopKCount"], 2)
        self.assertGreater(len(replay["windows"][0]["withinWindowComparison"]["displaced"]), 0)
        payload_text = json.dumps(blinded["reviewerPacket"], default=str)
        for forbidden in ("legacyScore", "legacyRank", "justBelowCutoff", "candidate", "baseline", "sampling"):
            self.assertNotIn(forbidden, payload_text)

    def test_dual_window_missing_top_k_labels_show_gap_not_yield(self):
        payload, common, weights = self.dual_window_template()
        findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high"},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": True},
            {**common, "id": "below-a", "severity": "medium", "exposure": "low", "reviewPriority": False},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
        ]
        replay = self.report_dual(payload)
        cell = replay["windows"][0]["cells"]["baseline"]
        self.assertIn("baselineTopKUnlabeled", cell["topKYield"])
        self.assertEqual("withheld", replay["windows"][0]["withinWindowComparison"]["status"])

    def test_dual_window_unsampled_nonempty_band_is_inconclusive_not_zero(self):
        payload, common, weights = self.dual_window_template()
        payload["dualWindowReplay"]["unionRemainderSampling"]["deeperCount"] = 0
        findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": True},
            {**common, "id": "just-below", "severity": "medium", "exposure": "low", "reviewPriority": True},
            {**common, "id": "deeper", "severity": "low", "exposure": "none", "reviewPriority": True},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
        ]
        replay = self.report_dual(payload)
        estimate = replay["windows"][0]["priorityRateEstimate"]
        self.assertEqual("inconclusive", estimate["status"])
        self.assertIn("deeperQueue", estimate["note"])

    def test_dual_window_cutoff_tie_withholds_union_remainder_sampling(self):
        payload, common, weights = self.dual_window_template()
        payload["dualWindowReplay"]["capacity"] = 1
        findings = [
            {**common, "id": "tie-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "tie-b", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "below", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
        ]
        replay = self.report_dual(payload)
        window = replay["windows"][0]
        self.assertEqual("ambiguous_cutoff_tie", window["status"])
        self.assertEqual("withheld", window["unionRemainderSampling"]["status"])

    def test_dual_window_late_evidence_does_not_change_historical_membership(self):
        payload, common, weights = self.dual_window_template()
        profile, observed = self.with_historical_cutoff()
        observed.update(reachabilityObservedAt="2026-12-07T10:00:00Z",
                        reachabilityAvailableAt="2026-12-10T14:00:00Z",
                        exposureAvailableAt="2026-12-10T14:00:00Z")
        findings = profile["findings"]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": profile["rankedAt"], "findings": findings},
            {"id": "after", "rankedAt": profile["rankedAt"], "findings": findings},
        ]
        replay = self.report_dual(payload)
        control = deepcopy(payload)
        for finding in control["dualWindowReplay"]["windows"][0]["findings"] + control["dualWindowReplay"]["windows"][1]["findings"]:
            if finding["id"] != "observed":
                continue
            for key in ("exposure", "exposureAvailableAt", "reachability", "reachabilityEvidenceRef",
                        "reachabilityObservedAt", "reachabilityAvailableAt"):
                finding.pop(key, None)
        replay_control = self.report_dual(control)
        self.assertEqual(replay_control["windows"][0]["cells"], replay["windows"][0]["cells"])
        self.assertEqual([], replay_control["windows"][0]["withinWindowComparison"]["displaced"])

    def test_dual_window_union_remainder_sampling_is_separate_from_baseline_mode(self):
        payload, common, weights = self.dual_window_template()
        findings = [
            {**common, "id": "top-a", "severity": "critical", "exposure": "high", "reviewPriority": True},
            {**common, "id": "top-b", "severity": "high", "exposure": "high", "reviewPriority": True},
            {**common, "id": "below-a", "severity": "medium", "exposure": "low", "reviewPriority": False},
            {**common, "id": "below-b", "severity": "low", "exposure": "none", "reviewPriority": False},
        ]
        payload["dualWindowReplay"]["windows"] = [
            {"id": "before", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
            {"id": "after", "rankedAt": "2026-12-07T12:00:00Z", "findings": findings},
        ]
        replay = self.report_dual(payload)
        remainder = replay["windows"][0]["unionRemainderSampling"]
        self.assertEqual("union_remainder_below_both_cutoffs", remainder["mode"])


if __name__ == "__main__":
    unittest.main()
