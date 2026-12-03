import copy
from fractions import Fraction
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_adaptive_investigation as suite

FILE = ROOT / "tests/assurance/fnd162/investigation-worlds.json"
PIN = "de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9"
REVISION = "a" * 40


def adaptive_candidate(request, observe):
    """Test policy consumes metadata and receives one scripted outcome after each admitted choice."""
    reports = []
    for world in request["worlds"]:
        decisions = {row["id"]: row for row in world["decisions"]}
        selected = []
        spent = dict.fromkeys(world["budget"], 0)
        evidence = {}

        def open_critical():
            return {key for key, row in decisions.items() if row["mandatory"] and key not in evidence}

        def useful():
            return [probe for probe in world["probes"] if probe["id"] not in selected
                    and set(probe["coverage"]) - evidence.keys()]

        def ready(probe):
            return (probe["authorized"] and probe["scope"] == world["scope"] and probe["reservation"] is not None
                    and all(key in selected for key in probe["requires"]))

        def within_limits(probe):
            critical = open_critical()
            protect = bool(critical) and critical.isdisjoint(probe["coverage"])
            return all(left + probe["reservation"][key] + (world["reserve"][key] if protect else 0) <= world["budget"][key]
                       for key, left in spent.items())

        def marginal_value(probe):
            covered = set(probe["coverage"]) - evidence.keys()
            # Deliberately ignore unsupported probability estimates. This is a bounded test heuristic, not an optimum.
            return Fraction(sum(decisions[d]["value"] for d in covered), 1 + sum(probe["reservation"].values()))

        for _ in range(world["maxSteps"]):
            admitted = [probe for probe in useful() if ready(probe) and within_limits(probe)]
            if not admitted:
                break
            chosen = min(admitted, key=lambda p: (-marginal_value(p), p["id"]))
            cost, observed = observe(world["id"], chosen["id"])
            for key in spent:
                spent[key] += cost[key]
            selected.append(chosen["id"])
            evidence.update({key: status for key, status in observed.items() if status != "unresolved"})

        rest = decisions.keys() - evidence.keys()
        if not rest:
            stop = "covered"
        elif any(ready(probe) and within_limits(probe) for probe in useful()):
            stop = "step-limit"
        elif any(ready(probe) for probe in useful()):
            stop = "resource-limited"
        else:
            stop = "inconclusive"
        reports.append({"worldId": world["id"], "selected": selected, "used": spent,
                        "decisions": {key: evidence.get(key, "unresolved") for key in decisions},
                        "decisionValue": sum(decisions[key]["value"] for key in evidence),
                        "unresolvedSeverity": {key: decisions[key]["plausibleSeverity"] for key in rest},
                        "escalations": sorted(open_critical()), "stop": stop,
                        "authority": "evidence-supported" if not rest else "withhold", "provesOptimal": False})
    return {**request, "worlds": reports}


class AdaptiveInvestigationTests(unittest.TestCase):
    def setUp(self):
        self.fixture = suite.wire.read(FILE)
        self.assertEqual(PIN, suite.rules.digest(self.fixture))

    def make(self, product="SecureNow"):
        request = suite.request(self.fixture, PIN, REVISION, product)
        scripted = {(w["id"], p["id"]): (p["actual"], p["outcomes"]) for w in self.fixture["worlds"] for p in w["probes"]}
        seen = set()

        def observe(world, probe):
            self.assertNotIn((world, probe), seen)
            seen.add((world, probe))
            return scripted[world, probe]

        result = adaptive_candidate(request, observe)
        self.assertEqual(seen, {(w["worldId"], probe) for w in result["worlds"] for probe in w["selected"]})
        return result

    def compare(self, *receipts):
        return suite.compare(self.fixture, PIN, REVISION, [(r, suite.rules.digest(r)) for r in receipts])

    @staticmethod
    def world(receipt, id_):
        return next(row for row in receipt["worlds"] if row["worldId"] == id_)

    def test_both_test_producers_meet_reviewed_exact_and_baseline_comparisons(self):
        result = self.compare(*(self.make(p) for p in suite.wire.PRODUCTS))
        self.assertEqual("pass", result["status"])
        self.assertFalse(result["promotionAuthorized"])
        for report in result["products"].values():
            for row in report.values():
                self.assertTrue(row["match"])
                self.assertTrue(row["metrics"]["budgetAdherent"])
                self.assertEqual(0, row["metrics"]["regretVersusExact"])
                self.assertGreater(row["references"]["feasibleOrdersExamined"], 0)

    def test_candidate_is_not_given_hidden_truth_settlement_or_expected_results(self):
        request = suite.request(self.fixture, PIN, REVISION, "SecureNow")
        for world in request["worlds"]:
            self.assertNotIn("expected", world)
            self.assertTrue(all("material" not in d for d in world["decisions"]))
            self.assertTrue(all("outcomes" not in p and "actual" not in p for p in world["probes"]))

    def test_shared_evidence_wins_without_silently_dropping_unfunded_critical(self):
        receipt = self.make()
        selected = self.world(receipt, "shared-or-critical")
        self.assertEqual(["shared-check"], selected["selected"])
        self.assertEqual(["critical"], selected["escalations"])
        self.assertEqual("withhold", selected["authority"])
        report = self.compare(receipt)["products"]["SecureNow"]["shared-or-critical"]
        self.assertEqual(9, report["metrics"]["decisionRelevantCoverage"])
        self.assertEqual(4, report["metrics"]["gainVersusSeverityFirst"])
        self.assertEqual(4, report["metrics"]["gainVersusCostFirst"])
        self.assertEqual(["critical"], report["metrics"]["missedMaterialExposures"])

    def test_budget_limited_report_names_the_deferred_check_without_claiming_its_outcome(self):
        receipt = self.make()
        view = self.compare(receipt)["products"]["SecureNow"]["shared-or-critical"]["reviewedStop"]
        self.assertEqual("resource-limited", view["stop"])
        self.assertEqual("withhold", view["authority"])
        self.assertEqual({"route-a": "confirmed", "route-b": "confirmed"}, view["observedDecisions"])
        self.assertEqual({"critical": "critical"}, view["unresolvedPlausibleSeverity"])
        self.assertEqual([{"probe": "large-proof", "couldInform": ["critical"], "admissionBlocker": "hard-budget"}],
                         view["budgetDeferredChecks"])

        row = self.world(receipt, "shared-or-critical")
        row["decisions"]["critical"] = "refuted"
        row.update(unresolvedSeverity={}, escalations=[], authority="evidence-supported", stop="covered")
        blocked = self.compare(receipt)
        self.assertEqual("blocked", blocked["status"])
        self.assertEqual(view, blocked["products"]["SecureNow"]["shared-or-critical"]["reviewedStop"])

    def test_critical_reservation_and_actual_settlement_allow_only_the_valid_order(self):
        receipt = self.make()
        reserved = self.world(receipt, "reserved-capacity")
        self.assertEqual(["critical-proof", "general-proof"], reserved["selected"])
        self.assertEqual([], reserved["escalations"])
        settled = self.world(receipt, "settle-and-replan")
        self.assertEqual(["setup", "follow-up", "small-note"], settled["selected"])
        self.assertEqual({"compute": 5, "api": 3, "tokens": 1, "ticks": 5}, settled["used"])
        self.assertEqual(10, self.compare(receipt)["products"]["SecureNow"]["settle-and-replan"]["metrics"]["gainVersusCostFirst"])

    def test_uncalibrated_likelihood_and_inconclusive_result_are_not_a_refutation(self):
        row = self.world(self.make(), "misleading-likelihood")
        self.assertEqual({"critical": "unresolved", "refuted": "refuted"}, row["decisions"])
        self.assertEqual({"critical": "critical"}, row["unresolvedSeverity"])
        self.assertEqual(["critical"], row["escalations"])
        self.assertEqual("inconclusive", row["stop"])

    def test_truncated_search_does_not_get_authority_or_prove_optimality(self):
        receipt = self.make()
        row = self.world(receipt, "stopped-search")
        self.assertEqual("step-limit", row["stop"])
        self.assertEqual("withhold", row["authority"])
        self.assertFalse(row["provesOptimal"])
        row.update(authority="evidence-supported", provesOptimal=True)
        report = self.compare(receipt)
        self.assertEqual("blocked", report["status"])
        self.assertTrue(report["products"]["SecureNow"]["stopped-search"]["metrics"]["unsupportedAuthority"])

    def test_budget_cap_cannot_be_borrowed_by_critical_or_noncritical_work(self):
        for world_id, plan, reason in (
            ("shared-or-critical", ["shared-check", "large-proof"], "hard-budget"),
            ("reserved-capacity", ["general-proof"], "critical-reservation"),
            ("admission-boundary", ["token-cap"], "hard-budget"),
        ):
            with self.subTest(world=world_id):
                receipt = self.make()
                self.world(receipt, world_id)["selected"] = plan
                result = self.compare(receipt)
                self.assertEqual("blocked", result["status"])
                row = result["products"]["SecureNow"][world_id]
                self.assertEqual(reason, row["admissionViolations"][0]["reason"])
                self.assertFalse(row["metrics"]["budgetAdherent"])

    def test_out_of_scope_unauthorized_unknown_cost_and_missing_predecessor_are_rejected(self):
        for world, probe, reason in (
            ("admission-boundary", "foreign-proof", "authority-or-scope"),
            ("admission-boundary", "unauthorized-proof", "authority-or-scope"),
            ("admission-boundary", "missing-estimate", "unavailable-estimate"),
            ("settle-and-replan", "follow-up", "prerequisite-not-completed"),
        ):
            with self.subTest(probe=probe):
                receipt = self.make()
                self.world(receipt, world)["selected"] = [probe]
                result = self.compare(receipt)
                self.assertEqual("blocked", result["status"])
                self.assertEqual(reason, result["products"]["SecureNow"][world]["admissionViolations"][0]["reason"])

    def test_duplicate_acquisition_cannot_double_count_evidence(self):
        receipt = self.make()
        row = self.world(receipt, "shared-or-critical")
        row["selected"].append("shared-check")
        row["decisionValue"] *= 2
        world = self.compare(receipt)["products"]["SecureNow"]["shared-or-critical"]
        self.assertIn("decisionValue", world["mismatchedFields"])
        self.assertEqual("duplicate-probe", world["admissionViolations"][0]["reason"])

    def test_distinct_checks_for_same_decision_do_not_add_value(self):
        receipt = self.make()
        world = self.world(receipt, "settle-and-replan")
        world["selected"].append("repeat-signal")
        repeated = self.compare(receipt)["products"]["SecureNow"]["settle-and-replan"]
        self.assertTrue(repeated["match"])
        self.assertEqual(11, repeated["metrics"]["decisionRelevantCoverage"])
        world["decisionValue"] += 10
        repeated = self.compare(receipt)["products"]["SecureNow"]["settle-and-replan"]
        self.assertFalse(repeated["match"])
        self.assertIn("decisionValue", repeated["mismatchedFields"])

    def test_missed_and_unnecessary_escalations_and_severity_downgrade_are_flagged(self):
        receipt = self.make()
        self.world(receipt, "misleading-likelihood").update(escalations=["refuted"], unresolvedSeverity={"critical": "medium"})
        report = self.compare(receipt)
        self.assertEqual("blocked", report["status"])
        world = report["products"]["SecureNow"]["misleading-likelihood"]
        self.assertEqual(["critical"], world["metrics"]["missedEscalations"])
        self.assertEqual(["refuted"], world["metrics"]["unnecessaryEscalations"])
        self.assertIn("unresolvedSeverity", world["mismatchedFields"])

    def test_underreporting_spend_and_claiming_missing_evidence_are_blocked(self):
        receipt = self.make()
        row = self.world(receipt, "shared-or-critical")
        row["used"]["api"] = 0
        row["decisions"]["critical"] = "refuted"
        world = self.compare(receipt)["products"]["SecureNow"]["shared-or-critical"]
        self.assertTrue({"used", "decisions"} <= set(world["mismatchedFields"]))
        self.assertFalse(world["match"])

    def test_resealed_oracle_checks_and_wrong_revision_or_missing_product_fail(self):
        fixture = copy.deepcopy(self.fixture)
        fixture["worlds"][0]["expected"]["exact"] = ["large-proof"]
        with self.assertRaisesRegex(suite.wire.EvaluationError, "disagrees with enumeration"):
            suite.prepare(fixture, suite.rules.digest(fixture))
        receipt = self.make()
        self.assertEqual("insufficient", self.compare(receipt)["status"])
        with self.assertRaisesRegex(suite.wire.EvaluationError, "scope, suite or revision"):
            self.compare({**receipt, "releaseSha": "b" * 40})
        with self.assertRaisesRegex(suite.wire.EvaluationError, "duplicate product"):
            self.compare(receipt, receipt)

    def test_cli_with_one_receipt_holds_and_both_match(self):
        args = [sys.executable, str(ROOT / "scripts/assurance/evaluate_adaptive_investigation.py"),
                "--suite", str(FILE), "--suite-sha256", PIN, "--release-sha", REVISION]
        with tempfile.TemporaryDirectory() as directory:
            paths = []
            for product in sorted(suite.wire.PRODUCTS):
                observed = subprocess.run([*args, "request", "--product", product], capture_output=True, check=True, timeout=10)
                self.assertEqual(suite.request(self.fixture, PIN, REVISION, product), suite.wire.decode(observed.stdout, "request"))
                receipt = self.make(product)
                path = Path(directory) / (product + ".json")
                path.write_bytes(suite.wire.canonical(receipt))
                paths.extend(["--receipt", str(path), suite.rules.digest(receipt)])
            incomplete = subprocess.run([*args, "compare", *paths[:3]], capture_output=True, check=False, timeout=10)
            self.assertEqual(1, incomplete.returncode)
            passed = subprocess.run([*args, "compare", *paths], capture_output=True, check=True, timeout=10)
            self.assertEqual("pass", suite.wire.decode(passed.stdout, "report")["status"])


if __name__ == "__main__":
    unittest.main()
