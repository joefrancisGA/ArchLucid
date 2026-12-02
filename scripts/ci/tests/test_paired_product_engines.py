"""Check retained FND-078 pilot evidence against independent worked expectations."""

from pathlib import Path
import shutil
import sys
from tempfile import TemporaryDirectory
from unittest import TestCase

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import paired_engine_evaluation as pair  # noqa: E402
import run_paired_product_engines as pilot  # noqa: E402


class PairedProductEvidenceTests(TestCase):
    def evidence(self, product):
        _, reconstructed = pilot.read_evidence(product, pilot.CASES / "evidence" / product.lower())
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

    def followup(self, product, name):
        build, report = pilot.read_evidence(product, pilot.CASES / "evidence" / name, followup=True)
        self.assertTrue(build["reverseExecutionIdentical"])
        self.assertFalse(report["truthAdjudicated"])
        self.assertEqual(report["status"], "compared")
        return report

    def test_archlucid_real_change_no_longer_infers_presence_from_an_unstored_status(self):
        report = self.followup("ArchLucid", "archlucid-control-status")
        partitions = {p["scopeKey"]: p for p in report["partitions"]}
        declared, = partitions["declared-control"]["outcomes"]
        self.assertEqual(declared["classification"], "agreed")
        self.assertEqual(declared["candidate"][0]["semantics"]["severity"], "Error")
        changed, = partitions["unstored-status"]["outcomes"]
        self.assertEqual(changed["classification"], "changed")
        self.assertEqual(changed["identity"], "demo-encryption")
        baseline, = changed["baseline"]
        candidate, = changed["candidate"]
        self.assertEqual(baseline["semantics"]["impact"], "Security control is present.")
        self.assertEqual(candidate["semantics"]["status"], "Control status was not stored.")
        self.assertEqual(candidate["semantics"]["impact"], "Control status was not stored.")
        self.assertEqual(candidate["semantics"]["severity"], "Info")
        self.assertEqual(candidate["semantics"]["relatedNodeIds"], ["control-node", "database-node"])

    def test_securenow_shared_cut_ranks_first_without_counting_synthetic_internet(self):
        report = self.followup("SecureNow", "securenow-cut-points")
        partition, = report["partitions"]
        rows = {r["identity"]: r for r in partition["outcomes"]}
        self.assertEqual(len(rows), 10)
        self.assertEqual({row["classification"] for row in rows.values()}, {"agreed"})
        self.assertNotIn("node:internet://fixture", rows)
        shared, = rows["node:identity:synthetic-worker"]["candidate"]
        self.assertEqual(shared["semantics"]["rankedPosition"], 1)
        self.assertEqual(shared["semantics"]["costClass"], "RoleAssignment")
        self.assertEqual(shared["semantics"]["leverage"], 2.25)
        self.assertEqual(shared["semantics"]["collapsedPaths"],
                         [f"00000000-0000-0000-0000-00000000000{i}" for i in range(1, 4)])
        for i in range(1, 4):
            disjoint, = rows[f"node:/fixture/publicIPAddresses/ip-{i}"]["candidate"]
            self.assertEqual(disjoint["semantics"]["leverage"], 1)
            self.assertEqual(len(disjoint["semantics"]["collapsedPaths"]), 1)

    def test_cross_build_check_verifies_each_digest_then_compares_sources_and_behavior(self):
        reference = pilot.CASES / "evidence" / "archlucid"
        folder = Path(self.enterContext(TemporaryDirectory())) / "other-build"
        shutil.copytree(reference, folder)
        build_info = pair.read(folder / "build.json")
        build_info["binarySha256"]["candidate"] = "f" * 64
        pilot.save(folder / "build.json", build_info)
        with self.assertRaisesRegex(pair.EvaluationError, "build or engine pin"):
            pilot.verify_reproduction("ArchLucid", reference, folder)

        plan = pair.read(folder / "plan.json")
        plan["candidate"]["adapterSha256"] = pair.sha(pilot.LAUNCHER.format(pin="f" * 64).encode())
        candidate = pair.read(folder / "receipts" / "candidate.json")
        candidate["engine"] = plan["candidate"]
        baseline = pair.read(folder / "receipts" / "baseline.json")
        fixture = pair.read(pilot.CASES / "archlucid.json")
        adapter_pins = {role: plan[role]["adapterSha256"] for role in pair.ROLES}
        pilot.save(folder / "plan.json", plan)
        pilot.save(folder / "receipts" / "candidate.json", candidate)
        pilot.save(folder / "report.json", pair.compare(
            fixture, plan, baseline, candidate, loaded_adapter_hashes=adapter_pins,
        ))
        pilot.verify_reproduction("ArchLucid", reference, folder)

        candidate["findings"][0]["semantics"]["severity"] = "Info"
        pilot.save(folder / "receipts" / "candidate.json", candidate)
        pilot.save(folder / "report.json", pair.compare(
            fixture, plan, baseline, candidate, loaded_adapter_hashes=adapter_pins,
        ))
        with self.assertRaisesRegex(pair.EvaluationError, "changed source, findings, or coverage"):
            pilot.verify_reproduction("ArchLucid", reference, folder)
