#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$REPO_ROOT"

export PATH="${HOME}/.dotnet:${PATH:-}"

python3 scripts/ci/validate_hosting_mode_terraform_leaves.py --sync-only
python3 scripts/tests/test_hosting_mode_terraform_leaves.py
python3 scripts/tests/test_fnd199_engineering_closeout_smoke.py

dotnet test ArchLucid.Architecture.Tests/ArchLucid.Architecture.Tests.csproj \
  --filter "FullyQualifiedName~Fnd199HostingModeTerraformLeavesTests"

dotnet test ArchLucid.Host.Core.Tests/ArchLucid.Host.Core.Tests.csproj \
  --filter "FullyQualifiedName~HostingModeTerraformLeafBindingRulesTests"

echo "OK: FND-199 hosting-mode Terraform leaves checks passed."