"""Check the downloaded gc-001 comparison and raw traces without touching any baseline."""

import argparse
import hashlib
import json
from pathlib import Path


def verify(folder):
    report = json.loads((folder / "gc-001-fresh-comparison.json").read_bytes())
    if (not isinstance(report, dict) or report.get("caseId") != "gc-001"
            or report.get("purpose") != "current-build-only"
            or report.get("historicalDecisionEquivalence") != "not_established"):
        raise ValueError("comparison is not the fresh gc-001 rehearsal")

    digests = []
    for suffix, key in (("a", "firstSha256"), ("b", "secondSha256")):
        raw = (folder / f"gc-001-fresh-{suffix}.json").read_bytes()
        trace = json.loads(raw)
        digest = hashlib.sha256(raw).hexdigest().upper()
        if not trace or digest != report.get(key):
            raise ValueError(f"trace {suffix} is empty or does not match its recorded hash")
        digests.append(digest)
    if digests[0] == digests[1]:
        raise ValueError("the rehearsal supplied the same export twice")

    required_arrays = ("applied", "accepted", "required", "allowed", "preferred", "rejected", "warnings")
    for key in ("firstDecisions", "secondDecisions"):
        decisions = report.get(key)
        if (not isinstance(decisions, dict) or not isinstance(decisions.get("ruleSetHash"), str)
                or not decisions["ruleSetHash"].strip()
                or any(not isinstance(decisions.get(bucket), list) for bucket in required_arrays)):
            raise ValueError("the recorded decision projection is incomplete")
    if report.get("matches") is not True or report["firstDecisions"] != report["secondDecisions"]:
        raise ValueError("the fresh decision projections do not match")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    args = parser.parse_args()
    try:
        verify(args.folder)
    except (OSError, ValueError):
        # Avoid echoing file paths or JSON content from downloaded artifacts.
        parser.exit(1, "Fresh golden evidence is missing, malformed, or does not match.\n")
    print("Fresh gc-001 trace hashes and current decision projection match. Historical equivalence remains unproven.")


if __name__ == "__main__":
    main()
