import unittest

from scripts.security.fnd206_cross_verifier_checkpoint_reconcile import reconcile_observations


class Fnd206CrossVerifierCheckpointReconcileTests(unittest.TestCase):
    JOURNAL = "tenant:11111111-1111-1111-1111-111111111111:authorization-journal"

    def test_same_sequence_matching_digest_verifies(self):
        digest = "ab" * 32
        obs = {"journalIdentity": self.JOURNAL, "sequence": 5, "headSha256": digest}
        result = reconcile_observations(obs, obs, journal_identity=self.JOURNAL)
        self.assertEqual(result["agreement"], "verified")
        self.assertEqual(result["outcome"], "same_sequence_match")

    def test_same_sequence_different_digest_raises_fork(self):
        left = {"journalIdentity": self.JOURNAL, "sequence": 5, "headSha256": "aa" * 32}
        right = {"journalIdentity": self.JOURNAL, "sequence": 5, "headSha256": "bb" * 32}
        result = reconcile_observations(left, right, journal_identity=self.JOURNAL)
        self.assertEqual(result["outcome"], "fork_alert")

    def test_extension_with_chain_link_verifies(self):
        digest5 = "11" * 32
        digest6 = "22" * 32
        left = {"journalIdentity": self.JOURNAL, "sequence": 5, "headSha256": digest5}
        right = {
            "journalIdentity": self.JOURNAL,
            "sequence": 6,
            "headSha256": digest6,
            "previousSha256": digest5,
        }
        result = reconcile_observations(left, right, journal_identity=self.JOURNAL)
        self.assertEqual(result["outcome"], "extension_verified")


if __name__ == "__main__":
    unittest.main()