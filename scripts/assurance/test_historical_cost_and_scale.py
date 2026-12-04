import copy
import unittest

from compare_container_app_scale_evidence import classify
from reconcile_historical_engine_cost import reconcile


ID = "/subscriptions/fixture/resourceGroups/demo/providers/Microsoft.App/containerApps/demo"
ADDRESS = "azurerm_container_app.demo"


def billing():
    def usage(key, engine):
        return {"id": key, "engine": engine, "utc_day": "2026-11-15",
                "tokens": {"input": 1_000_000, "output": 0, "reasoning": 500_000}}

    def price(engine, start, end, amount):
        return {"engine": engine, "from": start, "until": end,
                "usd_per_million": {"input": amount, "output": "8", "reasoning": "2"}}

    return {
        "from": "2026-11-01", "until": "2026-12-01",
        "usage": [usage("call-1", "engine-a"), usage("call-2", "engine-b")],
        "rate_history": [
            price("engine-a", "2026-11-01", "2026-12-01", "2"),
            price("engine-a", "2026-12-01", "2027-01-01", "300"),
            price("engine-b", "2026-12-01", "2027-01-01", "500"),
        ],
    }


def scale():
    def resource(low, high):
        return {"id": ID, "template": [{"min_replicas": low, "max_replicas": high,
                                        "container": [{"env": [{"value": "fixture-opaque-env"}]}]}]}

    plan = {"resource_changes": [{"address": ADDRESS, "type": "azurerm_container_app",
                                  "change": {"actions": ["update"], "before": resource(1, 5),
                                             "after": resource(2, 5), "after_unknown": {}}}]}
    live = {"id": ID, "properties": {"template": {"scale": {"minReplicas": 1, "maxReplicas": 9}}}}
    return plan, live


class OfflineAssuranceTests(unittest.TestCase):
    def test_missing_historical_price_is_not_zero_or_the_current_rate(self):
        result = reconcile(billing())
        self.assertFalse(result["complete"])
        self.assertIsNone(result["estimated_total_usd"])
        self.assertEqual("3", result["priced_subtotal_usd"])
        self.assertEqual("3", result["rows"][0]["usd"])
        self.assertEqual("historical-rate-missing", result["rows"][1]["status"])
        self.assertIsNone(result["rows"][1]["usd"])

    def test_complete_window_values_only_unique_historical_rates(self):
        data = billing()
        price = {**data["rate_history"][0], "engine": "engine-b"}
        data["rate_history"].append(price)
        self.assertEqual("6", reconcile(data)["estimated_total_usd"])
        data["rate_history"].append(copy.deepcopy(price))
        duplicate = reconcile(data)
        self.assertIsNone(duplicate["estimated_total_usd"])
        self.assertEqual("historical-rate-ambiguous", duplicate["rows"][1]["status"])

    def test_duplicate_usage_and_end_exclusive_window_are_rejected(self):
        data = billing()
        data["usage"][1]["id"] = data["usage"][0]["id"]
        with self.assertRaises(ValueError):
            reconcile(data)
        data["usage"][1].update(id="call-2", utc_day=data["until"])
        with self.assertRaises(ValueError):
            reconcile(data)

    def test_identifies_plan_addressed_and_unexplained_scale_differences(self):
        plan, live = scale()
        result = classify(plan, live, ADDRESS)
        self.assertEqual("difference-addressed-by-plan", result["scaling"]["min_replicas"]["state"])
        self.assertEqual("difference-not-explained-by-plan", result["scaling"]["max_replicas"]["state"])
        self.assertNotIn("fixture-opaque-env", str(result))

    def test_foreign_observation_is_rejected_and_unknown_does_not_compare(self):
        plan, live = scale()
        plan["resource_changes"][0]["change"]["after_unknown"] = {"template": [{"min_replicas": True}]}
        live["properties"]["template"]["scale"]["maxReplicas"] = 5
        result = classify(plan, live, ADDRESS)["scaling"]
        self.assertEqual("unknown", result["min_replicas"]["state"])
        self.assertEqual("matches-proposed", result["max_replicas"]["state"])
        live["id"] += "-foreign"
        with self.assertRaisesRegex(ValueError, "does not match"):
            classify(plan, live, ADDRESS)
