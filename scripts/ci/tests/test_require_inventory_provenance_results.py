import importlib.util
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET


path = Path(__file__).resolve().parents[1] / "require_inventory_provenance_results.py"
spec = importlib.util.spec_from_file_location("inventory_provenance_results", path)
gate = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gate)


class InventoryProvenanceResultsTests(unittest.TestCase):
    def trx(self, lane, cases):
        root = ET.Element("{trx}TestRun")
        for case, outcome in cases:
            name = gate.ASSESSMENT if case == "sealed-assessment" else f'{gate.METHODS[lane]}(family: "{case}")'
            ET.SubElement(root, "{trx}UnitTestResult", testName=f"ArchLucid.Tests.{name}", outcome=outcome)
        return root

    def passing(self):
        return [(family, "Passed") for family in sorted(gate.FAMILIES)]

    def test_all_sql_families_and_sealed_assessment_are_required(self):
        candidates = self.passing()
        with self.assertRaisesRegex(ValueError, "sealed-assessment"):
            gate.require_results(self.trx("sql", candidates), "sql")
        candidates.append(("sealed-assessment", "Passed"))
        self.assertEqual(gate.require_results(self.trx("sql", candidates), "sql"),
                         ["network", "sealed-assessment", "shared-key", "tls"])

    def test_download_accepts_the_three_families_alongside_other_package_tests(self):
        root = self.trx("download", self.passing())
        ET.SubElement(root, "{trx}UnitTestResult", testName="Other.AuditEvidencePackageTest", outcome="Passed")
        self.assertEqual(gate.require_results(root, "download"), sorted(gate.FAMILIES))

    def test_duplicate_family_cannot_stand_in_for_missing_family(self):
        network, shared_key, _ = self.passing()
        with self.assertRaisesRegex(ValueError, "exactly one"):
            gate.require_results(self.trx("sql", [network, network, shared_key, ("sealed-assessment", "Passed")]), "sql")

    def test_skipped_or_failed_assessment_cannot_satisfy_sql_gate(self):
        for status in ("NotExecuted", "Failed"):
            with self.subTest(status=status), self.assertRaisesRegex(ValueError, "sealed-assessment"):
                gate.require_results(self.trx("sql", [*self.passing(), ("sealed-assessment", status)]), "sql")

    def test_download_case_with_typo_or_failed_result_is_not_a_pass(self):
        for case in (("TLS", "Passed"), ("tls", "NotExecuted"), ("tls", "Failed")):
            with self.subTest(case=case), self.assertRaises(ValueError):
                gate.require_results(self.trx("download", [*self.passing()[:2], case]), "download")
