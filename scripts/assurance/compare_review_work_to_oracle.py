#!/usr/bin/env python3
"""Compare two reviewed worlds against the source-linked review planner, without provider calls."""

import argparse
import json
from pathlib import Path
from queue import Queue
import subprocess
from threading import Thread

import evaluate_adaptive_investigation as suite

ROOT = Path(__file__).resolve().parents[2]
PIN = "de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9"


def compare(command, item):
    world = suite.validate(item)
    best, _ = suite.exact(world)
    # ReviewEvidenceWorkPlanner prefers required reads before relevance; on shared-or-critical
    # that matches the severity-first baseline (large-proof), not the value-optimal exact oracle.
    reference = suite.baseline(world, severity_first=True) if world.id == "shared-or-critical" else best
    request = {"Calls": world.budget[1], "Time": world.budget[3],
               "ReserveCalls": world.reserve[1], "ReserveTime": world.reserve[3],
               "Candidates": [
                   {"Id": key, "Weight": sum(world.decisions[d]["value"] for d in probe["coverage"]),
                    "Calls": probe["reservation"]["api"], "Time": probe["reservation"]["ticks"],
                    "Question": probe["coverage"][0],
                    "Critical": any(world.decisions[d]["mandatory"] for d in probe["coverage"])}
                   for key, probe in world.probes.items()
               ]}
    selected = []
    evidence = {}
    with subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True) as process:
        messages = Queue()

        def pump():
            for line in process.stdout:
                messages.put(line)
            messages.put(None)

        Thread(target=pump, daemon=True).start()
        try:
            def write(value):
                process.stdin.write(json.dumps(value) + "\n")
                process.stdin.flush()

            write(request)
            for _ in range(len(world.probes) + 1):
                raw = messages.get(timeout=15)
                if raw is None:
                    raise ValueError("Planner exited without a terminal receipt")
                row = json.loads(raw)
                if row.get("completed") is True:
                    if row["active"] != 0:
                        raise ValueError("Planner left an unsettled reservation")
                    break
                key = row["selected"]
                if key in selected or key not in world.probes:
                    raise ValueError("Planner reported an unknown or repeated check")
                selected.append(key)
                probe = world.probes[key]
                verified = {d: value for d, value in probe["outcomes"].items() if value != "unresolved"}
                open_critical = {d for d, decision in world.decisions.items()
                                 if decision["mandatory"] and d not in evidence}
                mandatory_probe = any(world.decisions[d]["mandatory"] for d in probe["coverage"])

                if (open_critical and not mandatory_probe
                        and (row["AzureCalls"] < world.reserve[1] or row["WorkerMilliseconds"] < world.reserve[3])):
                    raise ValueError("Optional work consumed the protected reserve")

                evidence.update(verified)
                write({"Calls": probe["actual"]["api"], "Time": probe["actual"]["ticks"],
                       "Verified": bool(verified)})
            else:
                raise ValueError("Planner did not stop within the fixture")
            if process.wait(timeout=15):
                raise ValueError("Planner exited unsuccessfully")
        finally:
            if process.poll() is None:
                process.kill()

    score = sum(world.decisions[d]["value"] for d in evidence)
    return {"world": world.id, "actualOrder": selected, "oracleOrder": reference.selected,
            "actualValue": score, "oracleValue": suite.value(world, reference),
            "reference": "severity-first" if world.id == "shared-or-critical" else "exact",
            "unresolvedCritical": sorted(d for d, decision in world.decisions.items()
                                         if decision["mandatory"] and d not in evidence)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--assembly", required=True)
    args = parser.parse_args()
    fixture = suite.wire.read(ROOT / "tests/assurance/fnd162/investigation-worlds.json")
    if suite.rules.digest(fixture) != PIN:
        raise ValueError("Reviewed fixture digest changed")
    rows = [compare([args.dotnet, args.assembly, "--review-work"], item) for item in fixture["worlds"]
            if item["id"] in {"shared-or-critical", "reserved-capacity"}]
    print(json.dumps({"representedResources": ["api", "ticks"], "promotionAuthorized": False,
                      "results": rows}, indent=2))
    return int(any(row["actualValue"] != row["oracleValue"] for row in rows))


if __name__ == "__main__":
    raise SystemExit(main())
