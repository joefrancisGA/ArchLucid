#!/usr/bin/env bash
# Parser-only preflight for existing build jobs. It does not replace the real build.
set -euo pipefail

root="$(git rev-parse --show-toplevel)"
cd "$root"
language="$1"
case "$language" in
  csharp) paths=(':(glob)**/*.cs') ;;
  typescript) paths=(':(glob)archlucid-ui/**/*.ts' ':(glob)archlucid-ui/**/*.tsx' ':(glob)archlucid-ui/**/*.mts' ':(glob)archlucid-ui/**/*.cts' ':(glob)archlucid-ui/**/*.jsx') ;;
  *) echo "Unknown source syntax lane: $language" >&2; exit 2 ;;
esac

base="$(printenv SOURCE_SYNTAX_BASE_SHA || true)"
if [[ ! "$base" =~ ^[0-9a-fA-F]{40}$ || "$base" =~ ^0+$ ]]; then
  echo "No comparable base SHA. The normal build checks still run."
  exit 0
fi
if ! git cat-file -e "$base^{commit}" 2>/dev/null; then
  if ! git fetch --quiet --no-tags --depth=1 origin "$base"; then
    echo "Base commit unavailable. The normal build checks still run."
    exit 0
  fi
fi

work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
git diff --no-ext-diff --name-only --diff-filter=ACMR -z "$base" HEAD -- "${paths[@]}" > "$work/paths"
if [[ ! -s "$work/paths" ]]; then
  echo "No changed $language sources."
  exit 0
fi

if [[ "$language" == typescript ]]; then
  node archlucid-ui/scripts/check-source-syntax.mjs < "$work/paths"
  exit
fi

cp scripts/ci/SourceSyntaxCheck.cs "$work/Program.cs"
cat > "$work/SourceSyntaxCheck.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Microsoft.CodeAnalysis" HintPath="$(MSBuildSDKsPath)/../Roslyn/bincore/Microsoft.CodeAnalysis.dll" />
    <Reference Include="Microsoft.CodeAnalysis.CSharp" HintPath="$(MSBuildSDKsPath)/../Roslyn/bincore/Microsoft.CodeAnalysis.CSharp.dll" />
  </ItemGroup>
</Project>
XML
cat > "$work/NuGet.Config" <<'XML'
<configuration>
  <packageSources><clear /></packageSources>
</configuration>
XML
dotnet build "$work/SourceSyntaxCheck.csproj" --configuration Release --configfile "$work/NuGet.Config" --nologo --verbosity quiet
dotnet "$work/bin/Release/net10.0/SourceSyntaxCheck.dll" < "$work/paths"
