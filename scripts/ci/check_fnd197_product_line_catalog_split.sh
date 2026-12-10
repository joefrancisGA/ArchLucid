#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

bash scripts/ci/check_tb2401_product_line_catalog_contract.sh
python3 scripts/ci/build_archlucid_securenow_schema_sql.py

dotnet test ArchLucid.Architecture.Tests/ArchLucid.Architecture.Tests.csproj \
  --filter "FullyQualifiedName~Fnd197ProductLineCatalogSplitTests" \
  -c Release --nologo --tl:off

dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter "FullyQualifiedName~SqlMigrationPlanesTests|FullyQualifiedName~Fnd197DisposableTwoCatalogSqlIntegrationTests" \
  -c Release --nologo --tl:off

python3 scripts/tests/test_fnd197_engineering_closeout_smoke.py

echo "FND-197: product-line catalog split checks passed."