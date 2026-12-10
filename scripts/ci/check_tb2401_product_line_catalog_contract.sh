#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

contract="$root/docs/architecture/data/product-line-catalog-split-contract.json"
markdown="$root/docs/architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md"

if [[ ! -f "$contract" ]]; then
  echo "TB-2401: missing contract JSON: $contract" >&2
  exit 1
fi

if [[ ! -f "$markdown" ]]; then
  echo "TB-2401: missing integration contract markdown: $markdown" >&2
  exit 1
fi

python3 - "$contract" "$root" <<'PY'
import json
import sys
from pathlib import Path

contract_path = Path(sys.argv[1])
repo_root = Path(sys.argv[2])

doc = json.loads(contract_path.read_text(encoding="utf-8"))

required_top = (
    "version",
    "contractId",
    "physicalCatalogSplitAuthorized",
    "prohibitedWithoutAuthorization",
    "tableBands",
    "migrationPhases",
)
for key in required_top:
    if key not in doc:
        raise SystemExit(f"TB-2401: contract JSON missing required key: {key}")

authorized = bool(doc["physicalCatalogSplitAuthorized"])
if not isinstance(doc["physicalCatalogSplitAuthorized"], bool):
    raise SystemExit("TB-2401: physicalCatalogSplitAuthorized must be a JSON boolean")

if not authorized and doc.get("tb2401Phase") != "integration-contract":
    raise SystemExit("TB-2401: tb2401Phase must be integration-contract until physical split is authorized")

if authorized and doc.get("tb2401Phase") == "integration-contract":
    raise SystemExit("TB-2401: tb2401Phase must advance when physicalCatalogSplitAuthorized is true")

prohibited = doc["prohibitedWithoutAuthorization"]
ddl_files = prohibited.get("ddlFiles") or []
migration_roots = prohibited.get("migrationRoots") or []

if not authorized:
    for rel in ddl_files:
        path = repo_root / rel
        if path.exists():
            raise SystemExit(
                f"TB-2401: {rel} exists but physicalCatalogSplitAuthorized is false"
            )

    for rel in migration_roots:
        path = repo_root / rel
        if path.exists():
            raise SystemExit(
                f"TB-2401: {rel} exists but physicalCatalogSplitAuthorized is false"
            )

phases = doc["migrationPhases"]
for phase in phases:
    if phase.get("dualWriteFk") is True:
        raise SystemExit("TB-2401: migration plan must not authorize dual-write FK phases")

if authorized:
    print("TB-2401: contract JSON validated; physical split authorized.")
else:
    print("TB-2401: contract JSON validated; physical split not authorized (expected).")
PY

dotnet test ArchLucid.Architecture.Tests/ArchLucid.Architecture.Tests.csproj \
  --filter "FullyQualifiedName~ProductLineCatalogSplitContractTests" \
  -c Release --nologo --tl:off

echo "TB-2401: integration contract checks passed."