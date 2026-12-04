#!/usr/bin/env python3
"""Reconcile the four focused FND-011 invocations against retained VSTest evidence."""
from __future__ import annotations

import argparse
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

# Exact VSTest class names, independent of the filter and result filenames.
GROUPS = {
    "controller": (
        "ArchLucid.Api.Tests.SecureNowSnapshotProjectionTests",
        "ArchLucid.Api.Tests.SecureNowSnapshotHttpBoundaryTests",
        "ArchLucid.Api.Tests.SecureNowSnapshotExchangeContractTests",
        "ArchLucid.Api.Tests.SecureNowSnapshotSeededTenantIsolationTests",
    ),
    "two-tenant": ("ArchLucid.Api.Tests.Planning.SecureNowSnapshotTwoTenantHttpTests",),
    "persisted": ("ArchLucid.Api.Tests.Planning.SecureNowPersistedTenantHttpTests",),
    "enabled": ("ArchLucid.Api.Tests.Planning.SecureNowEnabledPersistedHttpTests",),
}

# Independent requirement for this focused invocation, not populated from VSTest output.
# This suite has no approved quarantines. A discovered but non-passing case is incomplete.
PERSISTED_REQUIRED = frozenset({
    (
        "ArchLucid.Api.Tests.Planning.SecureNowPersistedTenantHttpTests",
        "Disabled_exchange_hides_seeded_graph_from_owner_and_foreign_tenant",
    ),
})


def reconcile(reports: dict[str, Path]) -> dict[str, int]:
    if set(reports) != set(GROUPS) or len({p.resolve() for p in reports.values()}) != len(GROUPS):
        raise ValueError("expected one distinct TRX for each of the four FND-011 groups")
    counts = {}
    for group, classes in GROUPS.items():
        root = ET.parse(reports[group]).getroot()
        if root.tag.rsplit("}", 1)[-1] != "TestRun":
            raise ValueError(f"{group}: not a VSTest report")
        definitions = {}
        for definition in root.findall("./{*}TestDefinitions/{*}UnitTest"):
            method = definition.find("./{*}TestMethod")
            key = definition.get("id")
            if not key or key in definitions or method is None:
                raise ValueError(f"{group}: malformed test definition")
            definitions[key] = (method.get("className", ""), method.get("name", ""))
        if group == "persisted" and (
            set(definitions.values()) != PERSISTED_REQUIRED or len(definitions) != len(PERSISTED_REQUIRED)
        ):
            raise ValueError("persisted: discovered cases do not match the required named cases")
        cases: Counter[str] = Counter()
        seen = set()
        passed_methods = set()
        for outcome in root.findall("./{*}Results/{*}UnitTestResult"):
            test = outcome.get("testId")
            class_name, method_name = definitions.get(test, ("", ""))
            name = outcome.get("testName")
            if not name or class_name not in classes or (class_name, name) in seen:
                raise ValueError(f"{group}: duplicated, undefined or unselected test result")
            seen.add((class_name, name))
            if outcome.get("outcome") != "Passed":
                raise ValueError(f"{group}: {class_name} did not pass ({outcome.get('outcome')})")
            if group == "persisted" and name != f"{class_name}.{method_name}":
                raise ValueError("persisted: reported name does not match the required method")
            cases[class_name] += 1
            passed_methods.add((class_name, method_name))
        if group == "persisted" and passed_methods != PERSISTED_REQUIRED:
            raise ValueError("persisted: required named case was discovered but not executed and passed")
        missing = set(classes) - cases.keys()
        if missing:
            raise ValueError(f"{group}: missing selected classes: {', '.join(sorted(missing))}")
        count = sum(cases.values())
        summary = root.find("./{*}ResultSummary")
        counters = None if summary is None else summary.find("./{*}Counters")
        if (summary is None or summary.get("outcome") != "Completed"
            or counters is None or any(counters.get(key) != str(count) for key in ("total", "executed", "passed"))):
            raise ValueError(f"{group}: completion or totals do not agree with results")
        if group == "persisted" and any(
            counters.get(key, "0") != "0" for key in ("failed", "notExecuted", "notRunnable", "inconclusive")
        ):
            raise ValueError("persisted: TRX summary includes failed, skipped or inconclusive cases")
        counts[group] = count
    return counts


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    for group in GROUPS:
        parser.add_argument(f"--{group}", required=True, type=Path)
    args = vars(parser.parse_args())
    try:
        counts = reconcile({key: args[key.replace("-", "_")] for key in GROUPS})
    except (OSError, ET.ParseError, ValueError) as error:
        parser.exit(1, f"FND-011 evidence incomplete: {error}\n")
    print("Persisted case reconciliation: expected=1 discovered=1 executed=1 skipped=0 quarantined=0")
    print("Verified passes per group: " + ", ".join(f"{key}={value}" for key, value in counts.items()))


if __name__ == "__main__":
    main()
