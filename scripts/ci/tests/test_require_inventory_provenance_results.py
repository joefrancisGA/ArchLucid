import importlib.util
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET


path = Path(__file__).resolve().parents[1] / "require_inventory_provenance_results.py"
spec = importlib.util.spec_from_file_location("inventory_provenance_results", path)
gate = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gate)


class InventoryProvenanceResultsTests(unittest.TestCase):
    def result(self, lane, cases):
        root = ET.Element("{trx}TestRun")
        for family, outcome in cases:
            ET.SubElement(root, "{trx}UnitTestResult",
                          testName=f'ArchLucid.Tests.{gate.METHODS[lane]}(family: "{family}")', outcome=outcome)
        return root

    def passing(self):
        return [(family, "Passed") for family in sorted(gate.FAMILIES)]

    def test_requires_each_family_and_ignores_neighboring_tests(self):
        for lane in gate.METHODS:
            root = self.result(lane, self.passing())
            ET.SubElement(root, "{trx}UnitTestResult", testName="Other.Test", outcome="Passed")
            self.assertEqual(gate.require_results(root, lane), sorted(gate.FAMILIES))

    def test_duplicate_cannot_stand_in_for_missing_family(self):
        rows = self.passing()
        with self.assertRaisesRegex(ValueError, "exactly one"):
            gate.require_results(self.result("sql", [*rows[:2], rows[0]]), "sql")

    def test_skipped_or_failed_is_not_passing(self):
        for status in ["NotExecuted", "Failed"]:
            with self.subTest(status=status), self.assertRaisesRegex(ValueError, "exactly one"):
                gate.require_results(self.result("download", [*self.passing()[:2], ("tls", status)]), "download")

    def test_wrong_lane_and_unknown_family_cannot_satisfy_gate(self):
        with self.assertRaisesRegex(ValueError, "missing passing cases"):
            gate.require_results(self.result("sql", self.passing()), "download")
        with self.assertRaisesRegex(ValueError, "unexpected result"):
            gate.require_results(self.result("sql", [*self.passing(), ("other", "Passed")]), "sql")
