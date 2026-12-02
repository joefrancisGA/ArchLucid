"""Check the downloaded gc-001 comparison and raw traces without touching any baseline."""

import argparse
import hashlib
import json
from pathlib import Path
from uuid import UUID


DECISION_BUCKETS = ("accepted", "required", "allowed", "preferred", "rejected")
FINDING_FIELDS = {"findingType", "engineType", "category", "severity", "enforcementTier", "classification", "policyRuleId"}


def texts(value):
    if not isinstance(value, list) or any(not isinstance(item, str) or not item.strip() for item in value):
        raise ValueError("exported Authority audit decision list is malformed")
    return sorted(value)


def guid(value):
    if not isinstance(value, str):
        raise ValueError("exported run or snapshot identifier is missing")
    value = UUID(value)
    if value.int == 0:
        raise ValueError("exported run or snapshot identifier is empty")
    return value


def read_json(raw):
    def unique_object(pairs):
        fields = {}
        for name, value in pairs:
            if name in fields:
                raise ValueError("golden evidence contains a duplicate JSON field")
            fields[name] = value
        return fields

    return json.loads(raw, object_pairs_hook=unique_object)


def ordered(items):
    return sorted(items, key=lambda item: json.dumps(item, ensure_ascii=False, sort_keys=True))


def project_audit(trace, scope):
    if not isinstance(trace, list) or any(not isinstance(row, dict) for row in trace):
        raise ValueError("exported decision traces are malformed")
    audits = [row for row in trace if row.get("kind") == 1 or "ruleAudit" in row]
    if (len(audits) != 1 or type(audits[0].get("kind")) is not int or audits[0]["kind"] != 1
            or not isinstance(audits[0].get("ruleAudit"), dict)):
        raise ValueError("export must contain exactly one Authority ruleAudit")
    audit = audits[0]["ruleAudit"]
    if (not isinstance(scope, dict) or not isinstance(scope.get("findingReferences"), list)
            or any(guid(audit.get(key)) != guid(scope.get(key))
                   for key in ("runId", "findingsSnapshotId"))):
        raise ValueError("exported Authority audit does not match its run and findings snapshot")

    by_id = {}
    for entry in scope["findingReferences"]:
        if not isinstance(entry, dict):
            raise ValueError("finding reference map is malformed")
        key, dims = entry.get("findingId"), entry.get("dimensions")
        if (not isinstance(key, str) or not key.strip() or key in by_id
                or not isinstance(dims, dict) or dims.keys() != FINDING_FIELDS):
            raise ValueError("finding reference map is malformed")
        by_id[key] = dims
    result = {key: audit.get(key) for key in ("ruleSetId", "ruleSetVersion", "ruleSetHash")}
    if any(not isinstance(value, str) or not value.strip() for value in result.values()):
        raise ValueError("exported Authority rule set is malformed")
    result["applied"] = texts(audit.get("appliedRuleIds"))
    for bucket in DECISION_BUCKETS:
        ids = texts(audit.get(f"{bucket}FindingIds"))
        if any(identifier not in by_id for identifier in ids):
            raise ValueError("exported Authority audit contains an unmapped finding reference")
        result[bucket] = ordered(by_id[identifier] for identifier in ids)

    warnings = audit.get("warnings")
    if not isinstance(warnings, list):
        raise ValueError("exported Authority warnings are malformed")
    normalized = []
    for warning in warnings:
        if (not isinstance(warning, dict) or not isinstance(warning.get("ruleId"), str)
                or not warning["ruleId"].strip() or not isinstance(warning.get("severity"), str)):
            raise ValueError("exported Authority warning is malformed")
        normalized.append(dict(ruleId=warning["ruleId"], severity=warning["severity"],
                               fields=texts(warning.get("missingFieldPaths"))))
    result["warnings"] = ordered(normalized)
    return result


def comparable(projection):
    if not isinstance(projection, dict) or any(not isinstance(projection.get(key), list)
            for key in (*DECISION_BUCKETS, "warnings", "applied")):
        raise ValueError("the recorded decision projection is incomplete")
    return {
        **projection,
        **{key: ordered(projection[key]) for key in (*DECISION_BUCKETS, "warnings")},
        "applied": texts(projection.get("applied")),
    }


def verify(folder):
    report = read_json((folder / "gc-001-fresh-comparison.json").read_bytes())
    if (not isinstance(report, dict) or report.get("caseId") != "gc-001"
            or report.get("purpose") != "current-build-only"
            or report.get("historicalDecisionEquivalence") != "not_established"):
        raise ValueError("comparison is not the fresh gc-001 rehearsal")

    digests = []
    exported = []
    for suffix, key in (("a", "firstSha256"), ("b", "secondSha256")):
        raw = (folder / f"gc-001-fresh-{suffix}.json").read_bytes()
        digest = hashlib.sha256(raw).hexdigest().upper()
        if not raw or digest != report.get(key):
            raise ValueError(f"trace {suffix} is empty or does not match its recorded hash")
        digests.append(digest)
        exported.append(read_json(raw))
    if digests[0] == digests[1]:
        raise ValueError("the rehearsal supplied the same export twice")

    first = comparable(report.get("firstDecisions"))
    second = comparable(report.get("secondDecisions"))
    if report.get("matches") is not True or first != second:
        raise ValueError("the fresh decision projections do not match")
    scopes = (report.get("firstScope"), report.get("secondScope"))
    for name, trace, expected, scope in zip(("first", "second"), exported, (first, second), scopes, strict=True):
        if project_audit(trace, scope) != expected:
            raise ValueError(f"the {name} export does not match its decision projection")
    if any(guid(scopes[0][key]) == guid(scopes[1][key]) for key in ("runId", "findingsSnapshotId")):
        raise ValueError("the fresh pair must reference distinct runs and findings snapshots")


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
