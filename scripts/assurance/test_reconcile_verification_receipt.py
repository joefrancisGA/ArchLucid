import hashlib
from pathlib import Path
import tempfile
import unittest
from xml.sax.saxutils import quoteattr

from reconcile_verification_receipt import read_checked_artifact, reconcile, trx_outcomes

REVIEW = "1" * 40
CHECK = "Fixture.PortfolioTests.Selected_option_is_eligible"
PLAN = {"revision": REVIEW, "consumers": [{"consumer": "advisory planner", "check": CHECK, "required_level": "component"}]}


def trx(outcome="Passed", total="1", passed="1", display=CHECK):
    return f"""<TestRun><TestDefinitions>
        <UnitTest id="case"><TestMethod className="Fixture.PortfolioTests" name="Selected_option_is_eligible"/></UnitTest>
        </TestDefinitions><Results><UnitTestResult testId="case" testName={quoteattr(display)} outcome="{outcome}"/></Results>
        <ResultSummary outcome="Completed"><Counters total="{total}" passed="{passed}"/></ResultSummary>
        </TestRun>""".encode()


def artifact(raw, **changes):
    return {"path": "scoped.trx", "sha256": hashlib.sha256(raw).hexdigest(),
            "revision": REVIEW, "command": "dotnet vstest focused.dll", "level": "component", "attempt": 1} | changes


class VerificationReceiptTests(unittest.TestCase):
    def test_only_the_named_clean_pass_counts_for_the_declared_consumer(self):
        raw = trx()
        evidence = artifact(raw)
        receipt = reconcile(PLAN, [evidence], lambda *_: raw)
        self.assertEqual("verified", receipt["status"])
        self.assertEqual("Passed", receipt["consumers"][0]["observations"][0]["outcome"])

        different = trx(display=CHECK + '(mode: "different")')
        receipt = reconcile(PLAN, [artifact(different)], lambda *_: different)
        self.assertEqual("not-run-at-revision", receipt["consumers"][0]["status"])

    def test_wrong_revision_fixture_only_retry_and_skip_are_all_incomplete(self):
        cases = [
            (trx(), {"revision": "2" * 40}, "not-run-at-revision"),
            (trx(), {"level": "fixture"}, "insufficient-integration"),
            (trx(), {"attempt": 2}, "retried-or-ambiguous"),
            (trx("NotExecuted", passed="0"), {}, "skipped-or-nonpassing"),
        ]
        for raw, overrides, expected in cases:
            with self.subTest(expected=expected):
                evidence = {**artifact(raw), **overrides}
                receipt = reconcile(PLAN, [evidence], lambda *_: raw)
                self.assertEqual("incomplete", receipt["status"])
                self.assertEqual(expected, receipt["consumers"][0]["status"])

    def test_mounted_integration_must_be_pinned_and_cannot_be_inferred_from_trx(self):
        raw = trx()
        plan = {**PLAN, "consumers": [{**PLAN["consumers"][0], "required_level": "mounted"}]}
        self.assertEqual("incomplete", reconcile(plan, [artifact(raw)], lambda *_: raw)["status"])
        with self.assertRaisesRegex(ValueError, "integrated revision"):
            reconcile(plan, [{**artifact(raw), "level": "mounted"}], lambda *_: raw)

    def test_pr_head_cannot_credit_the_merge_even_for_a_mounted_pass(self):
        head, merge = "2" * 40, "3" * 40
        plan = {"revision": merge, "consumers": [{**PLAN["consumers"][0], "required_level": "mounted"}]}
        raw = trx()
        pr = artifact(raw, revision=head, level="mounted", integrated_revision=head)
        receipt = reconcile(plan, [pr], lambda *_: raw)
        row = receipt["consumers"][0]
        self.assertEqual("incomplete", receipt["status"])
        self.assertEqual("not-run-at-revision", row["status"])
        self.assertEqual([], row["observations"])
        self.assertEqual([head], row["other_tested_revisions"])
        with self.assertRaisesRegex(ValueError, "integrated revision"):
            reconcile(plan, [{**pr, "integrated_revision": merge}], lambda *_: raw)

        merged_raw = raw.replace(b"<TestRun>", b"<TestRun id='after-merge'>")
        merged = artifact(merged_raw, revision=merge, level="mounted", integrated_revision=merge)
        receipt = reconcile(plan, [pr, merged], lambda path, digest: (
            merged_raw if digest == merged["sha256"] else raw))
        self.assertEqual("verified", receipt["status"])
        self.assertEqual([merge], [entry["revision"] for entry in receipt["consumers"][0]["observations"]])
        self.assertEqual([head], receipt["consumers"][0]["other_tested_revisions"])

    def test_tampered_artifacts_and_inconsistent_counters_are_rejected(self):
        with self.assertRaisesRegex(ValueError, "counters"):
            trx_outcomes(trx(total="2"))
        with self.assertRaisesRegex(ValueError, "identity"):
            trx_outcomes(trx(display="unrelated"))
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "scoped.trx"
            path.write_bytes(trx())
            original = hashlib.sha256(path.read_bytes()).hexdigest()
            self.assertTrue(read_checked_artifact(path, original))
            path.write_bytes(trx(outcome="Failed"))
            with self.assertRaisesRegex(ValueError, "digest"):
                read_checked_artifact(path, original)
