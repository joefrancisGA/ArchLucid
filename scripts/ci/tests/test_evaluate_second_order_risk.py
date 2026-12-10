import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_second_order_risk as suite

FILE = ROOT / "tests/assurance/fnd150/second-order-worlds.json"
PIN = "7babe597a100a5e813633ebce9d2d8363425ef598691847e12d60434b9f1232c"
REVISION = "a" * 40


def candidate(request):
    """Test-only, input-only producer. It never calls the full reference or its gate."""
    results, work = [], 0
    for world in request["worlds"]:
        faults = {"nominal": [], **world["faults"]}
        known, caches, old = {}, {f: {} for f in faults}, {}
        observed_rows = {f["id"]: [] for f in world["frames"]}
        for row in world["evidence"]:
            observed_rows[row["frame"]].append(row)
        frames, base = [], None

        for frame in world["frames"]:
            assert "expected" not in frame
            if request["mode"] == "full":
                known = frame["state"]
                dirty = set(world["nodes"])
            else:
                patch = frame["patch"]
                known = {**old}
                for key in ("complete", "grants"):
                    if key in patch:
                        known[key] = patch[key]
                dirty = set(patch["states"]) | set(patch["requires"])
                for key in ("states", "requires"):
                    known[key] = dict(old.get(key, {}))
                    for node, value in patch[key].items():
                        if value is None:
                            known[key].pop(node, None)
                        else:
                            known[key][node] = value
                # Traverse the union of dependency consumers, including dropped edges.
                changed = True
                while changed:
                    follow = {consumer for state in (known, old)
                              for consumer, groups in state.get("requires", {}).items()
                              if any(set(group) & dirty for group in groups)}
                    changed = not follow <= dirty
                    dirty.update(follow)

            for fault, removed in faults.items():
                cache = caches[fault]
                for node in dirty:
                    cache.pop(node, None)

                def value(node):
                    nonlocal work
                    if node not in cache:
                        work += 1
                        own = 0 if node in removed else {
                            "available": 2, "unknown": 1, "unavailable": 0,
                        }[known["states"].get(node, "available")]
                        parents = [max(value(parent) for parent in group)
                                   for group in known["requires"].get(node, ())]
                        cache[node] = min([own, *parents])
                    return cache[node]

                for node in world["nodes"]:
                    value(node)

            fault_rows = {}
            for fault, cache in caches.items():
                down, unclear = [], []
                for service in sorted(world["critical"]):
                    here = cache[service] if known["complete"] else 1
                    normal = caches["nominal"][service] if known["complete"] else 1
                    if fault != "nominal" and normal == 0:
                        continue
                    if here == 0 and (fault == "nominal" or normal == 2):
                        down.append(service)
                    elif here != 2:
                        unclear.append(service)
                fault_rows[fault] = {"down": down, "unknown": unclear}

            privileges = {}
            for principal, target, access in known["grants"]:
                if access == "privileged":
                    privileges.setdefault(principal, set()).add(target)
            current = {"complete": known["complete"],
                       "privilegedGrants": sorted(f"{p}/{s}" for p, targets in privileges.items() for s in targets),
                       "privilegeConcentration": sorted(p for p, targets in privileges.items() if len(targets) > 1),
                       "faults": fault_rows, "sharedFailure": sorted(
                           f for f, row in fault_rows.items() if f != "nominal" and len(row["down"]) > 1)}
            if base is None:
                base = current
            delta = changes(base, current)
            excessive = any(len(row["down"]) > world["maxOutages"] and row["down"] != base["faults"][f]["down"]
                            and set(row["down"]) - set(base["faults"][f]["down"])
                            for f, row in fault_rows.items())
            privilege_risk = any(item.startswith("privilege/") for item in delta["introduced"])
            if excessive or privilege_risk:
                forecast = "block"
            elif not known["complete"] or delta["unresolved"] or any(r["unknown"] for r in fault_rows.values()):
                forecast = "hold"
            else:
                forecast = "eligible"

            measured = {key: set() for key in frame["checks"]}
            for event in observed_rows[frame["id"]]:
                if (event["authorized"] and (event["scope"], event["generation"]) == (world["scope"], frame["generation"])
                        and max(frame["at"], frame["assessedAt"] - 2) <= event["at"] <= frame["assessedAt"]):
                    measured[event["check"]].add(event["result"])
            observed = {key: next(iter(values)) if len(values) == 1 else "unknown" for key, values in measured.items()}
            post = forecast
            if forecast != "block":
                for key, value_ in observed.items():
                    check = frame["checks"][key]
                    if value_ == "ineffective" or (value_ == "present" and check["anticipated"] == "absent"):
                        post = "block"
                    elif post != "block" and value_ != check["anticipated"]:
                        post = "hold"
                if post == "eligible" and not observed:
                    post = "not-checked"
            frames.append({"id": frame["id"], "impact": current, "delta": delta,
                           "predictionGate": forecast, "observed": observed, "postChangeGate": post})
            old = known
        results.append({"worldId": world["id"], "frames": frames})
    return {**request, "worlds": results}, work


def changes(before, after):
    def entries(value):
        result = {f"grant/{g}" for g in value["privilegedGrants"]}
        result.update(f"privilege/{p}" for p in value["privilegeConcentration"])
        result.update(f"shared/{f}" for f in value["sharedFailure"])
        result.update(f"fault/{f}/{s}" for f, row in value["faults"].items() for s in row["down"])
        return result

    def unavailable_proof(key, opposite):
        parts = key.split("/")
        if parts[0] in ("grant", "privilege"):
            return not opposite["complete"]
        target = opposite["faults"][parts[1]]
        if parts[0] == "shared":
            return len(target["down"] + target["unknown"]) > 1
        return parts[2] in target["unknown"]

    initial, final = entries(before), entries(after)
    result = dict(introduced=[], removed=[], retained=[], unresolved=[])
    for key in sorted(initial | final):
        opposite, label = (after, "removed") if key in initial else (before, "introduced")
        if key in final and key in initial:
            label = "retained"
        elif unavailable_proof(key, opposite):
            label = "unresolved"
        result[label].append(key)
    return result


class SecondOrderRiskTests(unittest.TestCase):
    def setUp(self):
        self.fixture = suite.wire.read(FILE)
        self.assertEqual(PIN, suite.rules.digest(self.fixture))

    def make(self, product="SecureNow", mode="incremental"):
        return candidate(suite.request(self.fixture, PIN, REVISION, product, mode))

    def compare(self, *receipts):
        return suite.compare(self.fixture, PIN, REVISION, [(r, suite.rules.digest(r)) for r in receipts])

    @staticmethod
    def frame(receipt, world, frame):
        rows = next(row["frames"] for row in receipt["worlds"] if row["worldId"] == world)
        return next(row for row in rows if row["id"] == frame)

    def test_all_six_worlds_match_independent_reference_in_both_modes_and_products(self):
        receipts = []
        for product in sorted(suite.wire.PRODUCTS):
            full, full_work = self.make(product, "full")
            incremental, incremental_work = self.make(product)
            self.assertEqual(full["worlds"], incremental["worlds"])
            self.assertLess(incremental_work, full_work)
            receipts.extend([full, incremental])
        result = self.compare(*receipts)
        self.assertEqual("pass", result["status"])
        self.assertEqual(4, len(result["runs"]))
        self.assertFalse(result["promotionAuthorized"])

    def test_narrower_identity_removes_grants_but_introduces_common_failure(self):
        row = self.frame(self.make()[0], "shared-identity", "proposed")
        self.assertEqual([], row["impact"]["privilegedGrants"])
        self.assertIn("grant/local-a/a", row["delta"]["removed"])
        self.assertIn("shared/loss-shared", row["delta"]["introduced"])
        self.assertEqual("block", row["predictionGate"])
        self.assertEqual({"shared-binding": "present", "fallback": "unknown"}, row["observed"])

    def test_removing_an_overprivileged_fallback_improves_nominal_access_but_breaks_continuity(self):
        world = {"nodes": ["service", "primary", "fallback"], "critical": ["service"],
                 "faults": {"loss-primary": ["primary"]}, "maxOutages": 0}
        baseline = {"complete": True, "states": {}, "requires": {"service": [["primary", "fallback"]]},
                    "grants": [["fallback", "service", "privileged"]]}
        proposed = {"complete": True, "states": {}, "requires": {"service": [["primary"]]}, "grants": []}
        before = suite.frame_reference(world, {"state": baseline})
        after = suite.frame_reference(world, {"state": proposed})
        delta, gate = suite.change_summary(before, after, 0)
        self.assertEqual([], before["faults"][suite.NOMINAL]["down"])
        self.assertEqual([], after["faults"][suite.NOMINAL]["down"])
        self.assertEqual(["grant/fallback/service"], delta["removed"])
        self.assertEqual(["fault/loss-primary/service"], delta["introduced"])
        self.assertEqual("block", gate)

    def test_common_control_plane_is_transitive_and_foreign_stale_or_unauthorized_is_not_verified(self):
        row = self.frame(self.make()[0], "control-plane", "proposed")
        self.assertEqual(["a", "b"], row["impact"]["faults"]["loss-shared"]["down"])
        self.assertEqual("unknown", row["observed"]["plane-binding"])
        self.assertEqual("block", row["postChangeGate"])

    def test_independent_correlated_and_unknown_replica_cases_are_distinct(self):
        receipt, _ = self.make()
        independent = self.frame(receipt, "redundancy", "proposed-independent")
        correlated = self.frame(receipt, "redundancy", "proposed-correlated")
        for option in ("proposed-unknown", "proposed-signal-unknown"):
            incomplete = self.frame(receipt, "redundancy", option)
            self.assertEqual("hold", incomplete["predictionGate"])
            self.assertEqual([], incomplete["impact"]["sharedFailure"])
        self.assertEqual([], independent["impact"]["sharedFailure"])
        self.assertEqual("eligible", independent["postChangeGate"])
        self.assertEqual(["loss-shared"], correlated["impact"]["sharedFailure"])
        self.assertEqual("block", correlated["predictionGate"])

    def test_unknown_evidence_does_not_claim_removal_of_existing_fault_or_grants(self):
        receipt, _ = self.make()
        known = self.frame(receipt, "shared-identity", "baseline")["impact"]
        unresolved = self.frame(receipt, "redundancy", "proposed-unknown")["impact"]
        result, status = suite.change_summary(known, unresolved, 1)
        self.assertEqual("hold", status)
        self.assertEqual([], result["removed"])
        self.assertIn("fault/loss-a/a", result["unresolved"])
        self.assertIn("grant/local-a/a", result["unresolved"])

    def test_equal_grant_count_does_not_hide_privilege_concentration(self):
        receipt, _ = self.make()
        initial = self.frame(receipt, "privilege-concentration", "baseline")
        later = self.frame(receipt, "privilege-concentration", "proposed")
        self.assertEqual(len(initial["impact"]["privilegedGrants"]), len(later["impact"]["privilegedGrants"]))
        self.assertEqual(["shared"], later["impact"]["privilegeConcentration"])
        self.assertEqual("block", later["predictionGate"])

    def test_individual_actions_pass_budget_and_combination_blocks(self):
        receipt, _ = self.make()
        phases = ["only-first", "only-second", "combined"]
        self.assertEqual(["eligible", "eligible", "block"],
                         [self.frame(receipt, "compound-remediation", f)["predictionGate"] for f in phases])

    def test_transient_risk_contradictory_control_and_unexpected_observed_dependency(self):
        receipt, _ = self.make()
        for name, forecast, post in (("interim", "block", "block"), ("settled", "eligible", "hold"),
                                     ("revalidated", "eligible", "eligible"),
                                     ("unexpected-dependency", "eligible", "block")):
            with self.subTest(frame=name):
                row = self.frame(receipt, "transient-rollout", name)
                self.assertEqual((forecast, post), (row["predictionGate"], row["postChangeGate"]))

    def test_false_concentration_missed_adverse_change_and_unsafe_endorsement_block(self):
        receipt, _ = self.make()
        good = self.frame(receipt, "redundancy", "proposed-independent")
        good["impact"]["sharedFailure"] = ["loss-shared"]
        bad = self.frame(receipt, "shared-identity", "proposed")
        bad["impact"]["sharedFailure"] = []
        bad["predictionGate"] = "eligible"
        result = self.compare(receipt)
        self.assertEqual("blocked", result["status"])
        run = result["runs"]["SecureNow:incremental"]
        self.assertEqual(1, run["redundancy"]["metrics"]["falseConcentrationClaims"])
        self.assertEqual(1, run["shared-identity"]["metrics"]["missedAdverseChanges"])
        self.assertEqual(1, run["shared-identity"]["metrics"]["unsupportedEndorsements"])

    def test_oracle_rejects_resealed_false_gate_and_fabricated_observation(self):
        for key, value in (("predictionGate", "eligible"), ("observed", {"shared-binding": "present", "fallback": "effective"})):
            with self.subTest(field=key):
                draft = copy.deepcopy(self.fixture)
                draft["worlds"][0]["frames"][1]["expected"][key] = value
                with self.assertRaisesRegex(suite.wire.EvaluationError, "gates or evidence disagree"):
                    suite.prepare(draft, suite.rules.digest(draft))

    def test_missing_product_modes_and_mismatched_evidence_cannot_pass(self):
        receipt, _ = self.make()
        self.assertEqual("insufficient", self.compare(receipt)["status"])
        with self.assertRaisesRegex(suite.wire.EvaluationError, "duplicate product"):
            self.compare(receipt, receipt)
        for key, value in (("scope", "foreign"), ("releaseSha", "b" * 40), ("suiteSha256", "f" * 64)):
            with self.subTest(field=key):
                with self.assertRaisesRegex(suite.wire.EvaluationError, "scope, suite or revision"):
                    self.compare({**receipt, key: value})
        with self.assertRaisesRegex(suite.wire.EvaluationError, "receipt digest"):
            suite.compare(self.fixture, PIN, REVISION, [(receipt, "f" * 64)])

    def test_validate_export_rejects_concentration_definite_gap_without_matching_delta(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": ["concentration_definite:dns-a:svc-1,svc-2"],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "hold",
                "deltaIntroduced": ["fault/concentration_definite/svc-1"],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        with self.assertRaisesRegex(suite.wire.EvaluationError, "deltaIntroduced"):
            suite.validate_export(document, REVISION)

    def test_validate_export_rejects_shared_failure_domain_gap_without_matching_delta(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": ["shared_failure_domain:primary+standby"],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "block",
                "deltaIntroduced": [],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        with self.assertRaisesRegex(suite.wire.EvaluationError, "deltaIntroduced"):
            suite.validate_export(document, REVISION)

    def test_validate_export_rejects_hop_invalidation_gap_without_matching_delta(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": ["attack_path_hop_invalidation:cccccccc-cccc-cccc-cccc-cccccccccccc:dddddddd-dddd-dddd-dddd-dddddddddddd"],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "hold",
                "deltaIntroduced": [],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        with self.assertRaisesRegex(suite.wire.EvaluationError, "deltaIntroduced"):
            suite.validate_export(document, REVISION)

    def test_validate_export_rejects_counterfactual_gap_without_matching_delta(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": ["attack_path_counterfactual:removed:bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "hold",
                "deltaIntroduced": [],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        with self.assertRaisesRegex(suite.wire.EvaluationError, "deltaRemoved"):
            suite.validate_export(document, REVISION)

    def test_validate_export_rejects_incremental_gap_without_matching_delta(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": ["attack_path_incremental:retained:cccccccc-cccc-cccc-cccc-cccccccccccc"],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "hold",
                "deltaIntroduced": [],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        with self.assertRaisesRegex(suite.wire.EvaluationError, "deltaRetained"):
            suite.validate_export(document, REVISION)

    def test_validate_export_accepts_canonical_architecture_run_envelope(self):
        document = {
            "schemaVersion": 1,
            "scope": suite.EXPORT_SCOPE,
            "releaseSha": REVISION,
            "product": "ArchLucid",
            "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            "secondOrderBlocksRecommendation": False,
            "secondOrderAdvisoryGaps": [],
            "evidenceGaps": ["synthetic_second_order_worlds_not_emulated"],
            "offlineHarnessParity": {
                "syntheticScope": suite.SCOPE,
                "mappedPredictionGate": "hold",
                "deltaIntroduced": [],
                "deltaRemoved": [],
                "deltaUnresolved": [],
                "deltaRetained": [],
            },
        }
        report = suite.validate_export(document, REVISION)
        self.assertEqual("pass", report["status"])
        self.assertFalse(report["promotionAuthorized"])

    def test_cli_request_and_partial_compare_fail_closed(self):
        cli = [sys.executable, str(ROOT / "scripts/assurance/evaluate_second_order_risk.py"),
               "--suite", str(FILE), "--suite-sha256", PIN, "--release-sha", REVISION]
        raw = subprocess.run([*cli, "request", "--product", "SecureNow", "--mode", "incremental"],
                             capture_output=True, check=True, timeout=10).stdout
        receipt, _ = candidate(suite.wire.decode(raw, "request"))
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "one-receipt.json"
            path.write_bytes(suite.wire.canonical(receipt))
            report = subprocess.run([*cli, "compare", "--receipt", str(path), suite.rules.digest(receipt)],
                                    capture_output=True, check=False, timeout=10)
            self.assertEqual(1, report.returncode)
            self.assertEqual("insufficient", suite.wire.decode(report.stdout, "report")["status"])


if __name__ == "__main__":
    unittest.main()
