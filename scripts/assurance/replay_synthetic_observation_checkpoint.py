#!/usr/bin/env python3
"""Durable single-stream consumer used only by the synthetic restart assurance trial."""
import argparse
from contextlib import closing
import json
from pathlib import Path
import sqlite3
import sys


def apply(path: Path, observations: list) -> dict:
    with closing(sqlite3.connect(path, isolation_level=None)) as db:
        db.execute("CREATE TABLE IF NOT EXISTS applied (ordinal INTEGER PRIMARY KEY, "
                   "observation_id TEXT UNIQUE NOT NULL, payload TEXT NOT NULL)")
        db.execute("BEGIN IMMEDIATE")
        with db:
            start = db.execute("SELECT COALESCE(MAX(ordinal), 0) FROM applied").fetchone()[0]
            last = start
            new = []
            for item in observations:
                if not isinstance(item, dict) or set(item) != {"ordinal", "id", "change"}:
                    raise ValueError("invalid synthetic observation")
                order, key = item["ordinal"], item["id"]
                if type(order) is not int or order < 1 or not isinstance(key, str) or not key.strip():
                    raise ValueError("invalid synthetic ordinal or identity")
                canonical = json.dumps(item["change"], sort_keys=True, separators=(",", ":"))
                existing = db.execute(
                    "SELECT ordinal, observation_id, payload FROM applied WHERE observation_id=? OR ordinal=?",
                    (key, order),
                ).fetchall()
                if existing:
                    if existing != [(order, key, canonical)]:
                        raise ValueError("replayed observation conflicts with durable identity or content")
                    continue
                if order != last + 1:
                    raise ValueError("observation gap")
                db.execute("INSERT INTO applied VALUES (?, ?, ?)", (order, key, canonical))
                new.append(key)
                last = order
            return {"previousCheckpoint": start, "checkpoint": last, "applied": new}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--database", type=Path, required=True)
    args = parser.parse_args()
    try:
        print(json.dumps(apply(args.database, json.load(sys.stdin))))
    except ValueError as error:
        parser.exit(2, f"{error}\n")


if __name__ == "__main__":
    main()
