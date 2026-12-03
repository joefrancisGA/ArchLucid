import copy
import json
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import unittest

import importlib

# Avoid importing other `test_*` modules via static imports.
# These are used as helper libraries here; load them lazily to reduce tight coupling
# and to avoid "tests importing tests" patterns flagged by static analysis.
posture = importlib.import_module("test_evaluate_cumulative_posture_replay")
temporal = importlib.import_module("test_evaluate_temporal_coherence")


class ScopedAssuranceTests(unittest.TestCase):
    def test_restart_replays_exact_observation_without_duplicate_or_lost_next(self):
        first, second, third = (dict(ordinal=i, id=f"obs-{i}", change={"observed": i}) for i in range(1, 4))
        with tempfile.TemporaryDirectory() as directory:
            db = Path(directory) / "checkpoint.db"
            script = posture.ROOT / "scripts/assurance/replay_synthetic_observation_checkpoint.py"

            def run(*batch, okay=True):
                out = subprocess.run([sys.executable, str(script), "--database", str(db)],
                                     input=json.dumps(batch), capture_output=True, text=True, timeout=10)
                self.assertEqual(out.returncode, 0 if okay else 2, out.stderr)
                return json.loads(out.stdout) if okay else out.stderr

            self.assertEqual(run(first), {"previousCheckpoint": 0, "checkpoint": 1, "applied": ["obs-1"]})
            self.assertIn("conflicts", run(dict(first, change={"observed": "other"}), okay=False))
            self.assertIn("gap", run(third, okay=False))
            self.assertEqual(run(first, second), {
                "previousCheckpoint": 1, "checkpoint": 2, "applied": ["obs-2"],
            })
            fourth_gap = dict(third, ordinal=5, id="obs-5")
            self.assertIn("gap", run(third, fourth_gap, okay=False))
            self.assertEqual(run(third), {"previousCheckpoint": 2, "checkpoint": 3, "applied": ["obs-3"]})
            with sqlite3.connect(db) as connection:
                seen = connection.execute("SELECT observation_id FROM applied ORDER BY ordinal").fetchall()
            self.assertEqual(seen, [("obs-1",), ("obs-2",), ("obs-3",)])

    def test_selective_delivery_opens_never_previously_reachable_exposure(self):
        fixture = posture.replay.wire.read(posture.SUITE)
        self.assertEqual(posture.SUITE_PIN, posture.replay.digest(fixture))
        world = copy.deepcopy(fixture["worlds"][1])
        world["checkpoints"] = world["checkpoints"][:4]
        world["exposures"].append({
            "id": "unaffected", "weight": 4, "critical": False, "paths": [["unrelated"]],
        })
        checkpoint = world["checkpoints"][2]
        checkpoint["reconcile"] = False
        checkpoint["deliveries"].insert(0, {"sequence": 2, "fact": "route", "present": True})
        external = posture.replay.world_inputs(world)
        expected, full_work = posture.replay.reference(world)
        self.assertFalse(any(frame["reconciliation"] for frame in external["checkpoints"][1:]))
        output = subprocess.run([sys.executable, "-c", posture.INCREMENTAL], input=json.dumps({
            "schemaVersion": 1, "scope": posture.replay.SCOPE, "suiteSha256": posture.SUITE_PIN,
            "releaseSha": posture.RELEASE, "product": "SecureNow", "worlds": [external],
        }), capture_output=True, text=True, check=True, timeout=10)
        actual = json.loads(output.stdout)["worlds"][0]
        self.assertEqual(actual["checkpoints"], expected)
        self.assertEqual([0, 0, 12, 0], [row["score"] for row in expected])
        self.assertEqual(["none", "none", "open-material", "recover"], [row["action"] for row in expected])
        self.assertLess(actual["counters"]["pathChecks"], full_work)

    def test_known_edges_with_nonoverlapping_times_do_not_prove_path(self):
        world = {
            "id": "three-no-common-time", "vertices": ["start", "middle", "last", "end"],
            "query": {"from": "start", "to": "end"},
            "edges": [{"id": edge, "from": src, "to": dest} for edge, src, dest in [
                ("first", "start", "middle"), ("second", "middle", "last"), ("third", "last", "end")]],
            "truth": [
                {"sequence": 1, "edge": "first", "fromTick": 0, "untilTick": 5},
                {"sequence": 2, "edge": "second", "fromTick": 3, "untilTick": 7},
                {"sequence": 3, "edge": "third", "fromTick": 6, "untilTick": 10},
            ],
            "checkpoints": [{"at": at, "throughSequence": through, "deliveries": [delivery],
                             "expected": {"at": at, "decision": decision, "intervals": []}}
                            for at, through, delivery, decision in [
                                (4, 1, 1, "not-observed"), (6, 3, 3, "unknown"), (8, 3, 2, "not-observed")]],
        }
        external, expected = temporal.replay.prepare_world(world)
        request = {"mode": "incremental", "worlds": [external]}
        result, _ = temporal.replay_candidate(request)
        self.assertEqual(result["worlds"][0]["checkpoints"], expected)
        timeless, _ = temporal.replay_candidate(request, drop_time=True)
        self.assertEqual(timeless["worlds"][0]["checkpoints"][-1]["decision"], "verified")
        comparison = temporal.replay.compare_world(timeless["worlds"][0]["checkpoints"], expected)
        self.assertEqual(1, comparison["metrics"]["falseVerifiedCheckpoints"])
