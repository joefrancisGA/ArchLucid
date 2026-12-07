"""Contract regression cases for advisory FND-129 count receipt comparison."""

from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import compare_fnd129_count_receipts as count
import evaluate_cumulative_posture_replay as replay
import paired_engine_evaluation as wire

SUITE_SHA = "d79dfb6b0eb5ea0296282a18377d93d34f4d0f39833731f0d5a13f0c2793a4a3"
REVISION = "a" * 40
VECTOR = [0, 0, 1, 0, 0]


class Fnd129CountReceipts(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.suite = wire.read(ROOT / "tests" / "assurance" / "fnd129" / "posture-worlds.json")
        cls.requests = {p: replay.request(cls.suite, SUITE_SHA, REVISION, p) for p in count.PRODUCTS}

    def setUp(self):
        self.receipts = {}
        for product, request in self.requests.items():
            self.receipts[product] = {
                "schemaVersion": 1, "scope": replay.SCOPE, "worldId": count.WORLD, "metric": count.METRIC,
                "suiteSha256": SUITE_SHA, "releaseSha": REVISION, "product": product,
                "requestSha256": wire.sha(wire.canonical(request) + b"\n"),
                "checkpoints": [{"day": day, "distinctModeledAssetCount": value} for day, value in enumerate(VECTOR)],
            }
        self.secure = self.receipts["SecureNow"]

    def compare(self):
        return self.compare_raw({key: wire.canonical(value) for key, value in self.receipts.items()})

    def compare_raw(self, raw):
        return count.compare(self.suite, SUITE_SHA, REVISION, {key: (value, wire.sha(value))
                                                               for key, value in raw.items()})

    def test_reports_all_five_counts_without_authorizing_promotion(self):
        result = self.compare()
        self.assertEqual("pass", result["status"])
        self.assertEqual(VECTOR, [row["secureNowCount"] for row in result["checkpoints"]])
        self.assertEqual(VECTOR, [row["archLucidCount"] for row in result["checkpoints"]])
        self.assertFalse(result["promotionAuthorized"])

    def test_one_disagreement_blocks_and_names_exact_day(self):
        self.secure["checkpoints"][2]["distinctModeledAssetCount"] = 0
        result = self.compare()
        self.assertEqual("blocked", result["status"])
        self.assertEqual([2], [row["day"] for row in result["checkpoints"] if not row["agreed"]])

    def test_agreement_does_not_authorize_release_even_with_a_common_wrong_count(self):
        for item in self.receipts.values():
            item["checkpoints"][2]["distinctModeledAssetCount"] = 0
        result = self.compare()
        self.assertEqual("pass", result["status"])
        self.assertFalse(result["promotionAuthorized"])

    def test_missing_checkpoint_is_not_a_zero(self):
        self.secure["checkpoints"].pop()
        with self.assertRaisesRegex(wire.EvaluationError, "all five"):
            self.compare()

    def test_repeated_checkpoint_cannot_stand_in_for_missing_day(self):
        self.secure["checkpoints"][3]["day"] = 2
        with self.assertRaisesRegex(wire.EvaluationError, "checkpoint day"):
            self.compare()

    def test_boolean_count_is_not_a_number(self):
        self.secure["checkpoints"][0]["distinctModeledAssetCount"] = False
        with self.assertRaisesRegex(wire.EvaluationError, "single modeled asset count"):
            self.compare()

    def test_duplicate_receipt_field_is_invalid_even_with_matching_bytes_pin(self):
        raw = {key: wire.canonical(value) for key, value in self.receipts.items()}
        raw["SecureNow"] = b'{"product":"SecureNow",' + raw["SecureNow"][1:]
        with self.assertRaisesRegex(wire.EvaluationError, "duplicate JSON field"):
            self.compare_raw(raw)

    def test_copy_of_other_products_request_is_rejected(self):
        self.secure["requestSha256"] = self.receipts["ArchLucid"]["requestSha256"]
        with self.assertRaisesRegex(wire.EvaluationError, "request SHA-256"):
            self.compare()

    def test_receipt_digest_validates_bytes_before_decoding(self):
        with self.assertRaisesRegex(wire.EvaluationError, "receipt SHA-256"):
            count.read_counts(b"not JSON", "1" * 64, self.requests["SecureNow"])

    def test_wrong_identity_pins_and_metric_are_rejected(self):
        for key, value in [("releaseSha", "b" * 40), ("suiteSha256", "b" * 64), ("product", "ArchLucid"),
                           ("metric", "weighted-score"), ("worldId", "different-world"), ("scope", "unscoped")]:
            with self.subTest(key=key):
                original = self.secure[key]
                self.secure[key] = value
                with self.assertRaisesRegex(wire.EvaluationError, "pin mismatch"):
                    self.compare()
                self.secure[key] = original


class GradualCountReceipts(unittest.TestCase):
    days = (0, 30, 60, 90, 120, 150, 180)
    vector = (0, 1, 2, 3, 4, 5, 6)

    @classmethod
    def setUpClass(cls):
        cls.suite = wire.read(ROOT / "tests" / "assurance" / "fnd129" / "posture-worlds.json")

    def setUp(self):
        self.receipts = {}
        for product in count.PRODUCTS:
            request = replay.request(self.suite, SUITE_SHA, REVISION, product)
            self.receipts[product] = {
                "schemaVersion": 1, "scope": replay.SCOPE, "worldId": count.GRADUAL, "metric": count.METRIC,
                "suiteSha256": SUITE_SHA, "releaseSha": REVISION, "product": product,
                "requestSha256": wire.sha(wire.canonical(request) + b"\n"),
                "checkpoints": [{"day": day, "distinctModeledAssetCount": value}
                                for day, value in zip(self.days, self.vector, strict=True)],
            }
        self.secure = self.receipts["SecureNow"]

    def compare(self, world=count.GRADUAL):
        raw = {p: wire.canonical(r) for p, r in self.receipts.items()}
        return count.compare(self.suite, SUITE_SHA, REVISION, {p: (data, wire.sha(data)) for p, data in raw.items()}, world)

    def test_preserves_actual_monthly_days_and_counts_above_one(self):
        result = self.compare()
        self.assertEqual("pass", result["status"])
        self.assertEqual(count.GRADUAL, result["worldId"])
        self.assertEqual(self.days, tuple(row["day"] for row in result["checkpoints"]))
        self.assertEqual(self.vector, tuple(row["secureNowCount"] for row in result["checkpoints"]))
        self.assertFalse(result["promotionAuthorized"])

    def test_extra_path_count_blocks_on_day_sixty(self):
        self.secure["checkpoints"][2]["distinctModeledAssetCount"] += 1
        result = self.compare()
        self.assertEqual("blocked", result["status"])
        self.assertEqual([60], [row["day"] for row in result["checkpoints"] if not row["agreed"]])

    def test_cannot_use_gradual_receipts_for_disrupted_world(self):
        with self.assertRaisesRegex(wire.EvaluationError, "pin mismatch"):
            self.compare(count.WORLD)

    def test_disrupted_receipt_mislabeled_as_gradual_is_incomplete(self):
        self.secure["checkpoints"] = [
            {"day": day, "distinctModeledAssetCount": value} for day, value in enumerate(VECTOR)
        ]
        with self.assertRaisesRegex(wire.EvaluationError, "all seven"):
            self.compare()

    def test_missing_month_does_not_pass(self):
        self.secure["checkpoints"].pop(2)
        with self.assertRaisesRegex(wire.EvaluationError, "all seven"):
            self.compare()

    def test_ordinal_day_is_not_a_monthly_checkpoint(self):
        self.secure["checkpoints"][2]["day"] = 2
        with self.assertRaisesRegex(wire.EvaluationError, "checkpoint day"):
            self.compare()

    def test_over_scope_count_is_invalid(self):
        self.secure["checkpoints"][-1]["distinctModeledAssetCount"] = 7
        with self.assertRaisesRegex(wire.EvaluationError, "modeled asset count"):
            self.compare()


if __name__ == "__main__":
    unittest.main()
