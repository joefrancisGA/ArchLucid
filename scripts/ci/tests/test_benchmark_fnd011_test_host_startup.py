import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from benchmark_fnd011_test_host_startup import passed_cases


class BenchmarkTrxTests(unittest.TestCase):
    def validate(self, outcome, classes=("Controller",)):
        document = f"""<TestRun xmlns="urn:trx"><TestDefinitions>
        <UnitTest id="test"><TestMethod className="Sample.Controller" /></UnitTest>
        </TestDefinitions><Results><UnitTestResult testId="test"
        testName="one" outcome="{outcome}" /></Results></TestRun>"""
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "results.trx"
            path.write_text(document)
            return passed_cases(path, classes)

    def test_retains_exact_case_identity(self):
        self.assertEqual(self.validate("Passed"), {("Controller", "one"): 1})

    def test_skip_cannot_establish_parity(self):
        with self.assertRaisesRegex(ValueError, "skipped"):
            self.validate("NotExecuted")

    def test_missing_class_cannot_establish_parity(self):
        with self.assertRaisesRegex(ValueError, "missing classes"):
            self.validate("Passed", ("Controller", "Sql"))
