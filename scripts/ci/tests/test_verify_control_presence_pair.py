"""Replay actual pinned observations against separately authored synthetic evidence."""

from copy import deepcopy
from pathlib import Path
import subprocess
import sys
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
import verify_control_presence_pair as control  # noqa: E402


class ControlPresenceReplayTests(unittest.TestCase):
    def baseline(self, result):
        rows = {row["side"]: row for row in result["verification"]["results"]}
        self.assertEqual(set(rows), {"baseline", "candidate"})
        self.assertEqual(rows["candidate"]["verdict"], "not_testable")
        self.assertEqual(rows["candidate"]["reason"], "unsupported_assertion_projection")
        self.assertNotIn("asserted", rows["candidate"]["observation"]["semantics"])
        self.assertEqual(rows["candidate"]["attempts"], [])
        self.assertEqual(rows["baseline"]["scopeKey"], "unstored-status")
        return rows["baseline"]

    def test_archived_baseline_presence_claim_is_refuted_without_projecting_candidate_absence(self):
        args = control.archived_inputs()
        originals = deepcopy(args)
        package = control.verify_pair(*args)
        self.assertEqual(args, originals)
        self.assertEqual(package["upstreamPins"], args[-1])
        row = self.baseline(package)
        self.assertEqual(row["verdict"], "refuted")
        self.assertTrue(row["observation"]["semantics"]["asserted"])
        self.assertIs(row["attempts"][0]["observed"], False)
        self.assertEqual(row["attempts"][0]["source"]["revision"], args[-1]["inventorySha256"])
        self.assertEqual(package["verification"]["budget"]["workUsed"], 1)

    def with_inventory(self, alter):
        args = list(control.archived_inputs())
        alter(args[-2])
        args[-1]["inventorySha256"] = control.digest(args[-2])
        return control.verify_pair(*args)

    def test_explicit_presence_supports_the_exact_claim(self):
        def present(inventory):
            inventory["observations"][0].update(
                present=True,
                reference="synthetic-inventory:database-node/demo-encryption/explicitly-present",
            )

        row = self.baseline(self.with_inventory(present))
        self.assertEqual(row["verdict"], "supported")
        self.assertIs(row["attempts"][0]["observed"], True)

    def test_missing_partial_foreign_or_ambiguous_inventory_is_not_proof(self):
        def duplicate(inventory):
            inventory["observations"].append({**inventory["observations"][0], "present": True})

        cases = {
            "missing": (lambda i: i.update(observations=[]), "evidence_missing"),
            "partial": (lambda i: i.update(coverage="partial"), "evidence_incomplete"),
            "stale": (lambda i: i.update(coverage="stale"), "evidence_incomplete"),
            "foreign-product": (lambda i: i.update(product="SecureNow"), "evidence_missing"),
            "foreign-case": (lambda i: i.update(caseId="other-case"), "evidence_missing"),
            "foreign-scope": (lambda i: i.update(scopeKey="declared-control"), "evidence_missing"),
            "foreign-resource": (lambda i: i["observations"][0].update(resourceId="other"), "evidence_missing"),
            "foreign-control": (lambda i: i["observations"][0].update(controlId="other"), "evidence_missing"),
            "untyped": (lambda i: i["observations"][0].update(present=0), "evidence_missing"),
            "unreferenced": (lambda i: i["observations"][0].update(reference=""), "evidence_missing"),
            "oversized": (lambda i: i.update(observations=[{}] * 65), "evidence_missing"),
            "malformed-coverage": (lambda i: i.update(coverage=[]), "evidence_missing"),
            "contradictory": (duplicate, "evidence_missing"),
        }
        for name, (alter, reason) in cases.items():
            with self.subTest(name=name):
                package = self.with_inventory(alter)
                row = self.baseline(package)
                self.assertEqual((row["verdict"], row["reason"]), ("inconclusive", reason))
                self.assertNotIn("observed", row["attempts"][0])
                self.assertEqual(package["verification"]["budget"]["workUsed"], 0)

    def test_archived_pins_reject_comparison_receipt_and_witness_tampering(self):
        for document in (0, 1, 2, 3, 4, 5):
            with self.subTest(document=document):
                args = list(control.archived_inputs())
                args[document]["unexpected"] = "unapproved"
                with self.assertRaisesRegex(control.verifier.InputError, "pin differs"):
                    control.verify_pair(*args)

    def test_repinning_edited_comparison_does_not_bypass_canonical_replay(self):
        args = list(control.archived_inputs())
        args[4]["partitions"][1]["outcomes"][0]["classification"] = "agreed"
        args[6]["comparisonSha256"] = control.digest(args[4])
        with self.assertRaisesRegex(control.verifier.InputError, "comparison does not match"):
            control.verify_pair(*args)

    def test_cli_emits_reproducible_replay_package(self):
        command = [sys.executable, str(control.ROOT / "verify_control_presence_pair.py")]
        result = subprocess.run(command, check=True, capture_output=True, timeout=10)
        expected = control.verify_pair(*control.archived_inputs())
        self.assertEqual(result.stdout, control.paired.canonical(expected) + b"\n")
