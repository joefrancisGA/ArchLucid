#!/usr/bin/env python3
"""Read retained SARIF without compiling, changing enforcement, or treating missing reports as clean."""

import argparse
import json
from pathlib import Path
import re


def expected_projects(solution):
    projects = set()
    for value in re.findall(r'"([^"]+\.csproj)"', solution.read_text(encoding="utf-8-sig"), re.I):
        name = Path(value.replace("\\", "/")).stem
        if name.startswith("ArchLucid.") and name != "ArchLucid.Analyzers" and not name.endswith(".Tests"):
            projects.add(name)
    if not projects:
        raise ValueError("The supplied solution has no recognized product projects")
    return projects


def inventory(projects, reports):
    result = {}
    diagnostics = {"ENUM001", "ENUM002"}
    for project in sorted(projects):
        files = sorted(reports.glob(project + "-*.sarif"))
        runs = []
        for file in files:
            try:
                data = json.loads(file.read_text(encoding="utf-8-sig"))
                items = [sarif_result for run in data["runs"] for sarif_result in run["results"]]
                markers = [r["message"]["text"] for r in items if r.get("ruleId") == "ENUM000"]
                if markers != [f"Enum boundary analyzer executed for '{project}'"]:
                    raise ValueError("missing or mismatched execution marker")
            except (ValueError, OSError, TypeError, KeyError, AttributeError):
                runs.append({"file": file.name, "state": "unverified", "findings": None})
            else:
                runs.append({"file": file.name, "state": "observed", "findings": [
                    {"rule": r["ruleId"], "locations": r.get("locations", [])}
                    for r in items if r.get("ruleId") in diagnostics
                ]})
        state = ("missing" if not runs else "observed" if all(run["state"] == "observed" for run in runs)
                 else "incomplete")
        result[project] = {"state": state, "reports": runs}
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--solution", type=Path, required=True)
    parser.add_argument("--reports", type=Path, required=True)
    parser.add_argument("--artifact-revision", required=True, help="Exact source revision recorded by the artifact")
    parser.add_argument("--requested-revision", required=True)
    args = parser.parse_args()
    if not all(re.fullmatch(r"[0-9a-f]{40}", pin) for pin in (args.artifact_revision, args.requested_revision)):
        parser.error("Both revisions must be complete lowercase Git object IDs")
    if args.artifact_revision != args.requested_revision:
        print(json.dumps({"state": "different-revision", "artifactRevision": args.artifact_revision,
                          "requestedRevision": args.requested_revision}))
        return 1
    if not args.reports.is_dir():
        parser.error("The retained reports directory must exist")
    rows = inventory(expected_projects(args.solution), args.reports)
    complete = all(row["state"] == "observed" for row in rows.values())
    print(json.dumps({"state": "observed" if complete else "incomplete", "revision": args.requested_revision,
                      "projects": rows}, indent=2))
    return int(not complete)


if __name__ == "__main__":
    raise SystemExit(main())
