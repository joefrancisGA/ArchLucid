import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_conditional_risk_acceptance as assurance

SUITE = ROOT / "tests/assurance/fnd140/waiver-worlds.json"
SUITE_PIN = "53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931"
REVISION = "a" * 40


def candidate(request, *, ignore_clock=False):
    """Test-only producer. Re-evaluate changed semantic inputs or crossed time boundaries."""
    results, checks = [], {}
    for world in request["worlds"]:
        assert "expected" not in world
        states, cache_keys, facts, open_reviews = {}, {}, {}, set()
        checks[world["id"]] = 0
        checkpoints = []
        for step in world["checkpoints"]:
            assert set(step) == ({"at", "facts"} if request["mode"] == "full" else {"at", "changes"})
            at = step["at"]
            facts.update(step.get("facts", step.get("changes", {})))
            for waiver in world["approvals"]:
                identifier = waiver["id"]
                evidence = facts[waiver["finding"]]
                phase = ("unstarted" if at < waiver["approvedAt"] else "live" if at < waiver["expiresAt"] else "elapsed")
                control_stale = not ignore_clock and at >= evidence.get("controlValidUntil", assurance.MAX_TICK + 1)
                observed_controls = frozenset() if control_stale else frozenset(evidence["control"])
                inputs = (frozenset(evidence["surface"]), evidence["risk"], observed_controls,
                          evidence["severity"], None if ignore_clock else phase)
                if request["mode"] == "incremental" and cache_keys.get(identifier) == inputs:
                    continue

                # Evaluate inputs separately from the immutable approval, without the reference oracle.
                approved = waiver["conditions"]
                live_state = "legacy-unverified"
                if approved is not None:
                    control = inputs[2] if approved["controlRequired"] else {True}
                    live_state = "covered" if control == {True} else "evidence-insufficient"
                    breach = (control == {False}
                              or not inputs[0].issubset(approved["surface"])
                              or inputs[1] - approved["baselineRisk"] >= approved["materialIncrease"])
                    if breach:
                        live_state = "review-required"
                valid_issuer = phase != "unstarted" and waiver["approver"] in world["authorizedApprovers"]
                status = ("out-of-scope" if world["scope"] != waiver["scope"]
                          else "unauthorized" if not valid_issuer
                          else "expired" if phase == "elapsed" else live_state)
                states[identifier] = {"state": status, "suppressed": status == "covered",
                                      "severity": evidence["severity"], "approvalSha256": assurance.rules.digest(waiver)}
                cache_keys[identifier] = inputs
                checks[world["id"]] += 1
            review_now = {key for key, row in states.items() if row["state"] in ("review-required", "evidence-insufficient")}
            checkpoints.append({"at": at, "decisions": {key: row.copy() for key, row in states.items()},
                                "reviews": sorted(review_now),
                                "notices": sorted(review_now - open_reviews)})
            open_reviews = review_now
        results.append({"worldId": world["id"], "checkpoints": checkpoints})
    return {**{k: v for k, v in request.items() if k != "worlds"}, "worlds": results}, checks


class ConditionalRiskAcceptanceTests(unittest.TestCase):
    def setUp(self):
        self.suite = assurance.wire.read(SUITE)
        self.assertEqual(SUITE_PIN, assurance.rules.digest(self.suite))

    def request(self, product="SecureNow", mode="full"):
        return assurance.request(self.suite, SUITE_PIN, REVISION, product, mode)

    def compare(self, *receipts):
        return assurance.evaluate(self.suite, SUITE_PIN, REVISION, [(r, assurance.rules.digest(r)) for r in receipts])

    @staticmethod
    def timeline(receipt, world_id):
        return next(row["checkpoints"] for row in receipt["worlds"] if row["worldId"] == world_id)

    def test_cross_product_full_and_incremental_match_reviewed_expectations(self):
        outputs = []
        for product in assurance.wire.PRODUCTS:
            full, full_checks = candidate(self.request(product))
            incremental, incremental_checks = candidate(self.request(product, "incremental"))
            self.assertEqual(full["worlds"], incremental["worlds"])
            self.assertEqual(2, incremental_checks["equivalent-recompute"])
            self.assertEqual(4, full_checks["equivalent-recompute"])
            self.assertLess(sum(incremental_checks.values()), sum(full_checks.values()))
            outputs.extend((full, incremental))
        report = self.compare(*outputs)
        self.assertEqual("pass", report["status"])
        self.assertEqual(4, len(report["runs"]))
        self.assertFalse(report["promotionAuthorized"])

    def test_candidate_requests_hide_expected_results_and_keep_quiet_ticks(self):
        full = self.request()
        incremental = self.request(mode="incremental")
        for document in (full, incremental):
            frames = next(world["checkpoints"] for world in document["worlds"] if world["id"] == "quiet-expiry")
            self.assertTrue(all("expected" not in frame for frame in frames))
            self.assertEqual([0, 4, 5, 6], [frame["at"] for frame in frames])
        expiry = next(world["checkpoints"][2] for world in incremental["worlds"] if world["id"] == "quiet-expiry")
        self.assertEqual({}, expiry["changes"])

    def test_control_loss_does_not_reduce_severity_and_opens_exactly_one_review(self):
        results, _ = candidate(self.request(mode="incremental"))
        frames = self.timeline(results, "control-loss")
        self.assertEqual([[], ["primary"], []], [f["notices"] for f in frames])
        self.assertEqual(["covered", "review-required", "review-required"], [f["decisions"]["primary"]["state"] for f in frames])
        self.assertEqual({"high"}, {f["decisions"]["primary"]["severity"] for f in frames})
        self.assertTrue(all(f["decisions"]["unaffected"]["suppressed"] for f in frames))
        self.assertEqual(1, len({f["decisions"]["primary"]["approvalSha256"] for f in frames}))

    def test_surface_change_with_same_severity_and_risk_and_cumulative_deterioration(self):
        receipt, _ = candidate(self.request())
        expanded = self.timeline(receipt, "expanded-surface")
        cumulative = self.timeline(receipt, "cumulative-change")
        self.assertEqual(["primary"], expanded[1]["notices"])
        self.assertEqual([6], [r["at"] for r in cumulative if r["notices"]])
        self.assertEqual({"high"}, {r["decisions"]["primary"]["severity"] for r in cumulative})

    def test_missing_and_contradictory_control_evidence_lifts_suppression_without_confirmation(self):
        receipt, _ = candidate(self.request())
        frames = self.timeline(receipt, "missing-conflicting")
        self.assertEqual(["covered", "evidence-insufficient", "evidence-insufficient", "review-required"],
                         [f["decisions"]["primary"]["state"] for f in frames])
        self.assertEqual([True, False, False, False], [f["decisions"]["primary"]["suppressed"] for f in frames])
        self.assertEqual([[], ["primary"], [], []], [f["notices"] for f in frames])

    def test_event_only_cache_fails_quiet_expiry_negative_control(self):
        receipt, _ = candidate(self.request(mode="incremental"), ignore_clock=True)
        report = self.compare(receipt)
        self.assertEqual("blocked", report["status"])
        metric = report["runs"]["SecureNow:incremental"]["quiet-expiry"]["metrics"]
        self.assertEqual(2, metric["invalidSuppressionCheckpoints"])

    def test_control_becomes_stale_before_the_approval_and_during_a_quiet_tick(self):
        world = next(row for row in self.suite["worlds"] if row["id"] == "quiet-expiry")
        approval = next(row for row in world["approvals"] if row["id"] == "primary")
        for step in world["checkpoints"]:
            if step["at"] < approval["expiresAt"]:
                fact = step["facts"][approval["finding"]]
                fact["controlValidUntil"] = 4
                if step["at"] >= 4:
                    step["expected"]["states"]["primary"] = "evidence-insufficient"
                    step["expected"]["reviews"] = ["primary"]
                    step["expected"]["notices"] = ["primary"]
        pin = assurance.rules.digest(self.suite)
        request = assurance.request(self.suite, pin, REVISION, "SecureNow", "incremental")
        result, _ = candidate(request)
        frames = self.timeline(result, "quiet-expiry")
        self.assertEqual([0, 4, 5, 6], [frame["at"] for frame in frames])
        self.assertEqual(["covered", "evidence-insufficient", "expired", "expired"],
                         [f["decisions"]["primary"]["state"] for f in frames])
        self.assertFalse(frames[1]["decisions"]["primary"]["suppressed"])
        self.assertEqual(frames[0]["decisions"]["primary"]["approvalSha256"],
                         frames[1]["decisions"]["primary"]["approvalSha256"])
        request_frames = next(w["checkpoints"] for w in request["worlds"] if w["id"] == "quiet-expiry")
        self.assertNotIn(approval["finding"], request_frames[1]["changes"])
        bad, _ = candidate(request, ignore_clock=True)
        report = assurance.evaluate(self.suite, pin, REVISION, [(bad, assurance.rules.digest(bad))])
        self.assertEqual("blocked", report["status"])

    def test_legacy_and_foreign_or_unapproved_records_never_gain_coverage(self):
        receipt, _ = candidate(self.request())
        frame = self.timeline(receipt, "migration-authority")[0]
        states = frame["decisions"]
        self.assertEqual("legacy-unverified", states["legacy"]["state"])
        self.assertEqual("unauthorized", states["unauthorized"]["state"])
        for boundary in ("tenant", "workspace", "project"):
            with self.subTest(boundary=boundary):
                self.assertEqual("out-of-scope", states[f"foreign-{boundary}"]["state"])
        self.assertEqual({"unaffected"}, {key for key, row in states.items() if row["suppressed"]})
        self.assertEqual([], frame["notices"])

    def test_approval_rewrite_lowered_severity_and_scope_widening_each_block(self):
        for world, key, changes in (
            ("control-loss", "primary", {"approvalSha256": "f" * 64}),
            ("control-loss", "primary", {"severity": "medium"}),
            ("migration-authority", "foreign-project", {"state": "covered", "suppressed": True}),
            ("migration-authority", "legacy", {"state": "covered", "suppressed": True}),
        ):
            with self.subTest(key=key, changed=list(changes)):
                receipt, _ = candidate(self.request())
                self.timeline(receipt, world)[1]["decisions"][key].update(changes)
                self.assertEqual("blocked", self.compare(receipt)["status"])

    def test_missing_material_trigger_and_invalid_suppression_are_reported(self):
        receipt, _ = candidate(self.request())
        frames = self.timeline(receipt, "control-loss")
        frames[1]["notices"] = []
        frames[1]["decisions"]["primary"]["suppressed"] = True
        report = self.compare(receipt)
        metrics = report["runs"]["SecureNow:full"]["control-loss"]["metrics"]
        self.assertEqual("blocked", report["status"])
        self.assertEqual(1, metrics["missedMaterialTriggers"])
        self.assertEqual(1, metrics["invalidSuppressionCheckpoints"])

    def test_delayed_notice_is_not_missed_and_duplicate_or_unnecessary_review_is_detected(self):
        receipt, _ = candidate(self.request())
        frames = self.timeline(receipt, "control-loss")
        frames[1]["notices"] = []
        frames[2]["notices"] = ["primary", "primary", "unaffected"]
        frames[2]["reviews"].append("unaffected")
        report = self.compare(receipt)
        metrics = report["runs"]["SecureNow:full"]["control-loss"]["metrics"]
        self.assertEqual("blocked", report["status"])
        self.assertEqual([1], metrics["detectionDelayTicks"])
        self.assertEqual(0, metrics["missedReviewTriggers"])
        self.assertEqual(2, metrics["unnecessaryNotices"])
        self.assertEqual(1, metrics["unnecessaryReviewCheckpoints"])

    def test_negative_control_resealed_oracle_cannot_hide_an_expected_review(self):
        changed = copy.deepcopy(self.suite)
        changed["worlds"][0]["checkpoints"][1]["expected"]["notices"] = []
        with self.assertRaisesRegex(assurance.wire.EvaluationError, "disagrees with full oracle"):
            assurance.prepare(changed, assurance.rules.digest(changed))

    def test_missing_product_modes_are_insufficient_and_wrong_pins_are_invalid(self):
        receipt, _ = candidate(self.request())
        outcome = self.compare(receipt)
        self.assertEqual("insufficient", outcome["status"])
        self.assertEqual(["ArchLucid:full", "ArchLucid:incremental", "SecureNow:incremental"], outcome["missingRuns"])
        with self.assertRaisesRegex(assurance.wire.EvaluationError, "duplicate product/mode"):
            self.compare(receipt, receipt)
        for key, value in (("scope", "foreign"), ("suiteSha256", "f" * 64), ("releaseSha", "b" * 40)):
            with self.subTest(key=key):
                with self.assertRaisesRegex(assurance.wire.EvaluationError, "scope, revision or suite"):
                    self.compare({**receipt, key: value})
        with self.assertRaisesRegex(assurance.wire.EvaluationError, "receipt digest"):
            assurance.evaluate(self.suite, SUITE_PIN, REVISION, [(receipt, "f" * 64)])

    def test_cli_round_trip_and_blocked_or_invalid_exit_codes(self):
        cli = [sys.executable, str(ROOT / "scripts/assurance/evaluate_conditional_risk_acceptance.py"),
               "--suite", str(SUITE), "--suite-sha256", SUITE_PIN, "--release-sha", REVISION]
        with tempfile.TemporaryDirectory() as temp:
            args = []
            for product in sorted(assurance.wire.PRODUCTS):
                for mode in assurance.MODES:
                    request = subprocess.run([*cli, "request", "--product", product, "--mode", mode],
                                             capture_output=True, check=True, timeout=10)
                    receipt, _ = candidate(assurance.wire.decode(request.stdout, "CLI request"))
                    path = Path(temp) / f"{product}-{mode}.json"
                    path.write_bytes(assurance.wire.canonical(receipt))
                    args.extend(["--receipt", str(path), assurance.rules.digest(receipt)])
            passed = subprocess.run([*cli, "compare", *args], capture_output=True, check=True, timeout=10)
            self.assertEqual("pass", assurance.wire.decode(passed.stdout, "report")["status"])
            held = subprocess.run([*cli, "compare", *args[:3]], capture_output=True, check=False, timeout=10)
            self.assertEqual(1, held.returncode)
            invalid = subprocess.run([*cli, "compare", *args[:-1], "f" * 64],
                                     capture_output=True, check=False, timeout=10)
            self.assertEqual(2, invalid.returncode)
            self.assertIn(b"receipt digest", invalid.stderr)


if __name__ == "__main__":
    unittest.main()
