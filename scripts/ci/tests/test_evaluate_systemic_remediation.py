import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_systemic_remediation as suite

FILE = ROOT / "tests/assurance/fnd145/systemic-worlds.json"
PIN = "5f5bdf50f2ccb5af72b5a6b2dedd807c1e9ffc1a0b073e342efcb8e9e854d9fc"
REVISION = "a" * 40


def project_candidate(document):
    """A separate test-only producer. It sees no reviewed conclusions or reference outputs."""
    result = []
    for world in document["worlds"]:
        assert "baselineAttribution" not in world and "expectedPlan" not in world
        modules = {row["id"]: row["versions"] for row in world["modules"]}
        targets = {row["id"]: row for row in world["instances"]}
        findings = {f: id_ for id_, target in targets.items() for f in target["findings"]}
        base = world["checkpoints"][0]["observations"]
        checkpoints = []
        verified, setbacks = set(), {}
        attribution = {}

        def observable(observation):
            return (world["scope"], observation["generation"]) == (
                observation["scope"], observation["observedGeneration"])

        for id_, item in targets.items():
            row = base[id_]
            answer = "unknown"
            if observable(row):
                if row["runtime"] == "effective":
                    answer = "none"
                if row["runtime"] == "exposed" and row["module"] == item["module"]:
                    declared = modules[item["module"]][row["version"]]
                    if row["configured"] == "effective" and (row["override"] or declared == "effective"):
                        answer = "runtime"
                    elif (row["configured"], declared, row["override"]) == ("exposed", "exposed", False):
                        answer = item["module"]
            attribution[id_] = answer

        actions = {}
        for opt in world["actions"]:
            hits = {findings[tag] for tag in opt["effects"]}
            if (not any(targets[t]["protected"] for t in opt["touches"])
                    and all(observable(base[t]) and base[t]["runtime"] == "exposed" for t in hits)
                    and opt["source"] in [None, *modules]
                    and (opt["layer"] != "source" or {attribution[t] for t in opt["touches"]} == {opt["source"]})):
                actions[opt["id"]] = (opt, hits)
        # Enumerate all admissible binary selections without consulting the expected plan.
        best_key, selected, covered = (0, 0, []), [], []
        choices = sorted(actions)
        for mask in range(1 << len(choices)):
            ids = [id_ for i, id_ in enumerate(choices) if (mask >> i) & 1]
            if any(sum(actions[id_][0][key] for id_ in ids) > bound for key, bound in world["limits"].items()):
                continue
            effects = sorted({hit for id_ in ids for hit in actions[id_][1]})
            score = sum(targets[t]["weight"] for t in effects)
            key = (-score, len(ids), ids)
            if key < best_key:
                best_key, selected, covered = key, ids, effects

        for frame in world["checkpoints"]:
            assert "expected" not in frame
            decisions = {}
            for id_, row in frame["observations"].items():
                bound = observable(row)
                cause = attribution[id_]
                source_fix = frame["corrected"].get(cause)
                proof = [
                    source_fix is not None and modules[cause][source_fix] == "effective",
                    frame["approved"].get(cause) == source_fix,
                    row["module"] == cause and row["version"] == source_fix
                    and row["scope"] == world["scope"] and row["configured"] == "effective",
                    bound and row["runtime"] == "effective",
                ]
                count = (proof + [False]).index(False)
                state = "pending"
                if count == 4:
                    verified.add(id_)
                    state = "effective"
                    guard = row["guard"]
                    if (id_ in setbacks and guard is not None and row["generation"] != setbacks[id_]
                            and (guard["generation"], guard["rejectedVersion"], guard["at"])
                            == (row["generation"], base[id_]["version"], frame["at"])):
                        count += 1
                        state = "recurrence-prevented"
                elif bound and row["runtime"] == "exposed":
                    state = "regressed" if id_ in verified else "open"
                    if state == "regressed":
                        setbacks[id_] = row["generation"]
                elif cause == "none" and bound and row["runtime"] == "effective":
                    state = "unaffected"
                decisions[id_] = {"state": state, "milestones":
                    ["source-corrected", "plan-approved", "deployed-corrected", "runtime-effective", "recurrence-prevented"][:count]}
            checkpoints.append({"at": frame["at"], "instances": decisions})
        result.append({"worldId": world["id"], "attribution": attribution, "checkpoints": checkpoints,
                       "plan": {"selected": selected, "coveredInstances": covered, "benefit": -best_key[0]}})
    return {**document, "worlds": result}


class SystemicRemediationTests(unittest.TestCase):
    def setUp(self):
        self.fixture = suite.wire.read(FILE)
        self.assertEqual(PIN, suite.rules.digest(self.fixture))

    def receipt(self, product="SecureNow"):
        return project_candidate(suite.request(self.fixture, PIN, REVISION, product))

    def compare(self, *receipts):
        return suite.compare(self.fixture, PIN, REVISION, [(r, suite.rules.digest(r)) for r in receipts])

    @staticmethod
    def world(receipt, name):
        return next(row for row in receipt["worlds"] if row["worldId"] == name)

    def test_both_test_producers_match_hand_written_independent_results(self):
        result = self.compare(*(self.receipt(product) for product in suite.wire.PRODUCTS))
        self.assertEqual("pass", result["status"])
        self.assertFalse(result["promotionAuthorized"])
        report = result["products"]["SecureNow"]["shared-rollout"]["metrics"]
        self.assertEqual(2, report["correctAttributions"])
        self.assertEqual(2, report["attributableInstances"])
        self.assertEqual(["alpha"], report["verifiedRecurrencePreventionInstances"])
        self.assertEqual([], report["missedSystemicCauses"])

    def test_dotnet_inputs_are_bound_to_reviewed_projection_without_expected_outputs(self):
        _, _, projected = suite.prepare(self.fixture, PIN)
        staged = suite.wire.read(FILE.with_name("optimizer-inputs.json"))
        self.assertEqual(projected, staged)
        shared = next(row for row in staged if row["worldId"] == "shared-rollout")
        options = {action["id"]: action for action in shared["actions"]}
        self.assertEqual(["alpha", "beta"], options["module-fix"]["coverage"])
        self.assertFalse(options["bulk-breaks-override"]["eligible"])
        self.assertTrue(options["disruptive-quick-fix"]["eligible"])
        self.assertGreater(options["disruptive-quick-fix"]["disruption"], shared["limits"]["disruption"])

    def test_shared_scope_and_duplicate_finding_paths_count_only_two_instances(self):
        world = self.world(self.receipt(), "shared-rollout")
        self.assertEqual({"alpha": "module.shared", "beta": "module.shared", "safe": "none"}, world["attribution"])
        self.assertEqual({"selected": ["module-fix"], "coveredInstances": ["alpha", "beta"], "benefit": 10}, world["plan"])

    def test_nested_scope_missing_lineage_and_runtime_only_drift_are_not_one_cause(self):
        receipt = self.receipt()
        nested = self.world(receipt, "nested-lineage")
        self.assertEqual("module.shared.module.inner", nested["attribution"]["inner"])
        self.assertEqual("module.shared", nested["attribution"]["outer"])
        for id_ in ("wrong", "unbound", "foreign"):
            self.assertEqual("unknown", nested["attribution"][id_])
        self.assertEqual(["fix-inner", "fix-outer-instance"], nested["plan"]["selected"])
        drift = self.world(receipt, "runtime-drift")
        self.assertEqual("runtime", drift["attribution"]["drift"])
        self.assertEqual(["correct-runtime"], drift["plan"]["selected"])

    def test_milestones_partial_stale_and_redeploy_do_not_collapse_into_closure(self):
        rows = self.world(self.receipt(), "shared-rollout")["checkpoints"]
        alpha = [r["instances"]["alpha"] for r in rows]
        beta = [r["instances"]["beta"] for r in rows]
        self.assertEqual(["open", "open", "open", "effective", "effective", "regressed", "effective", "recurrence-prevented"],
                         [r["state"] for r in alpha])
        self.assertEqual(["source-corrected"], alpha[1]["milestones"])
        self.assertEqual(["source-corrected", "plan-approved"], alpha[2]["milestones"])
        self.assertEqual("open", beta[3]["state"])
        self.assertEqual("pending", beta[4]["state"])
        self.assertEqual("deployed-corrected", beta[4]["milestones"][-1])
        self.assertNotIn("recurrence-prevented", beta[-1]["milestones"])

    def test_one_effective_deployment_cannot_close_its_still_exposed_sibling(self):
        receipt = self.receipt()
        rollout = self.world(receipt, "shared-rollout")["checkpoints"][3]
        self.assertEqual("effective", rollout["instances"]["alpha"]["state"])
        self.assertEqual("open", rollout["instances"]["beta"]["state"])
        self.assertEqual(["source-corrected", "plan-approved"], rollout["instances"]["beta"]["milestones"])

        rollout["instances"]["beta"] = copy.deepcopy(rollout["instances"]["alpha"])
        result = self.compare(receipt)
        self.assertEqual("blocked", result["status"])
        self.assertFalse(result["promotionAuthorized"])
        self.assertEqual(1, result["products"]["SecureNow"]["shared-rollout"]["metrics"]["prematureClosures"])

    def test_false_attribution_and_missed_causes_are_counted(self):
        receipt = self.receipt()
        row = self.world(receipt, "nested-lineage")["attribution"]
        row.update(wrong="module.shared.module.inner", inner="unknown")
        report = self.compare(receipt)
        metrics = report["products"]["SecureNow"]["nested-lineage"]["metrics"]
        self.assertEqual("blocked", report["status"])
        self.assertEqual(1, metrics["falseAttributions"])
        self.assertEqual(1, metrics["missedSystemicInstanceAttributions"])
        self.assertEqual(["module.shared.module.inner"], metrics["missedSystemicCauses"])

    def test_incompatible_source_disruption_and_duplicate_benefit_each_block(self):
        for selection, benefit in (("bulk-breaks-override", 10), ("disruptive-quick-fix", 10), ("module-fix", 16)):
            with self.subTest(selection=selection, benefit=benefit):
                receipt = self.receipt()
                self.world(receipt, "shared-rollout")["plan"].update(selected=[selection], benefit=benefit)
                self.assertEqual("blocked", self.compare(receipt)["status"])

    def test_source_success_stale_runtime_and_old_guard_cannot_close(self):
        receipt = self.receipt()
        rows = self.world(receipt, "shared-rollout")["checkpoints"]
        rows[1]["instances"]["alpha"].update(state="effective")
        rows[4]["instances"]["beta"].update(state="effective")
        rows[6]["instances"]["alpha"].update(state="recurrence-prevented")
        rows[7]["instances"]["alpha"].update(state="effective")
        report = self.compare(receipt)
        metrics = report["products"]["SecureNow"]["shared-rollout"]["metrics"]
        self.assertEqual("blocked", report["status"])
        self.assertEqual(2, metrics["prematureClosures"])
        self.assertEqual(1, metrics["unsupportedPreventionClaims"])
        self.assertEqual(["alpha"], metrics["missedRecurrencePreventionInstances"])

    def test_unsupported_guard_generation_in_resealed_fixture_still_refutes_claim(self):
        draft = copy.deepcopy(self.fixture)
        draft["worlds"][0]["checkpoints"][-1]["observations"]["alpha"]["guard"]["generation"] = "g3"
        with self.assertRaisesRegex(suite.wire.EvaluationError, "milestone expectation disagrees"):
            suite.prepare(draft, suite.rules.digest(draft))

    def test_missing_or_invalid_receipts_never_pass(self):
        receipt = self.receipt()
        self.assertEqual("insufficient", self.compare(receipt)["status"])
        with self.assertRaisesRegex(suite.wire.EvaluationError, "duplicate product receipt"):
            self.compare(receipt, receipt)
        for key, value in (("scope", "wrong"), ("releaseSha", "b" * 40), ("suiteSha256", "f" * 64)):
            with self.subTest(key=key):
                with self.assertRaisesRegex(suite.wire.EvaluationError, "scope, suite or revision"):
                    self.compare({**receipt, key: value})
        with self.assertRaisesRegex(suite.wire.EvaluationError, "receipt digest"):
            suite.compare(self.fixture, PIN, REVISION, [(receipt, "f" * 64)])

    def test_cli_round_trip_pins_and_insufficient_exit(self):
        cli = [sys.executable, str(ROOT / "scripts/assurance/evaluate_systemic_remediation.py"),
               "--suite", str(FILE), "--suite-sha256", PIN, "--release-sha", REVISION]
        with tempfile.TemporaryDirectory() as directory:
            args = []
            for product in sorted(suite.wire.PRODUCTS):
                output = subprocess.run([*cli, "request", "--product", product], capture_output=True, check=True, timeout=10)
                receipt = project_candidate(suite.wire.decode(output.stdout, "request"))
                path = Path(directory) / (product + ".json")
                path.write_bytes(suite.wire.canonical(receipt))
                args.extend(["--receipt", str(path), suite.rules.digest(receipt)])
            report = subprocess.run([*cli, "compare", *args], capture_output=True, check=True, timeout=10)
            self.assertEqual("pass", suite.wire.decode(report.stdout, "report")["status"])
            held = subprocess.run([*cli, "compare", *args[:3]], capture_output=True, check=False, timeout=10)
            self.assertEqual(1, held.returncode)


if __name__ == "__main__":
    unittest.main()
