#!/usr/bin/env python3
"""Deterministic review-capacity scenario ledger. Does not run any workloads or call providers."""

import json
from fractions import Fraction


def envelope(*, worker_slots, active_worker_seconds, sql_per_second, queries_per_review,
             model_tokens_per_minute, tokens_per_review, reviews):
    inputs = (worker_slots, active_worker_seconds, sql_per_second, queries_per_review,
              model_tokens_per_minute, tokens_per_review, reviews)
    if any(type(value) is not int or value <= 0 for value in inputs):
        raise ValueError("Supply positive whole-number rates, demands, and review count")
    limits = {
        "worker": Fraction(worker_slots * 60, active_worker_seconds),
        "sql": Fraction(sql_per_second * 60, queries_per_review),
        "model": Fraction(model_tokens_per_minute, tokens_per_review),
    }
    low = min(limits.values())
    return {
        "binding": [name for name, rate in limits.items() if rate == low],
        "reviewsPerMinute": {name: str(rate) for name, rate in limits.items()},
        "idealizedDrainMinutes": str(Fraction(reviews) / low),
    }


def scenario_ledger():
    baseline = dict(worker_slots=12, active_worker_seconds=12, sql_per_second=80,
                    queries_per_review=40, model_tokens_per_minute=300_000,
                    tokens_per_review=5_000, reviews=120)
    scenarios = {
        "baseline": {},
        "worker-constrained": {"worker_slots": 4},
        "sql-constrained": {"sql_per_second": 20},
        "model-constrained": {"model_tokens_per_minute": 150_000},
    }
    return {name: {"inputs": baseline | overrides, "envelope": envelope(**(baseline | overrides))}
            for name, overrides in scenarios.items()}


if __name__ == "__main__":
    print(json.dumps(scenario_ledger(), indent=2))
