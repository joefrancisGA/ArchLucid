#!/usr/bin/env python3
"""Reconcile a bounded consumer-to-check plan against retained VSTest evidence."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

REVISION = re.compile(r"[0-9a-f]{40}")
ARTIFACT = re.compile(r"[0-9a-f]{64}")
LEVELS = {"fixture": 0, "component": 1, "mounted": 2}
MAX_BYTES = 8 * 1024 * 1024


def read_checked_artifact(path, expected):
    with path.open("rb") as artifact:
        raw = artifact.read(MAX_BYTES + 1)
    if len(raw) > MAX_BYTES or hashlib.sha256(raw).hexdigest() != expected:
        raise ValueError("artifact exceeds size or does not match its declared digest")
    return raw


def trx_outcomes(raw):
    document = ET.fromstring(raw)
    if document.tag.rsplit("}", 1)[-1] != "TestRun":
        raise ValueError("evidence is not a VSTest report")
    definitions = {}
    for definition in document.findall("./{*}TestDefinitions/{*}UnitTest"):
        key, method = definition.get("id"), definition.find("./{*}TestMethod")
        if not key or key in definitions or method is None or not method.get("name") or not method.get("className"):
            raise ValueError("missing or duplicated VSTest identity")
        definitions[key] = f"{method.get('className')}.{method.get('name')}"
    rows = {}
    for result in document.findall("./{*}Results/{*}UnitTestResult"):
        key, label = result.get("testId"), result.get("testName")
        method = definitions.get(key)
        status = result.get("outcome")
        if (not method or not label or not status or label in rows
                or (label != method and not label.startswith(f"{method}("))):
            raise ValueError("unknown or duplicated exact VSTest case identity")
        rows[label] = status
    summary = document.find("./{*}ResultSummary")
    counters = None if summary is None else summary.find("./{*}Counters")
    if (summary is None or summary.get("outcome") != "Completed" or counters is None
            or counters.get("total") != str(len(rows))
            or counters.get("passed") != str(sum(result == "Passed" for result in rows.values()))):
        raise ValueError("VSTest completion or counters do not agree with the cases")
    return rows


def reconcile(plan, artifacts, load):
    if not isinstance(plan, dict) or not isinstance(artifacts, list):
        raise ValueError("expected a plan and artifact array")
    revision = plan.get("revision")
    expected = plan.get("consumers")
    if (not isinstance(revision, str) or not REVISION.fullmatch(revision)
            or not isinstance(expected, list) or not 0 < len(expected) <= 64 or len(artifacts) > 32):
        raise ValueError("missing revision, bounded consumers, or artifact list")

    attempts = {}
    digests = set()
    for row in artifacts:
        if not isinstance(row, dict):
            raise ValueError("invalid artifact metadata")
        digest = row.get("sha256")
        source = row.get("revision")
        level = row.get("level")
        attempt = row.get("attempt")
        if (not isinstance(digest, str) or not ARTIFACT.fullmatch(digest) or digest in digests
                or not isinstance(source, str) or not REVISION.fullmatch(source)
                or not isinstance(level, str) or level not in LEVELS
                or type(attempt) is not int or attempt < 1
                or not isinstance(row.get("command"), str) or not row["command"].strip()
                or not isinstance(row.get("path"), str) or not row["path"].strip()):
            raise ValueError("invalid or duplicated artifact metadata")
        if level == "mounted" and row.get("integrated_revision") != source:
            raise ValueError("mounted evidence must name the exact tested integrated revision")
        digests.add(digest)
        outcomes = trx_outcomes(load(row["path"], digest))
        for test, outcome in outcomes.items():
            entry = {"outcome": outcome, "attempt": attempt, "level": level, "revision": source,
                     "sha256": digest, "command": row["command"]}
            attempts.setdefault(test, []).append(entry)

    results = []
    seen = set()
    for row in expected:
        if not isinstance(row, dict):
            raise ValueError("invalid consumer")
        consumer, check, required = (row.get(key) for key in ("consumer", "check", "required_level"))
        if (not all(isinstance(x, str) and x.strip() for x in (consumer, check, required))
                or required not in LEVELS or (consumer, check) in seen):
            raise ValueError("invalid or duplicated consumer/check")
        seen.add((consumer, check))
        case_attempts = attempts.get(check, [])
        exact = [entry for entry in case_attempts if entry["revision"] == revision]
        eligible = [entry for entry in exact if LEVELS[entry["level"]] >= LEVELS[required]]
        if not exact:
            status = "not-run-at-revision"
        elif not eligible:
            status = "insufficient-integration"
        elif len(eligible) != 1 or eligible[0]["attempt"] != 1:
            status = "retried-or-ambiguous"
        elif eligible[0]["outcome"] != "Passed":
            status = "skipped-or-nonpassing"
        else:
            status = "verified"
        result = {**row, "status": status, "observations": exact}
        # Keep noncreditable evidence visible without allowing its outcome or attempt to affect the exact check.
        other_revisions = sorted({entry["revision"] for entry in case_attempts if entry["revision"] != revision})
        # Always include this key to keep the receipt schema stable for downstream consumers.
        result["other_tested_revisions"] = other_revisions
        results.append(result)

    return {"revision": revision, "status": "verified" if all(row["status"] == "verified" for row in results) else "incomplete",
            "consumers": results, "scope": "declared-tests-and-artifacts-only"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--plan", type=Path, required=True)
    parser.add_argument("--artifacts", type=Path, required=True, help="JSON artifact list; paths relative to this file")
    args = parser.parse_args()
    folder = args.artifacts.parent.resolve()

    def load(path, digest):
        artifact = (folder / path).resolve()
        if not artifact.is_relative_to(folder):
            raise ValueError("artifact path must remain inside the review folder")
        return read_checked_artifact(artifact, digest)

    try:
        plan = json.loads(args.plan.read_text(encoding="utf-8"))
        artifacts = json.loads(args.artifacts.read_text(encoding="utf-8"))
        receipt = reconcile(plan, artifacts, load)
    except (OSError, ValueError, ET.ParseError) as exc:
        parser.exit(1, f"Verification receipt unavailable: {exc}\n")
    print(json.dumps(receipt, indent=2))
    return int(receipt["status"] != "verified")


if __name__ == "__main__":
    raise SystemExit(main())
