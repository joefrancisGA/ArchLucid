#!/usr/bin/env bash
# FND-197 phase 3: live disposable two-catalog SQL integration proof (requires reachable SQL Server).
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

: "${FND197_SQL_PASSWORD:?Set FND197_SQL_PASSWORD}"

export SA_PASSWORD="${FND197_SQL_PASSWORD}"
export ARCHLUCID_SQL_TEST="Server=127.0.0.1,1433;Database=master;User Id=sa;Password=${FND197_SQL_PASSWORD};Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;MultipleActiveResultSets=True"

bash scripts/ci/wait-for-sqlserver.sh

dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  -c Release -p:NuGetAudit=false \
  --filter "FullyQualifiedName~Fnd197DisposableTwoCatalogSqlIntegrationTests" \
  --nologo --tl:off