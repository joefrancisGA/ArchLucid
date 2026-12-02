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
        a, b = b'[{"runId":"a"}]', b'[{"runId":"b"}]'
        (self.folder / "gc-001-fresh-a.json").write_bytes(a)
        (self.folder / "gc-001-fresh-b.json").write_bytes(b)
        projection = dict(ruleSetHash="stable", applied=["rule"], accepted=[], required=[], allowed=[],
                          preferred=[], rejected=[], warnings=[])
        self.report = dict(caseId="gc-001", purpose="current-build-only", historicalDecisionEquivalence="not_established",
                           matches=True, firstSha256=hashlib.sha256(a).hexdigest().upper(),
                           secondSha256=hashlib.sha256(b).hexdigest().upper(), firstDecisions=projection,
                           secondDecisions=dict(projection))
        self.write()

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
