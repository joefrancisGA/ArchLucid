"""Negative controls for the exact-case product regression replay."""

from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from unittest import TestCase
from unittest.mock import patch
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))
import regression_evidence_gate as gate  # noqa: E402
import regression_product_replay as product  # noqa: E402

EXPECTED = 'Assert.Equal() Failure: Collections differ\n  ↓ (pos 0)\nExpected: ["alpha"]\nActual:   []'


def result(path, *, outcome="Passed", executed="1", identity=product.TEST_IDENTITY, method=None,
           message=None, errors="0", count="1"):
    root = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
    summary = ET.SubElement(root, "ResultSummary")
    ET.SubElement(summary, "Counters", total=count, executed=executed, error=errors,
                  passed=str(int(outcome == "Passed")), failed=str(int(outcome == "Failed")))
    if count != "0":
        reached = ET.SubElement(ET.SubElement(root, "Results"), "UnitTestResult",
                                testId="1", testName=identity, outcome=outcome)
        if message is not None:
            ET.SubElement(ET.SubElement(ET.SubElement(reached, "Output"), "ErrorInfo"), "Message").text = message
        definition = ET.SubElement(ET.SubElement(root, "TestDefinitions"), "UnitTest", id="1")
        name, member = (method or product.TEST_METHOD).rsplit(".", 1)
        ET.SubElement(definition, "TestMethod", className=name, name=member)
    ET.ElementTree(root).write(path, encoding="utf-8")


class ProductReplayTests(TestCase):
    def setUp(self):
        self.directory = Path(self.enterContext(TemporaryDirectory()))
        self.trx = self.directory / "case.trx"

    def test_red_is_the_original_one_hop_assertion_and_green_is_an_executed_pass(self):
        result(self.trx, outcome="Failed", message=EXPECTED)
        red = product.observe_trx(self.trx, 1, product.BASELINE)
        self.assertEqual(red["failureReason"], product.FAILURE)
        self.assertEqual(red["executedCount"], 1)
        result(self.trx)
        green = product.observe_trx(self.trx, 0, product.CORRECTED)
        self.assertEqual(green["outcome"], "passed")
        self.assertEqual(red["testIdentity"], green["testIdentity"])
        self.assertEqual(red["fixtureRevision"], green["fixtureRevision"])

    def test_build_failure_no_tests_and_skips_are_not_run(self):
        with self.assertRaisesRegex(ValueError, "not run: no TRX"):
            product.observe_trx(self.trx, 1, product.BASELINE)
        for options, code in (({"count": "0", "executed": "0"}, 0),
                              ({"outcome": "NotExecuted", "executed": "0"}, 0)):
            with self.subTest(options=options), self.assertRaisesRegex(ValueError, "not run: no test executed"):
                result(self.trx, **options)
                product.observe_trx(self.trx, code, product.BASELINE)

    def test_wrong_test_identity_in_either_part_is_uncheckable(self):
        for options in ({"identity": product.TEST_IDENTITY.replace("maxDepth: 1", "maxDepth: 2")},
                        {"method": product.TEST_METHOD + "_Other"}):
            with self.subTest(options=options), self.assertRaisesRegex(ValueError, "pinned theory case"):
                result(self.trx, **options)
                product.observe_trx(self.trx, 0, product.CORRECTED)

    def test_unrelated_failure_host_error_and_invalid_results_cannot_prove_the_defect(self):
        for options, exit_code in (
            ({"outcome": "Failed", "message": "System.InvalidOperationException: unrelated"}, 1),
            ({"outcome": "Failed", "message": EXPECTED.replace('["alpha"]', '["beta"]')}, 1),
            ({"outcome": "Failed", "message": EXPECTED}, 0),
            ({"outcome": "Failed", "message": EXPECTED, "errors": "1"}, 1),
            ({"count": "2"}, 0),
        ):
            with self.subTest(options=options, exit_code=exit_code), self.assertRaisesRegex(ValueError, "uncheckable"):
                result(self.trx, **options)
                product.observe_trx(self.trx, exit_code, product.BASELINE)
        self.trx.write_text("<truncated", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "uncheckable"):
            product.observe_trx(self.trx, 1, product.BASELINE)

    def test_green_on_the_baseline_is_not_a_verified_replay(self):
        result(self.trx)
        green = product.observe_trx(self.trx, 0, product.CORRECTED)
        with patch.object(gate, "exercise_product", return_value=green):
            with self.assertRaisesRegex(ValueError, "expected baseline failure and corrected pass"):
                gate.replay(self.directory, product.KEY, False)

    def test_isolated_project_uses_same_pinned_fixture_and_only_changes_production_source(self):
        inputs = {}
        workspaces = []
        sentinel = self.directory / "local-edit"
        sentinel.write_text("untouched", encoding="utf-8")

        def read(pin, path):
            return f"{pin}:{path}".encode()

        def run(args, *, cwd, **kwargs):
            self.assertFalse(cwd.is_relative_to(ROOT))
            self.assertFalse(cwd.is_relative_to(self.directory))
            self.assertIn(product.TEST_METHOD, args[args.index("--filter") + 1])
            workspaces.append(cwd)
            inputs[cwd] = {str(item.relative_to(cwd)): item.read_bytes() for item in cwd.rglob("*") if item.is_file()}
            destination = Path(args[args.index("--results-directory") + 1])
            destination.mkdir()
            result(destination / "case.trx")
            return subprocess.CompletedProcess(args, 0)

        with patch.object(product.subprocess, "run", side_effect=run):
            for pin in (product.BASELINE, product.CORRECTED):
                product.exercise(pin, read)
        old, new = workspaces
        self.assertNotEqual(old, new)
        self.assertFalse(old.exists())
        self.assertFalse(new.exists())
        self.assertEqual(sentinel.read_text(encoding="utf-8"), "untouched")
        self.assertEqual(inputs[old].keys(), inputs[new].keys())
        self.assertEqual([name for name, data in inputs[old].items() if data != inputs[new][name]], [product.PRODUCTION])
        self.assertEqual(inputs[old][product.PRODUCTION], read(product.BASELINE, product.PRODUCTION))
        self.assertEqual(inputs[new][product.PRODUCTION], read(product.CORRECTED, product.PRODUCTION))

    def test_manifest_cannot_write_outside_the_fixture(self):
        (self.directory / "ReachabilityReplay.csproj").touch()
        (self.directory / "sources.txt").write_text("../local-edit\n", encoding="utf-8")
        with patch.object(product, "FIXTURE", self.directory):
            with self.assertRaisesRegex(ValueError, "outside the fixture"):
                product.exercise(product.BASELINE, self.fail)
