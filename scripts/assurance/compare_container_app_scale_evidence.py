#!/usr/bin/env python3
"""Compare a saved Terraform plan and a saved observation of one Container App; no network or apply."""

import argparse
import json
from pathlib import Path
import re

FIELDS = {"min_replicas": "minReplicas", "max_replicas": "maxReplicas"}
LIMIT = 16 * 1024 * 1024


def one_template(resource):
    blocks = resource.get("template") if isinstance(resource, dict) else None
    return blocks[0] if isinstance(blocks, list) and len(blocks) == 1 and isinstance(blocks[0], dict) else {}


def replica(value):
    return value if type(value) is int and 0 <= value <= 100000 else None


def comparison(mode, prior, declared, seen, unavailable):
    if unavailable or None in (prior, declared, seen):
        return "unknown"
    if seen == declared:
        return "matches-proposed"
    if mode == ["update"] and prior == seen and prior != declared:
        return "difference-addressed-by-plan"
    return "difference-not-explained-by-plan"


def cpu_target(rules, name, terraform):
    if not isinstance(rules, list):
        return None
    selected = [row for row in rules if isinstance(row, dict) and row.get("name") == name]
    if len(selected) != 1:
        return None
    row = selected[0] if terraform else selected[0].get("custom")
    if not isinstance(row, dict) or row.get("custom_rule_type" if terraform else "type") != "cpu":
        return None
    metadata = row.get("metadata")
    if not isinstance(metadata, dict) or metadata.get("type") != "Utilization":
        return None
    target = metadata.get("value")
    return int(target) if isinstance(target, str) and re.fullmatch(r"[1-9][0-9]{0,3}", target) else None


def classify(plan, observed, address, rule=None):
    resources = [row for row in plan.get("resource_changes", [])
                 if row.get("address") == address and row.get("type") == "azurerm_container_app"]
    if len(resources) != 1:
        raise ValueError("one exact Container App address is required")
    change = resources[0].get("change")
    if not isinstance(change, dict):
        raise ValueError("plan entry missing change")
    mode = change.get("actions")
    if mode not in (["update"], ["no-op"]):
        raise ValueError("only plan entries for the same existing app can be compared")
    before, after = change.get("before"), change.get("after")
    if not isinstance(before, dict) or not isinstance(after, dict):
        raise ValueError("plan entry missing before/after")
    observed_id = observed.get("id")
    if (not isinstance(observed_id, str) or not observed_id
            or observed_id.casefold() != str(before.get("id", "")).casefold()
            or observed_id.casefold() != str(after.get("id", "")).casefold()):
        raise ValueError("observed app does not match the plan resource")
    live = observed.get("properties", {}).get("template", {}).get("scale", {})
    unknown = change.get("after_unknown", {})
    unknown_template = unknown.get("template") if isinstance(unknown, dict) else True
    rows = {}
    for key, live_key in FIELDS.items():
        prior = replica(one_template(before).get(key))
        declared = replica(one_template(after).get(key))
        seen = replica(live.get(live_key)) if isinstance(live, dict) else None
        state = comparison(mode, prior, declared, seen,
                           unknown_template is True or one_template(unknown).get(key))
        rows[key] = {"plan_before": prior, "plan_after": declared, "observed": seen, "state": state}
    answer = {"scope": "supplied-captures-only", "scaling": rows}
    if rule is not None:
        # DNS-1123 label-style: start/end with alnum, internal hyphens allowed, max length 63.
        if not isinstance(rule, str) or not re.fullmatch(r"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?", rule):
            raise ValueError("expected one exact KEDA rule name")
        prior = cpu_target(one_template(before).get("custom_scale_rule"), rule, True)
        declared = cpu_target(one_template(after).get("custom_scale_rule"), rule, True)
        seen = cpu_target(live.get("rules") if isinstance(live, dict) else None, rule, False)
        unavailable = unknown_template is True or bool(one_template(unknown).get("custom_scale_rule"))
        answer["cpu_utilization_rule"] = {
            "name": rule, "plan_before": prior, "plan_after": declared, "observed": seen,
            "state": comparison(mode, prior, declared, seen, unavailable),
        }
    return answer


def load(path):
    with path.open("rb") as source:
        raw = source.read(LIMIT + 1)
    if len(raw) > LIMIT:
        raise ValueError("input exceeds the rehearsal limit")
    return json.loads(raw)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path)
    parser.add_argument("observation", type=Path)
    parser.add_argument("address")
    parser.add_argument("--keda-rule", help="one existing named CPU Utilization rule")
    args = parser.parse_args()
    try:
        print(json.dumps(classify(load(args.plan), load(args.observation), args.address, args.keda_rule), indent=2))
    except (OSError, ValueError, KeyError, TypeError, AttributeError) as exc:
        parser.exit(2, f"Scale evidence unavailable: {exc}\n")


if __name__ == "__main__":
    main()
