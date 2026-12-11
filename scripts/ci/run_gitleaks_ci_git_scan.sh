#!/usr/bin/env bash
# Tier-0 CI secret scan: gitleaks over commits reachable from the branch under test only.
# fetch-depth: 0 still advertises other remote tips; unrestricted `gitleaks git` scans every ref
# and RC/manual CI fails on master-only fixture commits. See docs/engineering/BUILD.md.
set -euo pipefail

repo_root="$(git rev-parse --show-toplevel)"
cd "$repo_root"

version="${GITLEAKS_VERSION:-8.30.1}"
gitleaks_bin="$(command -v gitleaks || true)"
if [[ -z "$gitleaks_bin" ]]; then
  install_dir="/tmp/gitleaks-${version}"
  gitleaks_bin="${install_dir}/gitleaks"
  if [[ ! -x "$gitleaks_bin" ]]; then
    mkdir -p "$install_dir"
    curl -fsSL "https://github.com/gitleaks/gitleaks/releases/download/v${version}/gitleaks_${version}_linux_x64.tar.gz" \
      | tar -xzf - -C "$install_dir" gitleaks
    chmod +x "$gitleaks_bin"
  fi
fi

ref_name="${GITHUB_REF_NAME:-}"
if [[ -z "$ref_name" ]]; then
  echo "::error::GITHUB_REF_NAME is required for scoped gitleaks CI scan" >&2
  exit 1
fi

remote_ref="origin/${ref_name}"
if ! git rev-parse --verify "${remote_ref}^{commit}" >/dev/null 2>&1; then
  if ! git rev-parse --verify "${ref_name}^{commit}" >/dev/null 2>&1; then
    echo "::error::Cannot resolve branch ref for gitleaks (tried ${remote_ref} and ${ref_name})" >&2
    exit 1
  fi

  remote_ref="$ref_name"
fi

echo "gitleaks CI scan: log-opts=${remote_ref} (branch ${ref_name} only; not all remote tips)"

exec "$gitleaks_bin" git \
  --config "${repo_root}/.gitleaks.toml" \
  --verbose \
  --redact=100 \
  --report-format sarif \
  --report-path /tmp/gitleaks.sarif \
  --log-opts="${remote_ref}" \
  "$repo_root"