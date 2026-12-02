"""Negative controls for the offline golden-cohort attribution."""

import base64
import copy
import importlib.util
import json
from pathlib import Path
import unittest


path = Path(__file__).resolve().parents[2] / "assurance/verify_december_golden_cohort_attribution.py"
spec = importlib.util.spec_from_file_location("december_attribution", path)
if spec is None or spec.loader is None:
    raise RuntimeError(f"Unable to load module spec/loader for december attribution from {path}")
probe = importlib.util.module_from_spec(spec)
spec.loader.exec_module(probe)


class DecemberAttributionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.lock = json.loads(probe.COHORT.read_bytes())
        cls.evidence = json.loads(probe.EVIDENCE.read_bytes())

    def test_reconstructs_both_independent_sets_of_twenty_hashes(self):
        self.assertEqual(
            probe.verify(self.lock, self.evidence),
            (20, ("services", "datastores", "committedArtifactInventory"), 20),
        )

    def test_rejects_a_changed_locked_hash(self):
        altered = copy.deepcopy(self.lock)
        altered["items"][-1]["expectedCommittedManifestSha256"] = "0" * 64
        with self.assertRaisesRegex(ValueError, "gc-020: November reconstruction"):
            probe.verify(altered, self.evidence)

    def test_anchor_distinguishes_missing_topology_from_unavailable_decision_trace(self):
        result = probe.replay_anchor(self.lock, self.evidence)
        self.assertEqual(result["caseId"], "gc-001")
        self.assertEqual(result["removedServices"], ["svc-api", "svc-openai", "svc-search"])
        self.assertEqual(result["removedDatastores"], ["ds-meta"])
        self.assertIn("decision-trace", result["changedArtifactProducers"])
        self.assertFalse(result["governanceProjectionChanged"])
        self.assertEqual(result["decisionEquivalence"], "not_established")
        self.assertEqual(result["reason"], "matching_trace_payloads_not_retained")

    def test_rejects_a_changed_authority_observation(self):
        altered = copy.deepcopy(self.evidence)
        altered["decemberAuthorityObservations"]["gc-020"]["observedAuthoritySha256"] = "0" * 64
        with self.assertRaisesRegex(ValueError, "gc-020: December reconstruction"):
            probe.verify(self.lock, altered)

    def test_rejects_a_missing_case(self):
        altered = copy.deepcopy(self.evidence)
        del altered["decemberAuthorityObservations"]["gc-020"]
        with self.assertRaisesRegex(ValueError, "both sides"):
            probe.verify(self.lock, altered)

    def test_rejects_an_extra_changed_field(self):
        altered = copy.deepcopy(self.evidence)
        key = "decemberHasherBInputBase64"
        raw = base64.b64decode(altered[key])
        altered[key] = base64.b64encode(raw.replace(b'"v1"', b'"v2"', 1)).decode("ascii")
        with self.assertRaisesRegex(ValueError, "unexpected changed Hasher B fields:.*metadata"):
            probe.verify(self.lock, altered)

    def test_rejects_treating_unavailable_categories_as_empty(self):
        altered = copy.deepcopy(self.evidence)
        altered["decemberAuthorityObservations"]["gc-020"]["legacyCategoryEvidence"] = "empty"
        with self.assertRaisesRegex(ValueError, "gc-020: expected a recorded unavailable legacy category check"):
            probe.verify(self.lock, altered)


if __name__ == "__main__":
    unittest.main()
