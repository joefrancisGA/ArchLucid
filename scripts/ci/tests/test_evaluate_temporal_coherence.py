import copy
from itertools import groupby
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_temporal_coherence as replay

SUITE = ROOT / "tests/assurance/fnd135/temporal-worlds.json"
SUITE_PIN = "ac87d44fb16f868dbf57a6212d92e60550417c915dc7b5afab3948f03bf4667c"
RELEASE = "a" * 40
PRODUCT = "SecureNow"


def replay_candidate(request, *, drop_time=False, latest_only=False, ignore_gaps=False):
    """Test-only delivery-driven producer. It uses FND-086 walk, not the oracle or its expectations."""
    reports, total_checks = [], 0
    for world in request["worlds"]:
        assert "truth" not in world
        topology = {row["id"]: (row["from"], row["to"], [row["id"]]) for row in world["edges"]}
        seen, cache, dirty, results = {}, {}, set(), []
        last_checked = -1
        for step in world["checkpoints"]:
            assert set(step) == {"at", "throughSequence", "deliveries"}
            at = step["at"]
            for observation in step["deliveries"]:
                sequence = observation["sequence"]
                if sequence not in seen:
                    seen[sequence] = observation
                    dirty.update(range(observation["fromTick"], observation["untilTick"]))
                else:
                    assert seen[sequence] == observation
            if not ignore_gaps and set(seen) != set(range(1, step["throughSequence"] + 1)):
                results.append({"at": at, "decision": "unknown", "intervals": []})
                continue

            ticks = ({tick for tick in dirty if tick <= at} | set(range(last_checked + 1, at + 1))
                     if request["mode"] == "incremental" else range(at + 1))
            for tick in ticks:
                controls = {row["edge"] for row in seen.values()
                            if drop_time or row["fromTick"] <= tick < row["untilTick"]}
                snapshot = {"collectionComplete": True, "domains": {"temporal": {
                    "complete": True, "vertices": world["vertices"], "edges": topology, "enabledControls": controls,
                }}}
                cache[tick] = replay.graph.walk(snapshot, {**world["query"], "domain": "temporal"})
                total_checks += 1
            dirty.difference_update(ticks)
            last_checked = at

            matches = [t for t in range(at + 1) if cache[t] and (not latest_only or t == at)]
            intervals = []
            for _, group in groupby(enumerate(matches), lambda item: item[1] - item[0]):
                span = list(group)
                intervals.append([span[0][1], span[-1][1] + 1])
            results.append({"at": at, "decision": "verified" if intervals else "not-observed", "intervals": intervals})
        reports.append({"worldId": world["id"], "checkpoints": results})
    return {**{k: v for k, v in request.items() if k != "worlds"}, "worlds": reports}, total_checks


class TemporalCoherenceTests(unittest.TestCase):
    def setUp(self):
        self.suite = replay.wire.read(SUITE)
        self.assertEqual(SUITE_PIN, replay.graph.digest(self.suite))

    def input(self, mode="full"):
        return replay.request(self.suite, SUITE_PIN, RELEASE, PRODUCT, mode)

    def report(self, *receipts):
        return replay.evaluate(self.suite, SUITE_PIN, RELEASE, PRODUCT, [(r, replay.graph.digest(r)) for r in receipts])

    def test_full_and_incremental_use_existing_walk_and_match_the_independent_oracle(self):
        full, full_cost = replay_candidate(self.input())
        incremental, incremental_cost = replay_candidate(self.input("incremental"))
        report = self.report(full, incremental)
        self.assertEqual("pass", report["status"])
        self.assertFalse(report["promotionAuthorized"])
        self.assertEqual(PRODUCT, report["product"])
        self.assertEqual(RELEASE, report["releaseSha"])
        self.assertEqual(3, report["modes"]["incremental"]["short-lived"]["metrics"]["firstMatchedDetectionDelayTicks"])
        self.assertEqual(0, report["modes"]["full"]["never-coexisted"]["metrics"]["falseVerifiedCheckpoints"])
        self.assertLess(incremental_cost, full_cost)

    def test_delayed_and_out_of_order_delivery_stays_unknown_then_recovers_history(self):
        request = self.input("incremental")
        brief = request["worlds"][1]
        self.assertNotIn("truth", brief)
        self.assertEqual([[], [3], [2, 2]], [[o["sequence"] for o in s["deliveries"]] for s in brief["checkpoints"][1:4]])
        result, _ = replay_candidate(request)
        rows = result["worlds"][1]["checkpoints"]
        self.assertEqual(["not-observed", "unknown", "unknown", "verified", "verified"], [r["decision"] for r in rows])
        self.assertEqual([[3, 5]], rows[3]["intervals"])
        self.assertEqual([[3, 5]], rows[4]["intervals"])

    def test_timeless_union_walk_invents_the_phantom_and_is_blocked(self):
        union, _ = replay_candidate(self.input(), drop_time=True)
        report = self.report(union)
        self.assertEqual("blocked", report["status"])
        self.assertEqual(2, report["modes"]["full"]["never-coexisted"]["metrics"]["falseVerifiedCheckpoints"])
        self.assertEqual(["incremental"], report["missingModes"])

    def test_current_tick_only_loses_the_real_brief_overlap_and_is_blocked(self):
        current, _ = replay_candidate(self.input("incremental"), latest_only=True)
        report = self.report(current)
        self.assertEqual("blocked", report["status"])
        self.assertEqual(2, report["modes"]["incremental"]["short-lived"]["metrics"]["missedVerifiedCheckpoints"])

    def test_gap_cannot_be_promoted_to_absence(self):
        unsafe, _ = replay_candidate(self.input(), ignore_gaps=True)
        report = self.report(unsafe)
        self.assertEqual("blocked", report["status"])
        self.assertEqual(2, report["modes"]["full"]["short-lived"]["metrics"]["unsupportedConclusions"])

    def test_returning_unknown_after_complete_evidence_does_not_pass(self):
        full, _ = replay_candidate(self.input())
        full["worlds"][0]["checkpoints"][0].update(decision="unknown")
        self.assertEqual("blocked", self.report(full)["status"])

    def test_missing_and_duplicate_modes_are_not_a_pass(self):
        full, _ = replay_candidate(self.input())
        self.assertEqual("insufficient", self.report(full)["status"])
        self.assertEqual("insufficient", self.report()["status"])
        with self.assertRaisesRegex(replay.wire.EvaluationError, "duplicate receipt mode"):
            self.report(full, full)

    def test_resealed_wrong_expectation_still_fails_the_independent_oracle(self):
        fixture = copy.deepcopy(self.suite)
        fixture["worlds"][0]["checkpoints"][1]["expected"].update(decision="verified", intervals=[[4, 5]])
        with self.assertRaisesRegex(replay.wire.EvaluationError, "disagrees with full oracle"):
            replay.prepare(fixture, replay.graph.digest(fixture))

    def test_capture_straddling_a_change_distinguishes_touching_windows_from_proven_overlap(self):
        for second_starts, active in ((4, []), (3, [[3, 4]])):
            with self.subTest(second_starts=second_starts):
                world = {
                    "id": "capture-crosses-change",
                    "vertices": ["source", "relay", "destination"],
                    "edges": [{"id": "before", "from": "source", "to": "relay"},
                              {"id": "after", "from": "relay", "to": "destination"}],
                    "query": {"from": "source", "to": "destination"},
                    "truth": [{"sequence": 1, "edge": "before", "fromTick": 1, "untilTick": 4},
                              {"sequence": 2, "edge": "after", "fromTick": second_starts, "untilTick": 7}],
                    "checkpoints": [
                        {"at": 4, "throughSequence": 2, "deliveries": [2],
                         "expected": {"at": 4, "decision": "unknown", "intervals": []}},
                        {"at": 6, "throughSequence": 2, "deliveries": [1],
                         "expected": {"at": 6, "decision": "verified" if active else "not-observed",
                                      "intervals": active}},
                    ],
                }
                plan, expected = replay.prepare_world(world)
                for mode in ("full", "incremental"):
                    result, _ = replay_candidate({"mode": mode, "worlds": [plan]})
                    self.assertEqual(expected, result["worlds"][0]["checkpoints"])

    def test_wrong_scope_stale_revision_digest_and_partial_rows_are_invalid(self):
        result, _ = replay_candidate(self.input())
        for key, value in (("scope", "foreign"), ("releaseSha", "b" * 40), ("suiteSha256", "f" * 64), ("product", "ArchLucid")):
            with self.subTest(key=key):
                with self.assertRaisesRegex(replay.wire.EvaluationError, "receipt scope, suite, revision or product"):
                    self.report({**result, key: value})
        with self.assertRaisesRegex(replay.wire.EvaluationError, "receipt digest"):
            replay.evaluate(self.suite, SUITE_PIN, RELEASE, PRODUCT, [(result, "f" * 64)])
        result["worlds"][1]["checkpoints"].pop()
        with self.assertRaisesRegex(replay.wire.EvaluationError, "checkpoint count"):
            self.report(result)

    def test_receipt_rejects_future_or_nonmaximal_windows_and_claims_on_unknown(self):
        result, _ = replay_candidate(self.input())
        for decision, intervals in (("verified", [[3, 4], [4, 5]]), ("verified", [[3, 9]]), ("unknown", [[3, 5]])):
            with self.subTest(decision=decision, intervals=intervals):
                result["worlds"][1]["checkpoints"][3].update(decision=decision, intervals=intervals)
                with self.assertRaises(replay.wire.EvaluationError):
                    self.report(result)

    def test_forged_historical_interval_blocks_even_if_decision_agrees(self):
        result, _ = replay_candidate(self.input())
        result["worlds"][1]["checkpoints"][3].update(intervals=[[3, 4]])
        report = self.report(result)
        self.assertEqual("blocked", report["status"])
        self.assertEqual([[3, 5]], report["modes"]["full"]["short-lived"]["differences"][0]["expected"]["intervals"])

    def test_future_observation_and_regressing_watermark_are_invalid(self):
        for step, cut in ((0, 2), (2, 1)):
            with self.subTest(step=step):
                fixture = copy.deepcopy(self.suite)
                fixture["worlds"][1]["checkpoints"][step]["throughSequence"] = cut
                with self.assertRaises(replay.wire.EvaluationError):
                    replay.prepare(fixture, replay.graph.digest(fixture))

    def test_export_distinguishes_incomplete_evidence_from_no_observed_path(self):
        full, _ = replay_candidate(self.input())
        incremental, _ = replay_candidate(self.input("incremental"))
        report = self.report(full, incremental)
        short = report["modes"]["incremental"]["short-lived"]["checkpoints"]
        self.assertEqual("not-observed", short[0]["decision"])
        self.assertEqual({"at": short[1]["at"], "decision": "unknown", "intervals": [],
                          "reason": "insufficient-temporal-evidence"}, short[1])
        text = replay.render_markdown(report)
        self.assertIn(f"| incremental | short-lived | {short[1]['at']} | Unknown | insufficient temporal evidence |", text)
        self.assertIn("Not observed in the tested interval", text)

        incremental["worlds"][1]["checkpoints"][1]["decision"] = "not-observed"
        disputed = self.report(full, incremental)
        self.assertEqual("blocked", disputed["status"])
        row = disputed["modes"]["incremental"]["short-lived"]["checkpoints"][1]
        self.assertEqual(("unknown", "comparison-disagrees"), (row["decision"], row["reason"]))
        self.assertIn("| Unknown | comparison disagrees |", replay.render_markdown(disputed))

    def test_cli_round_trip_is_pinned_and_missing_receipt_exits_nonzero(self):
        cli = [sys.executable, str(ROOT / "scripts/assurance/evaluate_temporal_coherence.py"),
               "--suite", str(SUITE), "--suite-sha256", SUITE_PIN, "--release-sha", RELEASE, "--product", PRODUCT]
        receipt_args = []
        with tempfile.TemporaryDirectory() as tmp:
            for mode in replay.MODES:
                result = subprocess.run([*cli, "request", "--mode", mode], capture_output=True, check=True)
                receipt, _ = replay_candidate(replay.wire.decode(result.stdout, "CLI output"))
                path = Path(tmp) / f"{mode}.json"
                path.write_bytes(replay.wire.canonical(receipt))
                receipt_args.extend(["--receipt", str(path), replay.graph.digest(receipt)])
            completed = subprocess.run([*cli, "compare", *receipt_args], capture_output=True, check=True)
            self.assertEqual("pass", replay.wire.decode(completed.stdout, "report")["status"])
            rendered = subprocess.run([*cli, "compare", *receipt_args, "--format", "markdown"],
                                      capture_output=True, check=True, text=True)
            self.assertIn("| Unknown | insufficient temporal evidence |", rendered.stdout)
            missing = subprocess.run([*cli, "compare", *receipt_args[:3]], capture_output=True, check=False)
            self.assertEqual(1, missing.returncode)
            self.assertEqual("insufficient", replay.wire.decode(missing.stdout, "report")["status"])
            invalid = subprocess.run([*cli, "compare", *receipt_args[:-1], "f" * 64], capture_output=True, check=False)
            self.assertEqual(2, invalid.returncode)
            self.assertIn(b"receipt digest", invalid.stderr)


if __name__ == "__main__":
    unittest.main()
