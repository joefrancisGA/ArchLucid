#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

project=build/compile-checks/secure-now/Api/SecureNow.Api.csproj
temp="$(mktemp -d)"
trap 'rm -rf -- "$temp"' EXIT

# Build the real three-registrar projection before trying the same project with one forbidden use.
dotnet build "$project" -c Release --nologo --tl:off

assert_compiler_rejects() {
    local probe="$1"
    local code="$2"
    local log="$temp/$probe.log"
    local pattern="(^|/)$probe\.cs\([0-9]+,[0-9]+\): error $code:"
    local errors

    if dotnet build "$project" -c Release --no-restore --nologo --tl:off \
        "-p:Tb2400Probe=$probe" >"$log" 2>&1; then
        cat "$log"
        echo "TB-2400: $probe unexpectedly compiled." >&2
        return 1
    fi

    errors="$(grep -E ': error [[:alnum:]]+:' "$log" || true)"
    if ! grep -Eq "$pattern" <<<"$errors" || grep -Eqv "$pattern" <<<"$errors"; then
        cat "$log"
        echo "TB-2400: $probe did not fail solely with its expected compiler diagnostic $code." >&2
        return 1
    fi
    echo "TB-2400: $probe rejected with $code."
}

assert_compiler_rejects AuthorityRegistration CS1061
# The facade reference is aliased and exposes no global ArchLucid namespace.
assert_compiler_rejects AuthorityOrchestration CS0400
