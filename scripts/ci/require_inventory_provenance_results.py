"""Require a passing TRX result for each of the three FND-070 inventory families."""

import argparse
import re
import xml.etree.ElementTree as ET


METHODS = {
    "sql": "SqlSecurityEvidencePathRepositorySqlIntegrationTests."
    "Explanation_inventory_provenance_round_trips_only_in_the_authorized_path_scope",
    "download": "OperationalSecurityPathsControllerDownloadHttpTests."
    "Download_reuses_scoped_report_json_and_denies_foreign_project_before_provenance_read",
}
FAMILIES = {"network", "shared-key", "tls"}


def require_results(root, lane):
    method = METHODS[lane]
    pattern = re.compile(r'(?:^|\.)' + re.escape(method) + r'\(family: "(network|shared-key|tls)"\)$')
    found = set()
    for row in root.findall(".//{*}UnitTestResult"):
        name = row.get("testName", "")
        if method not in name:
            continue
        match = pattern.search(name)
        if match is None:
            raise ValueError(f"{lane}: unexpected result for a required inventory case")
        family = match.group(1)
        if family in found or row.get("outcome") != "Passed":
            raise ValueError(f"{lane}: {family} did not produce exactly one passing result")
        found.add(family)
    if found != FAMILIES:
        raise ValueError(f"{lane}: missing passing cases for {', '.join(sorted(FAMILIES - found))}")
    return sorted(found)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("lane", choices=METHODS)
    parser.add_argument("trx")
    args = parser.parse_args()
    try:
        families = require_results(ET.parse(args.trx).getroot(), args.lane)
    except (OSError, ET.ParseError, ValueError) as error:
        parser.exit(1, f"Inventory provenance results not verified: {error}\n")
    print(f"{args.lane}: passed {', '.join(families)}")


if __name__ == "__main__":
    main()
