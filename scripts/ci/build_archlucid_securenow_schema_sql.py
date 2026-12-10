"""Emit ArchLucid.SecureNow.sql from the SecureNow forward migration band (FND-197)."""

from __future__ import annotations

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "docs/architecture/data/product-line-catalog-securenow-tables.v1.json"
MIGRATIONS = ROOT / "ArchLucid.Persistence" / "Migrations"
OUT = ROOT / "ArchLucid.Persistence" / "Scripts" / "ArchLucid.SecureNow.sql"

FK_LINE = re.compile(r"^\s*(CONSTRAINT\s+\S+\s+)?FOREIGN\s+KEY\b", re.IGNORECASE)
REFERENCES_EXTERNAL = re.compile(
    r"REFERENCES\s+dbo\.(Runs|AzureInventorySnapshots|AzureInventoryBaselines)\b",
    re.IGNORECASE,
)

HEADER = """/*
  ArchLucid.SecureNow.sql

  GENERATED FILE — DO NOT EDIT BY HAND. Regenerate after SecureNow-band forward migrations change:
    python scripts/ci/build_archlucid_securenow_schema_sql.py

  Product-line operator catalog (TB-2401 / FND-197). Cross-catalog foreign keys are stripped;
  correlators (SnapshotId, RunId, TenantId) remain logical keys only.
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

"""


def load_manifest() -> dict:
    return json.loads(MANIFEST.read_text(encoding="utf-8"))


def strip_cross_catalog_fk_lines(sql_text: str, prohibited_targets: list[str]) -> str:
    """Remove FK definitions that reference architecture/shared tables."""
    lines: list[str] = []
    skip_until_comma_or_close = False

    for line in sql_text.splitlines():
        if REFERENCES_EXTERNAL.search(line):
            skip_until_comma_or_close = True
            continue

        if skip_until_comma_or_close:
            if line.strip().endswith(",") or line.strip().endswith(");"):
                skip_until_comma_or_close = False

            continue

        if FK_LINE.match(line) and any(
            f"dbo.{target}" in line for target in prohibited_targets
        ):
            skip_until_comma_or_close = True
            continue

        lines.append(line)

    return "\n".join(lines)


def main() -> None:
    manifest = load_manifest()
    migration_files = manifest["forwardMigrationsInArchitectureCatalogJournal"]
    prohibited = [
        target.replace("dbo.", "") for target in manifest["prohibitedCrossCatalogForeignKeyTargets"]
    ]

    securenow_only = MIGRATIONS / "SecureNow"
    chunks: list[str] = [HEADER]

    for extra in sorted(securenow_only.glob("*.sql")):
        if extra.name.startswith("001_"):
            continue

        body = extra.read_text(encoding="utf-8")
        chunks.append(f"/* --- from SecureNow/{extra.name} --- */\n")
        chunks.append(strip_cross_catalog_fk_lines(body, prohibited))
        chunks.append("\nGO\n\n")

    for name in migration_files:
        path = MIGRATIONS / name
        if not path.is_file():
            raise SystemExit(f"Missing SecureNow-band migration: {path}")

        body = path.read_text(encoding="utf-8")
        chunks.append(f"/* --- from {name} --- */\n")
        chunks.append(strip_cross_catalog_fk_lines(body, prohibited))
        if not body.endswith("\n"):
            chunks.append("\n")
        chunks.append("\nGO\n\n")

    OUT.write_text("".join(chunks), encoding="utf-8")
    print(f"Wrote {OUT.relative_to(ROOT)} ({OUT.stat().st_size} bytes)")


if __name__ == "__main__":
    main()