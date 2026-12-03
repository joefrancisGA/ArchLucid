import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
import evaluate_cumulative_posture_replay as replay

SUITE = ROOT / "tests/assurance/fnd129/posture-worlds.json"
SUITE_PIN = "d79dfb6b0eb5ea0296282a18377d93d34f4d0f39833731f0d5a13f0c2793a4a3"
RELEASE = "a" * 40

# Test-only incremental producer. This process receives no hidden snapshots or expected
# outcomes, and computes path updates only for changed facts or reconciliation.
INCREMENTAL = """
import json, sys, time
request = json.load(sys.stdin)
results = []
for world in request['worlds']:
    start = time.monotonic_ns()
    policy = world['policy']
    predicates = [(exposure, frozenset(path)) for exposure in world['exposures'] for path in exposure['paths']]
    present, revisions, active, opened, level, count, cutoff = set(), {}, {}, None, None, 0, 0
    checkpoints = []
    for frame in world['checkpoints']:
        assert set(frame) == {'day', 'coverage', 'scoreVersion', 'deliveries', 'reconciliation'}
        prior = present.copy()
        reconciliation = frame['reconciliation']
        if reconciliation is not None:
            present = set(reconciliation['present'])
            cutoff = reconciliation['throughSequence']
        else:
            for event in frame['deliveries']:
                fact, version = event['fact'], event['sequence']
                if version <= max(cutoff, revisions.get(fact, 0)):
                    continue
                revisions[fact] = version
                if event['present']:
                    present.add(fact)
                else:
                    present.discard(fact)
        changed = prior ^ present
        matched = {}
        for i, (exposure, path) in enumerate(predicates):
            if reconciliation is not None or path & changed:
                count += 1
                active[i] = path <= present
            if active.get(i):
                matched[exposure['id']] = exposure
        state, score, critical, action = 'insufficient', None, None, 'none'
        if frame['coverage']:
            comparable = policy['scoreVersion'] == frame['scoreVersion']
            state = 'comparable' if comparable else 'incomparable'
            score = sum(exposure['weight'] for exposure in matched.values()) if comparable else None
            critical = any(exposure['critical'] for exposure in matched.values())
            delta = score - policy['baseline'] if comparable else None
            if opened is None:
                if critical or (comparable and delta >= policy['openDelta']):
                    level = 'critical' if critical else 'material'
                    action, opened = 'open-' + level, frame['day']
            elif critical and level != 'critical':
                action, level = 'escalate-critical', 'critical'
            elif not critical and comparable and delta <= policy['recoverDelta']:
                action, opened, level = 'recover', None, None
        checkpoints.append(dict(day=frame['day'], state=state, score=score, critical=critical,
                                action=action, episodeOpenedDay=opened))
    results.append(dict(worldId=world['id'], checkpoints=checkpoints,
                        counters=dict(pathChecks=count, elapsedMillis=(time.monotonic_ns()-start)//1000000)))
print(json.dumps({k: request[k] for k in ('schemaVersion','scope','suiteSha256','releaseSha','product')} |
                 {'worlds':results}))
"""


class PostureReplayTests(unittest.TestCase):
    def setUp(self):
        self.suite = replay.wire.read(SUITE)
        self.assertEqual(SUITE_PIN, replay.digest(self.suite))
        # Canned outputs are negative-control baselines for the comparator, never product evidence.
        self.receipts = [
            {"schemaVersion": 1, "scope": replay.SCOPE, "suiteSha256": SUITE_PIN,
             "releaseSha": RELEASE, "product": product, "worlds": [
                {"worldId": world["id"], "checkpoints": [copy.deepcopy(f["expected"]) for f in world["checkpoints"]],
                 "counters": {"pathChecks": 10, "elapsedMillis": 1}} for world in self.suite["worlds"]]}
            for product in sorted(replay.wire.PRODUCTS)
        ]

    def evaluate(self, receipts=None):
        return replay.evaluate(self.suite, SUITE_PIN, RELEASE,
                               [(r, replay.digest(r)) for r in self.receipts if receipts is None or r in receipts])

    def result(self, index):
        key = self.receipts[0]["worlds"][index]["worldId"]
        return next(w for w in self.evaluate()["products"]["ArchLucid"]["worlds"] if w["worldId"] == key)

    def test_hand_written_expectations_match_independent_full_state(self):
        result = self.evaluate()
        self.assertEqual("pass", result["status"])
        self.assertFalse(result["promotionAuthorized"])
        self.assertEqual([0], self.result(0)["notices"]["detectionDelayDays"])
        self.assertEqual(49, self.result(0)["work"]["fullReferencePathChecks"])

    def test_understated_gradual_deterioration_and_late_detection_are_measured(self):
        rows = self.receipts[0]["worlds"][0]["checkpoints"]
        rows[-2].update(action="none", episodeOpenedDay=None)
        rows[-1].update(action="open-material", episodeOpenedDay=180)
        self.assertEqual("blocked", self.evaluate()["status"])
        self.assertEqual([30], self.result(0)["notices"]["detectionDelayDays"])
        self.assertEqual(0, self.result(0)["notices"]["missedEpisodes"])
        self.assertIsNone(self.result(0)["work"]["producerReportedPathChecksSaved"])

    def test_missed_new_exposure_and_duplicate_notices_detected(self):
        rows = self.receipts[0]["worlds"][1]["checkpoints"]
        rows[2].update(action="none", episodeOpenedDay=None, score=0)
        self.assertEqual("blocked", self.evaluate()["status"])
        self.assertEqual(1, self.result(1)["notices"]["missedEpisodes"])
        rows[2].update(action="open-material", episodeOpenedDay=2, score=12)
        rows[3].update(action="open-material", episodeOpenedDay=2)
        self.assertEqual(1, self.result(1)["notices"]["falseNotices"])

    def test_benign_fluctuation_and_version_change_do_not_alert(self):
        for world, checkpoint in [(2, 1), (3, 1)]:
            rows = self.receipts[0]["worlds"][world]["checkpoints"]
            with self.subTest(world=world):
                rows[checkpoint]["action"] = "open-material"
                self.assertEqual("blocked", self.evaluate()["status"])
                self.assertEqual(1, self.result(world)["notices"]["falseNotices"])
                rows[checkpoint]["action"] = "none"

    def test_coverage_loss_cannot_be_known_or_clear_an_episode(self):
        row = self.receipts[0]["worlds"][4]["checkpoints"][1]
        row["episodeOpenedDay"] = None
        self.assertEqual("blocked", self.evaluate()["status"])
        row["action"] = "recover"
        with self.assertRaisesRegex(replay.wire.EvaluationError, "insufficient coverage"):
            self.evaluate()

    def test_three_small_changes_across_capture_gaps_still_open_one_material_episode(self):
        facts = [[], ["a"], ["a", "b"], [], ["a", "b", "c"], [], ["a", "b", "c"]]
        coverage = [True, True, True, False, True, False, True]
        expected = [
            {"day": day, "state": "comparable" if complete else "insufficient",
             "score": (4 * len(observed) if complete else None), "critical": False if complete else None,
             "action": "open-material" if day == 4 else "none", "episodeOpenedDay": 4 if day >= 4 else None}
            for day, (observed, complete) in enumerate(zip(facts, coverage))
        ]
        world = {
            "id": "three-small-changes", "scenario": "ordered", "facts": ["a", "b", "c"],
            "exposures": [{"id": key, "weight": 4, "critical": False, "paths": [[key]]} for key in "abc"],
            "policy": {"baseline": 0, "scoreVersion": "v1", "openDelta": 12, "recoverDelta": 2},
            "checkpoints": [{"day": day, "scoreVersion": "v1", "coverage": complete,
                             "inventory": observed, "reconcile": True, "deliveries": [], "expected": expected[day]}
                            for day, (observed, complete) in enumerate(zip(facts, coverage))],
        }
        oracle, _ = replay.reference(world)
        self.assertEqual(expected, oracle)
        payload = {"schemaVersion": 1, "scope": replay.SCOPE, "suiteSha256": SUITE_PIN,
                   "releaseSha": RELEASE, "product": "SecureNow", "worlds": [replay.world_inputs(world)]}
        run = subprocess.run([sys.executable, "-c", INCREMENTAL],
                             input=replay.wire.canonical(payload), capture_output=True, check=True)
        receipt = replay.wire.decode(run.stdout, "synthetic receipt")
        self.assertEqual(expected, receipt["worlds"][0]["checkpoints"])

    def test_critical_threshold_bypass_and_escalation(self):
        rows = self.receipts[0]["worlds"][5]["checkpoints"]
        rows[0]["action"] = rows[3]["action"] = "none"
        self.assertEqual("blocked", self.evaluate()["status"])
        self.assertEqual(2, self.result(5)["notices"]["missedNotices"])
        self.assertEqual(1, self.result(5)["notices"]["missedEpisodes"])

    def test_missing_product_checkpoint_and_counters_are_insufficient(self):
        self.assertEqual(["SecureNow"], self.evaluate(self.receipts[:1])["missingProducts"])
        self.assertEqual("insufficient", self.evaluate(self.receipts[:1])["status"])
        self.receipts[0]["worlds"][0]["checkpoints"].pop()
        self.assertIsNone(self.result(0)["notices"])
        self.receipts[0]["worlds"][1]["counters"] = None
        self.assertEqual("insufficient", self.evaluate()["status"])
        self.assertIsNone(self.result(1)["work"]["producerReportedPathChecksSaved"])

    def test_overbudget_or_duplicate_checkpoint_reject(self):
        self.receipts[0]["worlds"][0]["counters"]["elapsedMillis"] = 5001
        self.assertEqual("blocked", self.evaluate()["status"])
        rows = self.receipts[0]["worlds"][0]["checkpoints"]
        rows.append(rows[0])
        with self.assertRaisesRegex(replay.wire.EvaluationError, "duplicate candidate checkpoint"):
            self.evaluate()

    def test_pins_revision_and_unknown_inputs_fail_closed(self):
        with self.assertRaisesRegex(replay.wire.EvaluationError, "candidate receipt"):
            replay.evaluate(self.suite, SUITE_PIN, RELEASE, [(self.receipts[0], "f" * 64)])
        self.receipts[0]["releaseSha"] = "0" * 40
        with self.assertRaisesRegex(replay.wire.EvaluationError, "revision mismatch"):
            self.evaluate()
        self.suite["worlds"][0]["checkpoints"][0]["expected"]["score"] = 1
        with self.assertRaisesRegex(replay.wire.EvaluationError, "disagree"):
            replay.prepare(self.suite, replay.digest(self.suite))

    def test_requests_hide_independent_ground_truth_and_preserve_reconciliations(self):
        external = replay.request(self.suite, SUITE_PIN, RELEASE, "ArchLucid")
        self.assertNotIn("expected", str(external))
        self.assertNotIn("inventory", str(external))
        frames = external["worlds"][1]["checkpoints"]
        self.assertIsNone(frames[1]["reconciliation"])
        self.assertEqual(3, frames[2]["reconciliation"]["throughSequence"])
        self.assertIn("route", frames[2]["reconciliation"]["present"])

    def test_incremental_process_passes_independent_oracle_and_measures_work(self):
        with tempfile.TemporaryDirectory() as tmp:
            adapter = Path(tmp) / "incremental.py"
            adapter.write_text(INCREMENTAL, encoding="utf-8")
            pin = replay.wire._digest_file(adapter)
            receipts = Path(tmp) / "receipts"
            report = replay.run_adapters(self.suite, SUITE_PIN, RELEASE,
                                         [(p, adapter, pin) for p in sorted(replay.wire.PRODUCTS)], 10, receipts)
            for product in replay.wire.PRODUCTS:
                retained = replay.wire.read(receipts / f"{product}.json")
                self.assertEqual(report["products"][product]["receiptSha256"], replay.digest(retained))
            self.assertEqual("pass", report["status"])
            self.assertEqual(2, len(report["execution"]))
            self.assertGreater(report["execution"]["ArchLucid"]["runnerElapsedMillis"], 0)
            row = next(w for w in report["products"]["ArchLucid"]["worlds"]
                       if w["worldId"] == "six-month-gradual-deterioration")
            self.assertEqual(15, row["work"]["producerReportedCounters"]["pathChecks"])
            self.assertEqual(34, row["work"]["producerReportedPathChecksSaved"])
            with self.assertRaisesRegex(replay.wire.EvaluationError, "adapter file digest"):
                replay.run_adapters(self.suite, SUITE_PIN, RELEASE, [("ArchLucid", adapter, "0" * 64)], 10)

    def test_late_duplicate_after_recovery_cannot_reopen_material_alert(self):
        suite = copy.deepcopy(self.suite)
        world = suite["worlds"][1]
        recovered = world["checkpoints"][3]
        old_activation = copy.deepcopy(recovered["deliveries"][1])
        # Place the activation again in a later, non-reconciling frame. The candidate
        # cannot read the inventory, while the full reference independently uses it.
        final = copy.deepcopy(recovered)
        final.update(day=5, deliveries=[old_activation, copy.deepcopy(old_activation)])
        final["expected"].update(day=5, action="none")
        final["reconcile"] = False
        final["inventory"] = copy.deepcopy(world["checkpoints"][-1]["inventory"])
        world["checkpoints"].append(final)
        pin = replay.digest(suite)
        request = replay.request(suite, pin, RELEASE, "ArchLucid")
        runner = subprocess.run([sys.executable, "-c", INCREMENTAL],
                                input=replay.wire.canonical(request), capture_output=True, check=True)
        receipt = replay.wire.decode(runner.stdout, "incremental receipt")
        actual = receipt["worlds"][1]["checkpoints"]
        oracle, _ = replay.reference(world)
        self.assertEqual(oracle, actual)
        self.assertEqual([2], [row["day"] for row in actual if row["action"] == "open-material"])
        self.assertEqual("recover", actual[3]["action"])
        self.assertEqual(0, actual[-1]["score"])
        self.assertIsNone(actual[-1]["episodeOpenedDay"])

    def test_cli_distinguishes_hold_from_invalid_evidence(self):
        command = [sys.executable, str(ROOT / "scripts/assurance/evaluate_cumulative_posture_replay.py"),
                   "--suite", str(SUITE), "--suite-sha256", SUITE_PIN, "--release-sha", RELEASE]
        hold = subprocess.run(command + ["compare"], capture_output=True, check=False)
        self.assertEqual(1, hold.returncode, hold.stderr)
        self.assertEqual("insufficient", replay.wire.decode(hold.stdout, "CLI")["status"])
        bad = subprocess.run(command + ["compare", "--receipt", "/nonexistent", "0" * 64],
                             capture_output=True, check=False)
        self.assertEqual(2, bad.returncode)
        self.assertFalse(bad.stdout)
