"""Offline positive and negative controls for projected staging evidence."""
import copy
import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

SCRIPT = Path(__file__).resolve().parents[2] / "assurance/check_fnd083_staging_observation.py"
SPEC = importlib.util.spec_from_file_location("fnd083", SCRIPT)
CHECK = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(CHECK)


def pin(value):
    return hashlib.sha256(value.encode()).hexdigest()


def packet(observe):
    result = dict(format="fnd083-staging-v1", scope=pin("synthetic"), api_image=pin("api"), worker_image=pin("worker"),
                  cohort=pin("fixtures"), observe=observe, enforce=False, cases={})
    for name, disposition in CHECK.CASES.items():
        complete = disposition == "completed"
        # Values are intentionally different on fresh runs. Within redelivery they are identical.
        saved = {"synthetic-stage": dict(version=pin(str(observe)), reference=pin(name), attempts=1, fence=1)}
        result["cases"][name] = dict(execution=pin(f"{name}:{observe}"), fixture=pin(name), disposition=disposition,
                                    receipt="legacy" if complete else "none",
                                    publication=["sealed"] if complete else [], before=saved, after=copy.deepcopy(saved),
                                    redelivered_stage="synthetic-stage", diagnostic_error=False,
                                    decisions=[dict(stage="synthetic-stage", mode="shadow", decision="reuse",
                                                    legacy_reuse=True, redelivery=True)] if observe else [])
    return result


class StagingObservationTests(unittest.TestCase):
    def setUp(self):
        self.off, self.on = packet(False), packet(True)
        self.full = self.on["cases"]["securenow-full"]

    def reject(self, reason):
        with self.assertRaisesRegex(CHECK.EvidenceError, f"^{reason}$"):
            CHECK.compare(self.off, self.on)

    def test_accepts_distinct_runs_with_unchanged_scoped_redelivery(self):
        self.assertEqual(CHECK.compare(self.off, self.on)["compared_cases"], 4)

    def test_rejects_enforcement_or_wrong_images(self):
        self.on["enforce"] = True
        self.reject("not_observation_only")
        self.on["enforce"], self.on["worker_image"] = False, pin("other")
        self.reject("cohort_pin_mismatch")

    def test_rejects_missing_case_and_reused_execution(self):
        saved = self.on["cases"].pop("authority")
        self.reject("missing_or_unexpected_case")
        self.on["cases"]["authority"] = saved
        saved["execution"] = self.off["cases"]["authority"]["execution"]
        self.reject("reused_execution")

    def test_rejects_rewrite_of_each_checkpoint_witness(self):
        for key, replacement in (("version", pin("new")), ("reference", pin("other")),
                                 ("attempts", 2), ("fence", 2)):
            with self.subTest(key=key):
                self.full["after"] = copy.deepcopy(self.full["before"])
                self.full["after"]["synthetic-stage"][key] = replacement
                self.reject("checkpoint_changed_on_redelivery")

    def test_rejects_incomplete_publication_and_changed_successful_behavior(self):
        partial = self.on["cases"]["securenow-partial-identity"]
        partial["publication"] = ["sealed"]
        self.reject("incomplete_published")
        partial["publication"], self.full["publication"] = [], ["other"]
        self.reject("behavior_mismatch")

    def test_rejects_missing_reuse_or_diagnostic_failure(self):
        self.full["decisions"][0]["legacy_reuse"] = False
        self.reject("redelivery_reuse_disagrees")
        self.full["decisions"] = []
        self.reject("missing_shadow_reuse_observation")
        self.full["diagnostic_error"] = True
        self.reject("diagnostic_error")

    def test_rejects_duplicate_keys_in_input(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "packet.json"
            path.write_text('{"format":"one","format":"two"}')
            with self.assertRaisesRegex(CHECK.EvidenceError, "duplicate_evidence_key"):
                CHECK.load_packet(path)
            path.write_text(json.dumps(self.off))
            self.assertEqual(CHECK.load_packet(path), self.off)
