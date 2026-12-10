#!/usr/bin/env python3
"""FND-197 — static disposable-catalog contract (no live SQL required)."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def main() -> int:
    securenow_ddl = ROOT / "ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql"
    inventory = ROOT / "docs/architecture/data/fnd197-securenow-operator-tables.v1.json"
    securenow_migrations = ROOT / "ArchLucid.Persistence/Migrations/SecureNow"

    if not securenow_ddl.is_file():
        print("FND-197: missing ArchLucid.SecureNow.sql", file=sys.stderr)
        return 1

    ddl_text = securenow_ddl.read_text(encoding="utf-8")
    if re.search(r"REFERENCES\s+dbo\.Runs", ddl_text, re.I):
        print("FND-197: SecureNow DDL must not FK to dbo.Runs", file=sys.stderr)
        return 1

    if re.search(r"REFERENCES\s+\[dbo\]\.\[Runs\]", ddl_text, re.I):
        print("FND-197: SecureNow DDL must not FK to dbo.Runs", file=sys.stderr)
        return 1

    inv = json.loads(inventory.read_text(encoding="utf-8"))
    bootstrap = inv.get("greenfieldBootstrapTables") or []
    for row in bootstrap:
        table = row.get("table", "")
        if table and table not in ddl_text:
            print(f"FND-197: ArchLucid.SecureNow.sql missing table {table}", file=sys.stderr)
            return 1

    securenow_scripts = sorted(securenow_migrations.glob("*.sql"))
    if not securenow_scripts:
        print("FND-197: Migrations/SecureNow has no scripts", file=sys.stderr)
        return 1

    anchor_scripts = [p for p in securenow_scripts if re.match(r"^001_.*\.sql$", p.name)]
    if len(anchor_scripts) != 1:
        names = ", ".join(p.name for p in anchor_scripts) or "(none)"
        print(
            f"FND-197: Migrations/SecureNow must have exactly one 001_* anchor; found {len(anchor_scripts)}: {names}",
            file=sys.stderr,
        )
        return 1

    disposable_integration = (
        ROOT
        / "ArchLucid.Persistence.Tests/Data/Infrastructure/Fnd197DisposableTwoCatalogSqlIntegrationTests.cs"
    )
    if not disposable_integration.is_file():
        print("FND-197: missing Fnd197DisposableTwoCatalogSqlIntegrationTests.cs", file=sys.stderr)
        return 1

    print("FND-197: disposable-catalog static contract passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())