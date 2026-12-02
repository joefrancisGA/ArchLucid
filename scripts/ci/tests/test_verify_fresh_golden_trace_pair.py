import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest


path = Path(__file__).resolve().parents[2] / "assurance/verify_fresh_golden_trace_pair.py"
spec = importlib.util.spec_from_file_location("verify_fresh_golden_trace_pair", path)
check = importlib.util.module_from_spec(spec)
spec.loader.exec_module(check)


class FreshTracePairTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.folder = Path(self.temp.name)
        dims = dict(findingType="check", engineType="engine", category="Security", severity=1,
                    enforcementTier=2, classification=1, policyRuleId=None)
        projection = dict(ruleSetId="id", ruleSetVersion="1", ruleSetHash="stable", applied=["rule"],
                          accepted=[dims], required=[], allowed=[], preferred=[], rejected=[], warnings=[])
        self.report = dict(caseId="gc-001", purpose="current-build-only", historicalDecisionEquivalence="not_established",
                           matches=True, firstDecisions=projection, secondDecisions=dict(projection))
        self.exports = {}
        for index, (suffix, name) in enumerate((("a", "first"), ("b", "second")), 1):
            run = f"00000000-0000-0000-0000-{index:012d}"
            snapshot = f"00000000-0000-0000-0000-{index + 100:012d}"
            finding = f"finding-{index}"
            self.report[name + "Scope"] = dict(runId=run, findingsSnapshotId=snapshot, findingReferences=[dict(findingId=finding, dimensions=dims)])
            self.exports[suffix] = [dict(kind=1, ruleAudit=dict(
                runId=run, findingsSnapshotId=snapshot, ruleSetId="id", ruleSetVersion="1",
                ruleSetHash="stable", appliedRuleIds=["rule"], acceptedFindingIds=[finding],
                requiredFindingIds=[], allowedFindingIds=[], preferredFindingIds=[], rejectedFindingIds=[], warnings=[]))]
            self.write_trace(suffix)
        self.write()

    def write_trace(self, suffix):
        raw = json.dumps(self.exports[suffix]).encode()
        (self.folder / f"gc-001-fresh-{suffix}.json").write_bytes(raw)
        key = "firstSha256" if suffix == "a" else "secondSha256"
        self.report[key] = hashlib.sha256(raw).hexdigest().upper()

    def write(self):
        (self.folder / "gc-001-fresh-comparison.json").write_text(json.dumps(self.report), encoding="utf-8")

    def test_accepts_distinct_hash_bound_traces(self):
        check.verify(self.folder)

    def test_rejects_trace_substitution(self):
        (self.folder / "gc-001-fresh-b.json").write_bytes(b'[{"runId":"replacement"}]')
        with self.assertRaisesRegex(ValueError, "recorded hash"):
            check.verify(self.folder)

    def test_rejects_mismatch_even_if_match_flag_is_true(self):
        self.report["secondDecisions"]["required"] = ["unexpected"]
        self.write()
        with self.assertRaisesRegex(ValueError, "do not match"):
            check.verify(self.folder)

    def test_rejects_a_claim_about_historical_equivalence(self):
        self.report["historicalDecisionEquivalence"] = "equivalent"
        self.write()
        with self.assertRaisesRegex(ValueError, "not the fresh"):
            check.verify(self.folder)

    def test_rejects_a_missing_decision_bucket(self):
        del self.report["secondDecisions"]["warnings"]
        self.write()
        with self.assertRaisesRegex(ValueError, "incomplete"):
            check.verify(self.folder)

    def test_rejects_missing_audit_even_with_matching_hash(self):
        self.exports["a"] = [{"runId": "not-an-audit"}]
        self.write_trace("a")
        self.write()
        with self.assertRaisesRegex(ValueError, "exactly one Authority"):
            check.verify(self.folder)

    def test_rejects_conflicting_decisions_even_with_matching_hash(self):
        self.exports["b"][0]["ruleAudit"]["acceptedFindingIds"] = []
        self.write_trace("b")
        self.write()
        with self.assertRaisesRegex(ValueError, "second export does not match"):
            check.verify(self.folder)

    def test_rejects_a_finding_reference_from_the_other_run(self):
        self.exports["b"][0]["ruleAudit"]["acceptedFindingIds"] = ["finding-1"]
        self.write_trace("b")
        self.write()
        with self.assertRaisesRegex(ValueError, "unmapped finding"):
            check.verify(self.folder)

    def test_rejects_two_authority_audits(self):
        self.exports["a"].append(self.exports["b"][0])
        self.write_trace("a")
        self.write()
        with self.assertRaisesRegex(ValueError, "exactly one Authority"):
            check.verify(self.folder)

    def test_rejects_duplicate_json_fields_even_with_recorded_hash(self):
        raw = json.dumps(self.exports["a"]).replace('"ruleAudit": {', '"ruleAudit": {}, "ruleAudit": {').encode()
        (self.folder / "gc-001-fresh-a.json").write_bytes(raw)
        self.report["firstSha256"] = hashlib.sha256(raw).hexdigest().upper()
        self.write()
        with self.assertRaisesRegex(ValueError, "duplicate JSON field"):
            check.verify(self.folder)

    def test_rejects_two_exports_from_the_same_run(self):
        run = self.report["firstScope"]["runId"]
        self.report["secondScope"]["runId"] = "{" + run + "}"
        self.exports["b"][0]["ruleAudit"]["runId"] = run
        self.write_trace("b")
        self.write()
        with self.assertRaisesRegex(ValueError, "distinct runs"):
            check.verify(self.folder)
