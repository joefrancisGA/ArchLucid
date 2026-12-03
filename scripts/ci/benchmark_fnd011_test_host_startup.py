#!/usr/bin/env python3
"""Compare one and four prebuilt FND-011 test processes, requiring equal passing TRX coverage."""
from __future__ import annotations

import argparse
from collections import Counter
import json
from pathlib import Path
import subprocess
import tempfile
import time
import xml.etree.ElementTree as ET

CONTROLLER = tuple(f"SecureNowSnapshot{x}Tests" for x in (
    "Projection", "HttpBoundary", "ExchangeContract", "SeededTenantIsolation"))
HTTP_GROUPS = (CONTROLLER, ("SecureNowSnapshotTwoTenantHttpTests",),
               ("SecureNowPersistedTenantHttpTests",), ("SecureNowEnabledPersistedHttpTests",))


def passed_cases(path: Path, classes: tuple[str, ...]) -> Counter:
    root = ET.parse(path).getroot()
    methods = {node.get("id"): method.get("className", "").rsplit(".", 1)[-1]
               for node in root.findall(".//{*}UnitTest")
               if (method := node.find("{*}TestMethod")) is not None}
    seen_classes = set()
    cases = Counter()
    for row in root.findall(".//{*}UnitTestResult"):
        name = row.get("testName")
        test_id = row.get("testId")
        class_name = methods.get(test_id)
        outcome = row.get("outcome")
        if not name or class_name not in classes or outcome != "Passed":
            raise ValueError(
                f"{path}: unexpected, skipped, or failing result: "
                f"class={class_name}, name={name}, outcome={outcome}, testId={test_id}"
            )
        cases[class_name, name] += 1
        seen_classes.add(class_name)
    if seen_classes != set(classes):
        raise ValueError(f"{path}: missing classes: {sorted(set(classes) - seen_classes)}")
    return cases


def trial(dotnet: str, project: Path, groups: tuple, order: str, results: Path) -> dict:
    all_classes = tuple(cls for group in groups for cls in group)
    mode_groups = {"four": groups, "one": (all_classes,)}
    measured = {}
    observed = {}
    for mode in (("four", "one") if order == "four-first" else ("one", "four")):
        elapsed = 0.0
        cases = Counter()
        for i, group in enumerate(mode_groups[mode]):
            trx = f"{mode}-{i}.trx"
            command = [dotnet, "test", str(project), "-c", "Release", "--no-build",
                       "--filter", "|".join(f"FullyQualifiedName~{cls}" for cls in group),
                       "--results-directory", str(results), "--logger", f"trx;LogFileName={trx}"]
            start = time.monotonic()
            subprocess.run(command, check=True)
            elapsed += time.monotonic() - start
            cases.update(passed_cases(results / trx, group))
        measured[mode] = {"seconds": round(elapsed, 3), "cases": sum(cases.values()), "processes": len(mode_groups[mode])}
        observed[mode] = cases
    if observed["four"] != observed["one"]:
        raise ValueError("One- and four-process runs executed different test case multisets")
    return {"order": order, "classes": list(all_classes), "runs": measured}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=Path("ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj"))
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--order", choices=("four-first", "one-first"), required=True)
    profiles = parser.add_mutually_exclusive_group(required=True)
    profiles.add_argument("--controller-only", action="store_true")

    # Default benchmark profile: run the HTTP-related groups.
    profiles.add_argument(
        "--http-groups",
        dest="http_groups",
        action="store_true",
        help="Run the full HTTP group benchmark profile",
    )
    # Backward-compatible alias (previous name implied verification that is not performed).
    profiles.add_argument(
        "--disposable-sql",
        dest="http_groups",
        action="store_true",
        help=argparse.SUPPRESS,
    )

    opts = parser.parse_args()
    if opts.controller_only:
        groups = tuple((cls,) for cls in CONTROLLER)
    elif opts.http_groups:
        groups = HTTP_GROUPS
    else:
        # Should be unreachable because the group is required, but keep this explicit.
        parser.error("Must select exactly one profile: --controller-only or --http-groups")

    with tempfile.TemporaryDirectory(prefix="fnd011-trx-") as directory:
        result = trial(opts.dotnet, opts.project, groups, opts.order, Path(directory))
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
