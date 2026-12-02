"""Require the exact SQL provenance cases and the authenticated download controls."""

import argparse
import re
import xml.etree.ElementTree as ET


METHODS = {
    "sql": "SqlSecurityEvidencePathRepositorySqlIntegrationTests."
    "Explanation_inventory_provenance_round_trips_only_in_the_authorized_path_scope",
    "download": "OperationalSecurityPathsControllerDownloadHttpTests."
    "Download_reuses_scoped_report_json_and_denies_foreign_project_before_provenance_read",
}
ASSESSMENT = ("SqlAuditEvidenceProjectIsolationTests."
              "Architecture_links_are_visible_only_to_owning_project_and_foreign_writes_fail")
FAMILIES = {"network", "shared-key", "tls"}


def require_results(root, lane):
    method = METHODS[lane]
    pattern = re.compile(r'(?:^|\.)' + re.escape(method) + r'\(family: "(network|shared-key|tls)"\)$')
    found = set()
    for row in root.findall(".//{*}UnitTestResult"):
        name = row.get("testName", "")
        if lane == "sql" and (name == ASSESSMENT or name.endswith("." + ASSESSMENT)):
            case = "sealed-assessment"
        elif match := pattern.search(name):
            case = match.group(1)
        elif lane == "download" and method not in name:
            continue
        else:
            raise ValueError(f"{lane}: unexpected result for an inventory or assessment case")
        if case in found or row.get("outcome") != "Passed":
            raise ValueError(f"{lane}: {case} did not produce exactly one passing result")
        found.add(case)
    expected = FAMILIES | {"sealed-assessment"} if lane == "sql" else FAMILIES
    if found != expected:
        raise ValueError(f"{lane}: missing passing cases for {', '.join(sorted(expected - found))}")
    return sorted(found)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("lane", choices=METHODS)
    parser.add_argument("trx")
    args = parser.parse_args()
    try:
        cases = require_results(ET.parse(args.trx).getroot(), args.lane)
    except (OSError, ET.ParseError, ValueError) as error:
        parser.exit(1, f"Inventory provenance results not verified: {error}\n")
    print(f"{args.lane}: passed {', '.join(cases)}")


if __name__ == "__main__":
    main()
