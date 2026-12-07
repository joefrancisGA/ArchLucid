"""New negative controls on existing, independently authored assurance models."""

import copy
import subprocess
import sys
import unittest

import test_evaluate_conditional_risk_acceptance as waiver
import test_evaluate_cumulative_posture_replay as posture
import test_evaluate_systemic_remediation as rollout

from bounded_recollection_trial import QueueResult, Result, Sample, recollect, recollect_partial_refresh_timeline


class DecisionBoundaryRegressionTests(unittest.TestCase):
    def test_stale_health_cannot_close_the_old_instance_after_a_shared_partial_rollout(self):
        artifact = rollout.suite.wire.read(rollout.FILE)
        self.assertEqual(rollout.PIN, rollout.suite.rules.digest(artifact))
        frame = artifact["worlds"][0]["checkpoints"][3]
        frame["observations"]["beta"].update(runtime="effective", observedGeneration="old-health-probe")
        frame["expected"]["beta"]["state"] = "pending"
        pin = rollout.suite.rules.digest(artifact)
        _, expected, _ = rollout.suite.prepare(artifact, pin)
        request = rollout.suite.request(artifact, pin, rollout.REVISION, "SecureNow")
        result = rollout.project_candidate(request)
        world = next(row for row in result["worlds"] if row["worldId"] == "shared-rollout")
        decision = world["checkpoints"][3]["instances"]
        self.assertEqual("effective", decision["alpha"]["state"])
        self.assertEqual("pending", decision["beta"]["state"])
        self.assertNotIn("deployed-corrected", decision["beta"]["milestones"])
        decision["beta"] = copy.deepcopy(decision["alpha"])
        report = rollout.suite.compare_world(world, expected["shared-rollout"])
        self.assertEqual(1, report["metrics"]["prematureClosures"])

    def test_volatile_dependency_exhausts_budget_without_a_definitive_result(self):
        consumed = []

        def observations():
            for before, after in [(1, 2), (2, 4), (4, 5), (5, 5)]:
                consumed.append((before, after))
                # Even returning to the same observed value doesn't make an epoch stable.
                yield Sample("project-one", "dependency", before, after, "absent")

        self.assertEqual(Result("unknown", 3, None), recollect("project-one", "dependency", observations(), maximum=3))
        self.assertEqual([(1, 2), (2, 4), (4, 5)], consumed)
        self.assertEqual(Result("observed", 4, "absent"),
                         recollect("project-one", "dependency", observations(), maximum=4))

    def test_partial_refresh_fair_requeue_matches_temporal_runner_exhaustion_honesty(self):
        """Pinned timeline mirrors TemporalRecollectionRunnerTests unstable reads: A, B, A then exhaust."""
        first = recollect_partial_refresh_timeline(
            "project-one", ("dependency-a", "dependency-b"),
            (("dependency-a", False), ("dependency-b", False), ("dependency-a", False)),
            maximum=3,
        )
        self.assertEqual(QueueResult("unknown", 3, ("dependency-a", "dependency-b", "dependency-a"), None), first)

        starved = recollect_partial_refresh_timeline(
            "project-one", ("dependency-a", "dependency-b"),
            (("dependency-a", False), ("dependency-b", True)),
            maximum=2,
        )
        self.assertEqual(("dependency-a", "dependency-b"), starved.dequeue_order)
        self.assertEqual("observed", starved.decision)
        self.assertEqual(2, starved.attempts)
        self.assertEqual("present", starved.state)

        first_hit = recollect_partial_refresh_timeline(
            "project-one", ("dependency-a", "dependency-b"),
            (("dependency-a", True),),
            maximum=2,
        )
        self.assertEqual(QueueResult("observed", 1, ("dependency-a",), "present"), first_hit)

        blank_dropped = recollect_partial_refresh_timeline(
            "project-one", ("   ", "dependency-a", "dependency-b"),
            (("dependency-a", True),),
            maximum=2,
        )
        self.assertEqual(QueueResult("observed", 1, ("dependency-a",), "present"), blank_dropped)

    def test_foreign_or_partial_observation_never_spends_its_value_as_proof(self):
        invalid = [Sample("project-other", "dependency", 8, 8, "present"),
                   Sample("project-one", "sibling", 8, 8, "present"),
                   Sample("project-one", "dependency", 8, None, "absent")]
        self.assertEqual(Result("unknown", 3, None),
                         recollect("project-one", "dependency", iter(invalid), maximum=3))

    def test_only_the_changed_control_causes_an_acceptance_review(self):
        fixture = waiver.assurance.wire.read(waiver.SUITE)
        self.assertEqual(waiver.SUITE_PIN, waiver.assurance.rules.digest(fixture))
        args = (fixture, waiver.SUITE_PIN, waiver.REVISION, "SecureNow")
        full, full_checks = waiver.candidate(waiver.assurance.request(*args, "full"))
        request = waiver.assurance.request(*args, "incremental")
        change = next(row for row in request["worlds"] if row["id"] == "control-loss")["checkpoints"][1]
        self.assertEqual(["affected"], list(change["changes"]))
        incremental, incremental_checks = waiver.candidate(request)
        self.assertEqual((6, 3), (full_checks["control-loss"], incremental_checks["control-loss"]))
        timeline = waiver.ConditionalRiskAcceptanceTests.timeline
        expected = timeline(full, "control-loss")
        got = timeline(incremental, "control-loss")
        self.assertEqual(expected, got)
        self.assertEqual([[], ["primary"], []], [row["notices"] for row in got])
        got[1]["notices"].append("unaffected")
        got[1]["reviews"].append("unaffected")
        compared = waiver.assurance.compare_world(got, expected)
        self.assertEqual(1, compared["metrics"]["unnecessaryNotices"])
        self.assertEqual(1, compared["metrics"]["unnecessaryReviewCheckpoints"])

    def posture(self, key):
        fixture = posture.replay.wire.read(posture.SUITE)
        self.assertEqual(posture.SUITE_PIN, posture.replay.digest(fixture))
        return next(world for world in fixture["worlds"] if world["id"] == key)

    def replay_posture(self, world):
        request = {"schemaVersion": 1, "scope": posture.replay.SCOPE, "suiteSha256": posture.SUITE_PIN,
                   "releaseSha": posture.RELEASE, "product": "SecureNow",
                   "worlds": [posture.replay.world_inputs(world)]}
        process = subprocess.run([sys.executable, "-c", posture.INCREMENTAL],
                                 input=posture.replay.wire.canonical(request), capture_output=True, check=True, timeout=60)
        return posture.replay.wire.decode(process.stdout, "synthetic replay")["worlds"][0]["checkpoints"]

    def test_same_inventory_with_new_score_version_does_not_trigger_deterioration(self):
        world = self.posture("score-version-is-not-deterioration")
        world["policy"]["baseline"] = 11
        first = world["checkpoints"][0]
        first["inventory"] = ["path"]
        world["checkpoints"][1]["deliveries"] = []
        facts = [row["inventory"] for row in world["checkpoints"]]
        self.assertEqual([["path"]] * 3, facts)
        expected, _ = posture.replay.reference(world)
        actual = self.replay_posture(world)
        self.assertEqual(expected, actual)
        self.assertEqual([("comparable", 11), ("incomparable", None), ("comparable", 11)],
                         [(row["state"], row["score"]) for row in actual])
        self.assertEqual(["none"] * 3, [row["action"] for row in actual])
        actual[1]["score"] = 31
        with self.assertRaisesRegex(posture.replay.wire.EvaluationError, "unavailable score"):
            posture.replay.validate_frame(actual[1], {0, 1, 2})

    def test_material_episode_escalates_once_ignores_replay_and_recovers(self):
        world = self.posture("critical-threshold-bypass-and-escalation")
        world["checkpoints"].append(dict(
            day=5, scoreVersion="v1", coverage=True, inventory=[], reconcile=False, expected={},
            deliveries=[dict(sequence=3, fact="ordinary", present=False),
                        dict(sequence=4, fact="critical", present=False)],
        ))
        expected, _ = posture.replay.reference(world)
        actual = self.replay_posture(world)
        self.assertEqual(expected, actual)
        self.assertEqual(["open-material", "escalate-critical", "none", "recover"],
                         [row["action"] for row in actual[2:]])
        self.assertEqual([2, 2, 2, None], [row["episodeOpenedDay"] for row in actual[2:]])
        actual[4]["action"] = "escalate-critical"
        self.assertEqual(1, posture.replay.notice_metrics(expected, actual)["falseNotices"])
