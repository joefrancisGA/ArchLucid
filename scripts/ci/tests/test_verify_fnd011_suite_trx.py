from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from xml.etree import ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verify_fnd011_suite_trx import GROUPS, PERSISTED_REQUIRED, reconcile


class SuiteReconciliationTests(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.paths = {group: Path(tmp.name) / f"{group}.trx" for group in GROUPS}
        for group, classes in GROUPS.items():
            self.write(group, classes)

    def write(self, group, classes, outcome="Passed", duplicate=False):
        root = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
        defs = ET.SubElement(root, "TestDefinitions")
        results = ET.SubElement(root, "Results")
        for number, name in enumerate(classes):
            test = ET.SubElement(defs, "UnitTest", id=str(number))
            method = next((key for cls, key in PERSISTED_REQUIRED if cls == name), "Proof")
            ET.SubElement(test, "TestMethod", className=name, name=method)
            attrs = {"testId": str(number), "testName": f"{name}.{method}", "outcome": outcome}
            ET.SubElement(results, "UnitTestResult", attrs)
            if duplicate:
                ET.SubElement(results, "UnitTestResult", attrs)
        summary = ET.SubElement(root, "ResultSummary", outcome="Completed")
        count = str(len(classes))
        ET.SubElement(summary, "Counters", total=count, executed=count, passed=count)
        ET.ElementTree(root).write(self.paths[group])

    def test_exact_group_and_class_coverage(self):
        self.assertEqual({"controller": 4, "two-tenant": 1, "persisted": 1, "enabled": 1}, reconcile(self.paths))

    def test_green_subset_does_not_satisfy_controller_group(self):
        self.write("controller", GROUPS["controller"][:-1])
        with self.assertRaisesRegex(ValueError, "missing selected classes"):
            reconcile(self.paths)

    def test_missing_group_empty_result_skipped_test_and_reused_file_are_not_evidence(self):
        with self.assertRaisesRegex(ValueError, "four"):
            reconcile({k: v for k, v in self.paths.items() if k != "enabled"})
        with self.assertRaisesRegex(ValueError, "distinct"):
            reconcile(self.paths | {"enabled": self.paths["persisted"]})
        self.write("enabled", ())
        with self.assertRaisesRegex(ValueError, "missing selected classes"):
            reconcile(self.paths)
        self.write("enabled", GROUPS["enabled"], outcome="NotExecuted")
        with self.assertRaisesRegex(ValueError, "did not pass"):
            reconcile(self.paths)

    def test_aborted_summary_cannot_turn_partial_work_green(self):
        path = self.paths["two-tenant"]
        path.write_text(path.read_text().replace("Completed", "Aborted"))
        with self.assertRaisesRegex(ValueError, "completion"):
            reconcile(self.paths)

    def test_unselected_or_repeated_results_are_rejected(self):
        self.write("enabled", GROUPS["persisted"])
        with self.assertRaisesRegex(ValueError, "unselected"):
            reconcile(self.paths)
        self.write("enabled", GROUPS["enabled"], duplicate=True)
        with self.assertRaisesRegex(ValueError, "duplicated"):
            reconcile(self.paths)

    def test_green_replacement_in_same_class_does_not_satisfy_required_case(self):
        path = self.paths["persisted"]
        method = next(iter(PERSISTED_REQUIRED))[1]
        path.write_text(path.read_text().replace(method, "SameClassButUnrelated"))
        with self.assertRaisesRegex(ValueError, "required named cases"):
            reconcile(self.paths)

    def test_discovered_but_unexecuted_required_case_is_incomplete(self):
        path = self.paths["persisted"]
        result = ET.parse(path)
        results = result.getroot().find("./{*}Results")
        results.clear()
        result.write(path)
        with self.assertRaisesRegex(ValueError, "discovered but not executed"):
            reconcile(self.paths)

    def test_persisted_skip_and_nonzero_skip_summary_are_incomplete(self):
        self.write("persisted", GROUPS["persisted"], outcome="NotExecuted")
        with self.assertRaisesRegex(ValueError, "did not pass"):
            reconcile(self.paths)
        self.write("persisted", GROUPS["persisted"])
        path = self.paths["persisted"]
        path.write_text(path.read_text().replace("<Counters ", '<Counters notExecuted="1" '))
        with self.assertRaisesRegex(ValueError, "skipped or inconclusive"):
            reconcile(self.paths)
