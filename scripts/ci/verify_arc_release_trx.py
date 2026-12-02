#!/usr/bin/env python3
"""Verify a nonempty TRX and the exact counts of named scoped regressions."""
import argparse
from pathlib import Path
import xml.etree.ElementTree as ET


def verify(report, required):
    rows = ET.parse(report).findall(".//{*}UnitTestResult")
    if not rows or any(row.get("outcome") != "Passed" for row in rows):
        raise ValueError("expected a nonempty result set with no failures or skips")
    names = [row.attrib["testName"] for row in rows]
    for spec in required:
        token, separator, expected = spec.rpartition(":")
        if not token or not separator or not expected.isascii() or not expected.isdecimal() or int(expected) < 1:
            raise ValueError("expected a nonempty test-name token and positive count")
        matched = [name for name in names if token in name]
        if len(matched) != int(expected) or len(matched) != len(set(matched)):
            raise ValueError(f"{token}: expected {expected} distinct passes, got {len(matched)} rows")
    return len(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trx", type=Path)
    parser.add_argument("case_count", nargs="+")
    args = parser.parse_args()
    try:
        count = verify(args.trx, args.case_count)
    except (OSError, ET.ParseError, KeyError, ValueError) as error:
        parser.exit(1, f"Invalid focused release verdict: {error}\n")
    print(f"Verified {count} passing results and all expected case counts.")


if __name__ == "__main__":
    main()
