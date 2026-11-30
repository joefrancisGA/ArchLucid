"""Check retained FND-078 pilot evidence against independent worked expectations."""

from pathlib import Path
import sys
from unittest import TestCase

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import paired_engine_evaluation as pair  # noqa: E402
import run_paired_product_engines as pilot  # noqa: E402


class PairedProductEvidenceTests(TestCase):
    def evidence(self, product):
        name = product.lower()
        fixture = pair.read(pilot.CASES / (name + ".json"))
        folder = pilot.CASES / "evidence" / name
        build = pair.read(folder / "build.json")
        plan = pair.read(folder / "plan.json")
        report = pair.read(folder / "report.json")
        receipts = {role: pair.read(folder / "receipts" / (role + ".json")) for role in pair.ROLES}

        self.assertEqual(build["sdk"], pilot.SDK)
        self.assertTrue(build["reverseExecutionIdentical"])
        for role in pair.ROLES:
            self.assertEqual(plan[role]["revision"], pilot.REVISIONS[role])
            self.assertEqual(plan[role]["id"], pilot.ENGINES[product])
            hashed_launcher = pair.sha(pilot.LAUNCHER.format(pin=build["binarySha256"][role]).encode())
            self.assertEqual(hashed_launcher, plan[role]["adapterSha256"])
            self.assertTrue(report["runs"][role]["adapterDigestVerifiedByRunner"])
            report["runs"][role]["adapterDigestVerifiedByRunner"] = False
        reconstructed = pair.compare(fixture, plan, receipts["baseline"], receipts["candidate"])
        self.assertEqual(reconstructed, report)
        self.assertFalse(reconstructed["truthAdjudicated"])
        return reconstructed

    def test_archlucid_declared_gap_agrees_with_one_error_and_explicit_scope(self):
        report = self.evidence("ArchLucid")
        self.assertEqual(report["status"], "compared")
        partition, = report["partitions"]
        outcome, = partition["outcomes"]
        self.assertEqual(outcome["classification"], "agreed")
        self.assertEqual(outcome["identity"], "demo-encryption")
        finding = outcome["candidate"][0]
        self.assertEqual(finding["semantics"]["severity"], "Error")
        self.assertEqual(finding["semantics"]["status"], "missing")
        self.assertEqual(finding["semantics"]["relatedNodeIds"], ["control-node", "database-node"])

    def test_securenow_hop_limit_recovers_alpha_without_certifying_truncated_scope(self):
        report = self.evidence("SecureNow")
        self.assertEqual(report["status"], "hasIncomparables")
        complete, truncated = report["partitions"]
        self.assertEqual(complete["scopeKey"], "complete")
        outcome, = complete["outcomes"]
        self.assertEqual(outcome["classification"], "added")
        self.assertEqual(outcome["baseline"], [])
        self.assertEqual(outcome["candidate"][0]["semantics"]["terminal"], "alpha")
        self.assertEqual(outcome["candidate"][0]["semantics"]["hopCount"], 1)
        self.assertEqual(truncated["scopeKey"], "truncated")
        self.assertEqual(truncated["baselineCoverage"]["status"], "partial")
        self.assertEqual(truncated["candidateCoverage"]["status"], "partial")
        self.assertEqual({row["classification"] for row in truncated["outcomes"]}, {"incomparable"})
