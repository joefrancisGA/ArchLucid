#!/usr/bin/env python3
"""Reconcile one UTC billing window from recorded engine usage and historical USD rate evidence."""

import argparse
from collections import defaultdict
from datetime import date
from decimal import Decimal, localcontext
import json
from pathlib import Path
import re

UNITS = ("input", "output", "reasoning")
DAY = re.compile(r"[0-9]{4}-[0-9]{2}-[0-9]{2}")
USD = re.compile(r"[0-9]{1,9}(?:\.[0-9]{1,12})?")


def day(value):
    if not isinstance(value, str) or not DAY.fullmatch(value):
        raise ValueError("expected a UTC calendar day")
    return date.fromisoformat(value)


def identifier(value):
    if not isinstance(value, str) or not 0 < len(value) <= 128 or value != value.strip() or not value.isprintable():
        raise ValueError("expected an exact usage or engine identifier")
    return value


def rates_by_engine(rows):
    out = defaultdict(list)
    for row in rows:
        start, end = day(row["from"]), day(row["until"])
        if start >= end:
            raise ValueError("rate period must be nonempty")
        rates = row["usd_per_million"]
        if set(rates) != set(UNITS) or not all(isinstance(v, str) and USD.fullmatch(v) for v in rates.values()):
            raise ValueError("historical rates must give exact nonnegative USD decimals for all token classes")
        out[identifier(row["engine"])].append((start, end, [Decimal(rates[key]) for key in UNITS]))
    return out


def provider_total(section, start, end):
    """A separate, explicitly supplied ledger; it never changes metered estimates."""
    if not isinstance(section, dict) or type(section.get("complete")) is not bool:
        raise ValueError("provider ledger must declare whether the window is complete")
    entries = section.get("entries")
    if not isinstance(entries, list) or len(entries) > 10000:
        raise ValueError("expected a bounded provider ledger")
    seen = set()
    charges = credits = Decimal(0)
    with localcontext() as ctx:
        ctx.prec = 40
        for row in entries:
            if not isinstance(row, dict):
                raise ValueError("invalid, duplicate or out-of-window provider ledger entry")

            raw_id = row.get("id")
            raw_utc_day = row.get("utc_day")
            kind = row.get("kind")
            amount = row.get("usd")
            if raw_id is None or raw_utc_day is None or kind is None or amount is None:
                raise ValueError("invalid, duplicate or out-of-window provider ledger entry")

            key, billed_on = identifier(raw_id), day(raw_utc_day)
            if (key in seen or not start <= billed_on < end or kind not in ("charge", "credit")
                    or not isinstance(amount, str) or not USD.fullmatch(amount)):
                raise ValueError("invalid, duplicate or out-of-window provider ledger entry")
            seen.add(key)
            if kind == "charge":
                charges += Decimal(amount)
            else:
                credits += Decimal(amount)
        return {"complete": section["complete"], "charge_subtotal_usd": format(charges, "f"),
                "credit_subtotal_usd": format(credits, "f"),
                "billed_net_usd": format(charges - credits, "f") if section["complete"] else None}


def reconcile(data):
    start, end = day(data["from"]), day(data["until"])
    usage, rates = data["usage"], data["rate_history"]
    if not 0 < (end - start).days <= 31 or not isinstance(usage, list) or not 0 < len(usage) <= 10000:
        raise ValueError("expected usage for one nonempty window of at most 31 days")
    if not isinstance(rates, list) or len(rates) > 1000:
        raise ValueError("expected bounded rate history")
    by_engine = rates_by_engine(rates)
    known, seen, results = Decimal(0), set(), []
    with localcontext() as ctx:
        ctx.prec = 40
        for row in usage:
            key, engine, when = identifier(row["id"]), identifier(row["engine"]), day(row["utc_day"])
            if key in seen or not start <= when < end:
                raise ValueError("duplicate usage or usage outside the exact window")
            seen.add(key)
            usage_units = [row["tokens"].get(name) for name in UNITS]
            if any(type(count) is not int or not 0 <= count <= 10**12 for count in usage_units):
                raise ValueError("all token classes need explicit nonnegative integer counts")
            applicable = [price for first, last, price in by_engine[engine] if first <= when < last]
            amount = None
            status = "historical-rate-missing"
            if len(applicable) == 1:
                amount = sum(count * price for count, price in zip(usage_units, applicable[0], strict=True)) / 1_000_000
                known += amount
                status = "priced-from-history"
            elif len(applicable) > 1:
                status = "historical-rate-ambiguous"
            results.append({"id": key, "engine": engine, "status": status,
                            "usd": None if amount is None else format(amount, "f")})
    complete = all(row["usd"] is not None for row in results)
    report = {"scope": "supplied-usage-not-provider-invoice", "complete": complete,
              "estimated_total_usd": format(known, "f") if complete else None,
              "priced_subtotal_usd": format(known, "f"), "rows": results}
    if "provider_billing" in data:
        report["supplied_provider_billing"] = provider_total(data["provider_billing"], start, end)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path)
    args = parser.parse_args()
    try:
        with args.input.open("rb") as source:
            raw = source.read(4 * 1024 * 1024 + 1)
        if len(raw) > 4 * 1024 * 1024:
            raise ValueError("input exceeds the rehearsal limit")
        print(json.dumps(reconcile(json.loads(raw)), indent=2))
    except (OSError, ValueError, KeyError, TypeError, AttributeError) as exc:
        parser.exit(2, f"Historical cost reconciliation unavailable: {exc}\n")


if __name__ == "__main__":
    main()
