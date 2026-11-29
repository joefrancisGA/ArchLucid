from collections import defaultdict, deque
import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
import evaluate_stateful_path_feasibility as suite

FILE = ROOT / "tests/assurance/fnd156/symbolic-worlds.json"
PIN = "902e2bab25b5d534c9e1defd8169337af9a879dec2253d37d0684c6cd6f6da51"
REVISION = "a" * 40


def bounded_candidate(request, *, unsound=False):
    """Test-only queue traversal over abstract fixtures, separate from the exhaustive oracle."""
    worlds = []
    for world in request["worlds"]:
        graph, previous, cached = {}, None, None
        frames = []
        for frame in world["frames"]:
            assert "expected" not in frame
            if request["mode"] == "incremental":
                for key in frame["patch"]["removed"]:
                    del graph[key]
                graph.update({row["id"]: row for row in frame["patch"]["upsert"]})
            else:
                graph = {row["id"]: row for row in frame["transitions"]}

            # Never reuse results across a change in any fact, evidence revision, budget or coverage.
            key = (tuple(suite.wire.canonical(graph[id_]) for id_ in sorted(graph)),
                   frame["revision"], frame["coverage"], frame["budget"])
            if request["mode"] == "incremental" and key == previous:
                row = {**cached, "id": frame["id"], "reused": True, "expandedStates": 0}
            else:
                row = evaluate_frame(world, frame, graph, unsound=unsound)
            frames.append(row)
            previous, cached = key, row
        worlds.append({"worldId": world["id"], "frames": frames})
    return {**request, "worlds": worlds}


def evaluate_frame(world, frame, graph, *, unsound):
    queue = deque([([{"via": None, **world["initial"]}], True)])
    indexed = defaultdict(list)
    for key in sorted(graph):
        edge = graph[key]
        indexed[(edge["from"], edge["principal"])].append(edge)
    visited = set()
    possible = False
    expanded = 0

    def result(status, reason, witness=None):
        return {"id": frame["id"], "status": status, "reason": reason,
                "gate": "model-supported" if status == "feasible" else "withhold",
                "witness": witness or [], "expandedStates": expanded, "reused": False}

    if not frame["coverage"]:
        return result("unknown", "coverage")

    while queue:
        path, supported = queue.popleft()
        point = path[-1]
        node, principal, tick, until = (point[k] for k in ("node", "principal", "tick", "permitUntil"))
        if node == world["goal"]:
            if supported:
                return result("feasible", "verified-model", path)
            possible = True
            continue
        if len(path) > world["horizon"]:
            continue

        key = (node, tick) if unsound else (node, principal, tick, until, supported)
        if key in visited:
            continue
        if expanded == frame["budget"]:
            return result("unknown", "budget")
        visited.add(key)
        expanded += 1
        for row in indexed[(node, principal)]:
            outside_scope = row["scope"] != world["scope"]
            condition_denied = row["condition"] == "not-met" or row["evidence"] == "denied"
            window_closed = tick not in range(row["begin"], row["end"])
            if outside_scope or condition_denied or window_closed or (row["needsPermit"] and until <= tick):
                continue
            next_role = row["nextPrincipal"]
            end = max(row["grantUntil"], until if next_role == principal else 0)
            valid = supported and (row["condition"], row["evidence"]) == ("met", "known")
            following = {"via": row["id"], "node": row["to"], "principal": next_role, "tick": tick + 1, "permitUntil": end}
            queue.append((path + [following], valid))

    return result("unknown", "conditional") if possible else result("infeasible", "no-compatible-state")


class StatefulAuthorizationTests(unittest.TestCase):
    def setUp(self):
        self.fixture = suite.wire.read(FILE)
        self.assertEqual(PIN, suite.rules.digest(self.fixture))

    def make(self, product="SecureNow", mode="incremental", **options):
        return bounded_candidate(suite.request(self.fixture, PIN, REVISION, product, mode), **options)

    def compare(self, *receipts):
        return suite.compare(self.fixture, PIN, REVISION, [(r, suite.rules.digest(r)) for r in receipts])

    @staticmethod
    def case(receipt, id_):
        return next(row["frames"] for row in receipt["worlds"] if row["worldId"] == id_)

    def test_exhaustive_reference_and_bounded_full_incremental_results_agree_for_both_products(self):
        receipts = []
        for product in sorted(suite.wire.PRODUCTS):
            full = self.make(product, "full")
            incremental = self.make(product)
            self.assertEqual(
                [[(f["status"], f["reason"], f["gate"], f["witness"]) for f in row["frames"]] for row in full["worlds"]],
                [[(f["status"], f["reason"], f["gate"], f["witness"]) for f in row["frames"]] for row in incremental["worlds"]])
            receipts.extend([full, incremental])
        result = self.compare(*receipts)
        self.assertEqual("pass", result["status"])
        self.assertEqual(4, len(result["runs"]))
        self.assertFalse(result["promotionAuthorized"])

    def test_structural_confidence_cannot_substitute_for_a_verified_handoff(self):
        receipt = self.make()
        false_chain = self.case(receipt, "incompatible-identity")[0]
        proved, nontransferable = self.case(receipt, "verified-handoff")
        self.assertEqual(("infeasible", "withhold"), (false_chain["status"], false_chain["gate"]))
        self.assertEqual("feasible", proved["status"])
        self.assertEqual(["role-a", "role-b", "role-b"], [s["principal"] for s in proved["witness"]])
        self.assertEqual([3, 0, 0], [s["permitUntil"] for s in proved["witness"]])
        self.assertEqual("infeasible", nontransferable["status"])

    def test_conditional_prerequisites_explicit_denial_and_missing_evidence(self):
        cases = self.case(self.make(), "conditional-or-denied")
        self.assertEqual(["conditional", "no-compatible-state", "no-compatible-state", "conditional", "verified-model"],
                         [f["reason"] for f in cases])
        self.assertTrue(all(f["gate"] == "withhold" and not f["witness"] for f in cases[:-1]))

    def test_lease_expiry_nonoverlapping_validity_and_fresh_grant(self):
        cases = self.case(self.make(), "temporal-and-expiry")
        self.assertEqual(["infeasible", "infeasible", "feasible"], [f["status"] for f in cases])
        self.assertEqual([0, 3, 3], [s["permitUntil"] for s in cases[2]["witness"]])

    def test_revisited_state_and_same_node_same_time_permit_collisions(self):
        revisit, collision = self.case(self.make(), "revisit-with-permit")
        self.assertEqual(["start", "desk", "start", "done"], [s["node"] for s in revisit["witness"]])
        self.assertEqual("b-issued", collision["witness"][1]["via"])
        broken = self.compare(self.make(unsound=True))
        self.assertEqual("blocked", broken["status"])
        self.assertEqual(1, broken["runs"]["SecureNow:incremental"]["revisit-with-permit"]["metrics"]["falseInfeasible"])

    def test_alternate_remains_available_after_the_first_route_is_denied(self):
        frame = self.case(self.make(), "alternate-route")[0]
        self.assertEqual(["b-enter", "b-finish"], [s["via"] for s in frame["witness"][1:]])

    def test_bounded_and_incomplete_results_withhold_authority(self):
        receipt = self.make()
        frames = self.case(receipt, "bounded-search")
        self.assertEqual([("unknown","budget"), ("unknown","budget"), ("feasible","verified-model")],
                         [(r["status"], r["reason"]) for r in frames])
        self.assertEqual([1, 0], [row["expandedStates"] for row in frames[:2]])
        self.assertEqual(["infeasible", "unknown", "feasible"], [r["status"] for r in self.case(receipt, "scope-and-coverage")])
        self.assertEqual("withhold", self.case(receipt, "scope-and-coverage")[1]["gate"])

    def test_revocation_removal_and_evidence_revision_invalidate_unchanged_reuse(self):
        request = suite.request(self.fixture, PIN, REVISION, "SecureNow", "incremental")
        row = next(w for w in request["worlds"] if w["id"] == "incremental-revocation")
        self.assertEqual({"removed": [], "upsert": []}, row["frames"][1]["patch"])
        self.assertEqual(["finish"], row["frames"][3]["patch"]["removed"])
        self.assertEqual({"removed": [], "upsert": []}, row["frames"][-1]["patch"])
        self.assertTrue(all("expected" not in f and "transitions" not in f for f in row["frames"]))
        receipt = bounded_candidate(request)
        frames = self.case(receipt, "incremental-revocation")
        self.assertEqual([False, True, False, False, False, False], [f["reused"] for f in frames])
        self.assertEqual(["feasible", "feasible", "infeasible", "infeasible", "feasible", "feasible"], [f["status"] for f in frames])
        frames[-1].update(reused=True, expandedStates=0)
        with self.assertRaisesRegex(suite.wire.EvaluationError, "stale reuse claim"):
            self.compare(receipt)

    def test_fabricated_witness_false_feasibility_and_authority_are_counted_and_blocked(self):
        receipt = self.make()
        report = self.case(receipt, "incompatible-identity")[0]
        report.update(status="feasible", reason="verified-model", gate="model-supported",
                      witness=[{"via": None, "node": "start", "principal": "role-a", "tick": 0, "permitUntil": 0},
                               {"via": "enter", "node": "station", "principal": "role-b", "tick": 1, "permitUntil": 0},
                               {"via": "finish", "node": "done", "principal": "role-b", "tick": 2, "permitUntil": 0}])
        result = self.compare(receipt)
        self.assertEqual("blocked", result["status"])
        metrics = result["runs"]["SecureNow:incremental"]["incompatible-identity"]["metrics"]
        self.assertEqual((1, 1, 1), (metrics["falseFeasible"], metrics["invalidWitnesses"], metrics["unsupportedAuthority"]))

    def test_exhaustion_is_not_infeasible_even_if_the_witness_is_not_yet_seen(self):
        receipt = self.make()
        self.case(receipt, "bounded-search")[0].update(status="infeasible", reason="no-compatible-state")
        result = self.compare(receipt)
        self.assertEqual("blocked", result["status"])
        self.assertEqual(1, result["runs"]["SecureNow:incremental"]["bounded-search"]["metrics"]["falseInfeasible"])

    def test_resealed_impossible_fixture_cannot_be_used_as_ground_truth(self):
        fixture = copy.deepcopy(self.fixture)
        expected = fixture["worlds"][0]["frames"][0]["expected"]
        expected.update(status="feasible", reason="verified-model", gate="model-supported")
        with self.assertRaisesRegex(suite.wire.EvaluationError, "disagrees with exhaustive"):
            suite.prepare(fixture, suite.rules.digest(fixture))

    def test_pin_headers_missing_runs_and_cli_exit(self):
        receipt = self.make()
        self.assertEqual("insufficient", self.compare(receipt)["status"])
        for key, value in (("scope", "foreign"), ("suiteSha256", "f"*64), ("releaseSha", "b"*40)):
            with self.subTest(field=key):
                with self.assertRaisesRegex(suite.wire.EvaluationError, "scope, suite or revision"):
                    self.compare({**receipt, key: value})
        with self.assertRaisesRegex(suite.wire.EvaluationError, "duplicate product"):
            self.compare(receipt, receipt)
        cli = [sys.executable, str(ROOT / "scripts/assurance/evaluate_stateful_path_feasibility.py"),
               "--suite", str(FILE), "--suite-sha256", PIN, "--release-sha", REVISION]
        request = subprocess.run([*cli, "request", "--product", "SecureNow", "--mode", "incremental"],
                                 capture_output=True, check=True, timeout=10)
        self.assertEqual(receipt, bounded_candidate(suite.wire.decode(request.stdout, "request")))
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "receipt.json"
            path.write_bytes(suite.wire.canonical(receipt))
            held = subprocess.run([*cli, "compare", "--receipt", str(path), suite.rules.digest(receipt)],
                                  capture_output=True, check=False, timeout=10)
            self.assertEqual(1, held.returncode)
            self.assertEqual("insufficient", suite.wire.decode(held.stdout, "report")["status"])


if __name__ == "__main__":
    unittest.main()
