#!/usr/bin/env python3
"""Classify PR changed paths into CI lanes (OpenAPI, .NET corset, Terraform, inventory diagrams).

Used by ci.yml so docs/UI-only PRs skip expensive .NET/OpenAPI/Terraform work while
required check *jobs* still run and report success (soft-skip inside the job).
"""

from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

# Align with .github/workflows/openapi-snapshot-refresh.yml + pre-push OpenAPI filter.
OPENAPI_PREFIXES: tuple[str, ...] = (
    "ArchLucid.Api/",
    "ArchLucid.Api.Tests/",
    "ArchLucid.Api.Client/",
    "ArchLucid.Application/",
    "ArchLucid.ArtifactSynthesis/",
    "ArchLucid.ContextIngestion/",
    "ArchLucid.Contracts/",
    "ArchLucid.Core/",
    "ArchLucid.Decisioning/",
    "ArchLucid.KnowledgeGraph/",
    "ArchLucid.Mcp/",
    "ArchLucid.Provenance/",
    "ArchLucid.Retrieval/",
    "ArchLucid.Host.Composition/",
    "ArchLucid.Host.Core/",
    "ArchLucid.Persistence/",
    "ArchLucid.Persistence.Integration/",
    "ArchLucid.Persistence.Runtime/",
    "ArchLucid.AgentRuntime/",
    "ArchLucid.Capabilities.Cost/",
    "schemas/",
    # Split UI OpenAPI types: keep OpenAPI/.NET lanes on when generated types
    # change so assert_api_types_in_sync still runs in the corset.
    "archlucid-ui/src/lib/api-types/",
)

OPENAPI_EXACT_FILES: frozenset[str] = frozenset(
    {
        "Directory.Build.props",
        "Directory.Build.targets",
        "Directory.Packages.props",
        "global.json",
        "archlucid-ui/src/lib/api-types.generated.ts",
        "archlucid-ui/package.json",
        "archlucid-ui/package-lock.json",
    }
)

# CI / packaging changes must keep full lanes on (self-test the workflow).
FORCE_ALL_PREFIXES: tuple[str, ...] = (
    ".github/workflows/",
    ".github/actions/",
    "scripts/ci/",
)

FORCE_ALL_EXACT_FILES: frozenset[str] = frozenset(
    {
        "ArchLucid.sln",
        ".editorconfig",
        "global.json",
        "Directory.Build.props",
        "Directory.Build.targets",
        "Directory.Packages.props",
    }
)

TERRAFORM_PREFIXES: tuple[str, ...] = (
    "infra/",
    "deploy/hosted-prod-terraform/",
)

TERRAFORM_EXACT_FILES: frozenset[str] = frozenset(
    {
        "deploy/archlucid.stack.example.yaml",
    }
)

# Inventory diagram human-layout ratchet (IDH-03). PR job ui-playwright-infra-diagrams-layout.
INFRA_DIAGRAMS_LAYOUT_PREFIXES: tuple[str, ...] = (
    "ArchLucid.ArtifactSynthesis/",
)

INFRA_DIAGRAMS_LAYOUT_EXACT_FILES: frozenset[str] = frozenset(
    {
        "archlucid-ui/e2e/infra-diagrams-layout.mock.spec.ts",
        "archlucid-ui/e2e/fixtures/infra-diagrams-mermaid.ts",
        "archlucid-ui/src/lib/help/help-mermaid.ts",
        "archlucid-ui/src/lib/architecture/architecture-diagram-mermaid-config.ts",
        "archlucid-ui/src/components/architecture/ArchitectureDiagramViewer.tsx",
    }
)

# FND satellite proofs moved from standalone pull_request workflows into ci.yml path lanes.
FND167_RECONCILIATION_EXACT_FILES: frozenset[str] = frozenset(
    {
        "scripts/ci/ui_unit_vitest_inventory.py",
        "scripts/ci/fast_core_corset_inventory.py",
        "scripts/ci/vstest_trx_summary.py",
        "scripts/ci/reconcile_test_scope.py",
        "scripts/ci/test_runner_scopes.v1.json",
        "scripts/ci/test_scope_quarantines.v1.json",
        "scripts/ci/ui_unit_vitest_shards.json",
        "scripts/ci/fast_core_corset_shards.json",
        "scripts/ci/tests/test_test_runner_reconciliation.py",
        "scripts/ci/tests/test_ui_unit_vitest_shards.py",
        ".github/workflows/fnd167-test-governance-reconciliation.yml",
    }
)

FND195_REGISTRY_PREFIXES: tuple[str, ...] = (
    "ArchLucid.Architecture.Tests/ModularDeployment/",
)

FND195_REGISTRY_EXACT_FILES: frozenset[str] = frozenset(
    {
        "docs/architecture/data/replaceable-unit-registry.v1.json",
        "docs/architecture/MODULAR_DEPLOYMENT_REVIEW.md",
        "scripts/tests/test_fnd195_engineering_closeout_smoke.py",
        ".github/workflows/fnd195-replaceable-unit-registry.yml",
    }
)

FND199_HOSTING_LEAVES_PREFIXES: tuple[str, ...] = (
    "ArchLucid.Core/Hosting/",
    "ArchLucid.Host.Core/Startup/Validation/",
    "ArchLucid.Architecture.Tests/ModularDeployment/",
    "ArchLucid.Host.Core.Tests/Startup/Validation/",
)

FND199_HOSTING_LEAVES_EXACT_FILES: frozenset[str] = frozenset(
    {
        "docs/architecture/data/hosting-mode-terraform-leaves.v1.json",
        "infra/apply-saas.ps1",
        "scripts/ci/validate_hosting_mode_terraform_leaves.py",
        "scripts/ci/check_fnd199_hosting_mode_terraform_leaves.sh",
        "scripts/tests/test_hosting_mode_terraform_leaves.py",
        "ArchLucid.Architecture.Tests/ModularDeployment/Fnd199HostingModeTerraformLeavesTests.cs",
        "ArchLucid.Host.Core.Tests/Startup/Validation/HostingModeTerraformLeafBindingRulesTests.cs",
        ".github/workflows/fnd199-hosting-mode-terraform-leaves.yml",
    }
)

FND240_PLATFORM_AI_PREFIXES: tuple[str, ...] = (
    "ArchLucid.Core/InfraEvidence/",
    "ArchLucid.Core.Tests/InfraEvidence/",
    "ArchLucid.Integrations.AzureExtractor/",
    "ArchLucid.Application/InfraEvidence/",
    "ArchLucid.Application.Tests/",
    "ArchLucid.Host.Composition/",
    "ArchLucid.Host.Composition.Tests/",
)

FND240_PLATFORM_AI_EXACT_FILES: frozenset[str] = frozenset(
    {
        "infra/terraform/prod/main.tf",
        "scripts/ci/check_buyer_claim_drift.py",
        "scripts/tests/test_fnd240_ai_account_key_conversion_smoke.py",
        "scripts/tests/test_fnd238_platform_llm_threat_self_assessment_smoke.py",
        "docs/assurance/FND236_FND240_ENGINEERING_CLOSEOUT.md",
        "docs/assurance/FND238_ENGINEERING_CLOSEOUT.md",
        "docs/security/PLATFORM_LLM_THREAT_SELF_ASSESSMENT.md",
        "docs/architecture/AI_SECURITY_MARKET_RESPONSE_FND_PLAN.md",
        ".github/workflows/fnd236-fnd240-platform-ai-hardening.yml",
    }
)

# These exact files sit under FORCE_ALL prefixes. They own a narrow lane and must not
# turn every other lane on.
DEDICATED_LANE_EXACT_FILES: frozenset[str] = frozenset(
    FND167_RECONCILIATION_EXACT_FILES
    | FND195_REGISTRY_EXACT_FILES
    | FND199_HOSTING_LEAVES_EXACT_FILES
    | FND240_PLATFORM_AI_EXACT_FILES
)


def repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def normalize_git_path(path: str) -> str:
    return path.strip().replace("\\", "/")


def git_diff_name_only(base_ref: str, root: Path) -> list[str]:
    try:
        completed = subprocess.run(
            ["git", "diff", "--name-only", f"{base_ref}...HEAD"],
            cwd=root,
            capture_output=True,
            text=True,
            check=False,
        )
    except OSError:
        return []

    if completed.returncode != 0:
        return []

    return [normalize_git_path(line) for line in completed.stdout.splitlines() if line.strip()]


def path_matches_force_all(path: str) -> bool:
    normalized = normalize_git_path(path)

    if normalized in DEDICATED_LANE_EXACT_FILES:
        return False

    if normalized in FORCE_ALL_EXACT_FILES:
        return True

    for prefix in FORCE_ALL_PREFIXES:
        if normalized.startswith(prefix):
            return True

    return False


def path_matches_openapi(path: str) -> bool:
    normalized = normalize_git_path(path)

    if normalized in OPENAPI_EXACT_FILES:
        return True

    for prefix in OPENAPI_PREFIXES:
        if normalized.startswith(prefix):
            return True

    return False


def path_matches_dotnet(path: str) -> bool:
    normalized = normalize_git_path(path)

    if path_matches_openapi(normalized):
        return True

    if normalized.endswith(".sln") or normalized.endswith(".slnf"):
        return True

    if normalized.startswith("ArchLucid."):
        return True

    if normalized.startswith("templates/archlucid-finding-engine/"):
        return True

    return False


def path_matches_terraform(path: str) -> bool:
    normalized = normalize_git_path(path)

    if normalized in TERRAFORM_EXACT_FILES:
        return True

    for prefix in TERRAFORM_PREFIXES:
        if normalized.startswith(prefix):
            return True

    return False


def path_matches_infra_diagrams_layout(path: str) -> bool:
    normalized = normalize_git_path(path)

    if normalized in INFRA_DIAGRAMS_LAYOUT_EXACT_FILES:
        return True

    for prefix in INFRA_DIAGRAMS_LAYOUT_PREFIXES:
        if normalized.startswith(prefix):
            return True

    return False


def _path_matches_prefix_or_exact(
    path: str,
    *,
    prefixes: tuple[str, ...],
    exact_files: frozenset[str],
) -> bool:
    normalized = normalize_git_path(path)

    if normalized in exact_files:
        return True

    for prefix in prefixes:
        if normalized.startswith(prefix):
            return True

    return False


def path_matches_fnd167_reconciliation(path: str) -> bool:
    return _path_matches_prefix_or_exact(
        path,
        prefixes=(),
        exact_files=FND167_RECONCILIATION_EXACT_FILES,
    )


def path_matches_fnd195_registry(path: str) -> bool:
    return _path_matches_prefix_or_exact(
        path,
        prefixes=FND195_REGISTRY_PREFIXES,
        exact_files=FND195_REGISTRY_EXACT_FILES,
    )


def path_matches_fnd199_hosting_leaves(path: str) -> bool:
    return _path_matches_prefix_or_exact(
        path,
        prefixes=FND199_HOSTING_LEAVES_PREFIXES,
        exact_files=FND199_HOSTING_LEAVES_EXACT_FILES,
    )


def path_matches_fnd240_platform_ai_hardening(path: str) -> bool:
    return _path_matches_prefix_or_exact(
        path,
        prefixes=FND240_PLATFORM_AI_PREFIXES,
        exact_files=FND240_PLATFORM_AI_EXACT_FILES,
    )


def classify_paths(changed_paths: list[str]) -> dict[str, object]:
    """Return lane flags. Empty/unknown diffs fail open (run all lanes)."""
    normalized = [normalize_git_path(path) for path in changed_paths if path.strip()]

    if not normalized:
        return {
            "run_openapi": True,
            "run_dotnet": True,
            "run_terraform": True,
            "run_infra_diagrams_layout": True,
            "run_fnd167_reconciliation": True,
            "run_fnd195_registry": True,
            "run_fnd199_hosting_leaves": True,
            "run_fnd240_platform_ai_hardening": True,
            "force_all": True,
            "reason": "empty_or_unknown_diff_fail_open",
            "matched_openapi": [],
            "matched_dotnet": [],
            "matched_terraform": [],
            "matched_infra_diagrams_layout": [],
            "matched_fnd167_reconciliation": [],
            "matched_fnd195_registry": [],
            "matched_fnd199_hosting_leaves": [],
            "matched_fnd240_platform_ai_hardening": [],
        }

    force_all = any(path_matches_force_all(path) for path in normalized)

    if force_all:
        return {
            "run_openapi": True,
            "run_dotnet": True,
            "run_terraform": True,
            "run_infra_diagrams_layout": True,
            "run_fnd167_reconciliation": True,
            "run_fnd195_registry": True,
            "run_fnd199_hosting_leaves": True,
            "run_fnd240_platform_ai_hardening": True,
            "force_all": True,
            "reason": "ci_or_packaging_paths",
            "matched_openapi": sorted({path for path in normalized if path_matches_openapi(path)}),
            "matched_dotnet": sorted({path for path in normalized if path_matches_dotnet(path)}),
            "matched_terraform": sorted({path for path in normalized if path_matches_terraform(path)}),
            "matched_infra_diagrams_layout": sorted(
                {path for path in normalized if path_matches_infra_diagrams_layout(path)}
            ),
            "matched_fnd167_reconciliation": sorted(
                {path for path in normalized if path_matches_fnd167_reconciliation(path)}
            ),
            "matched_fnd195_registry": sorted(
                {path for path in normalized if path_matches_fnd195_registry(path)}
            ),
            "matched_fnd199_hosting_leaves": sorted(
                {path for path in normalized if path_matches_fnd199_hosting_leaves(path)}
            ),
            "matched_fnd240_platform_ai_hardening": sorted(
                {path for path in normalized if path_matches_fnd240_platform_ai_hardening(path)}
            ),
        }

    matched_openapi = sorted({path for path in normalized if path_matches_openapi(path)})
    matched_dotnet = sorted({path for path in normalized if path_matches_dotnet(path)})
    matched_terraform = sorted({path for path in normalized if path_matches_terraform(path)})
    matched_infra_diagrams_layout = sorted(
        {path for path in normalized if path_matches_infra_diagrams_layout(path)}
    )
    matched_fnd167_reconciliation = sorted(
        {path for path in normalized if path_matches_fnd167_reconciliation(path)}
    )
    matched_fnd195_registry = sorted(
        {path for path in normalized if path_matches_fnd195_registry(path)}
    )
    matched_fnd199_hosting_leaves = sorted(
        {path for path in normalized if path_matches_fnd199_hosting_leaves(path)}
    )
    matched_fnd240_platform_ai_hardening = sorted(
        {path for path in normalized if path_matches_fnd240_platform_ai_hardening(path)}
    )

    return {
        "run_openapi": len(matched_openapi) > 0,
        "run_dotnet": len(matched_dotnet) > 0,
        "run_terraform": len(matched_terraform) > 0,
        "run_infra_diagrams_layout": len(matched_infra_diagrams_layout) > 0,
        "run_fnd167_reconciliation": len(matched_fnd167_reconciliation) > 0,
        "run_fnd195_registry": len(matched_fnd195_registry) > 0,
        "run_fnd199_hosting_leaves": len(matched_fnd199_hosting_leaves) > 0,
        "run_fnd240_platform_ai_hardening": len(matched_fnd240_platform_ai_hardening) > 0,
        "force_all": False,
        "reason": "path_lanes",
        "matched_openapi": matched_openapi,
        "matched_dotnet": matched_dotnet,
        "matched_terraform": matched_terraform,
        "matched_infra_diagrams_layout": matched_infra_diagrams_layout,
        "matched_fnd167_reconciliation": matched_fnd167_reconciliation,
        "matched_fnd195_registry": matched_fnd195_registry,
        "matched_fnd199_hosting_leaves": matched_fnd199_hosting_leaves,
        "matched_fnd240_platform_ai_hardening": matched_fnd240_platform_ai_hardening,
    }


def detect_ci_path_lanes(
    *,
    base_ref: str,
    event_name: str,
    root: Path | None = None,
) -> dict[str, object]:
    """Classify lanes for the current CI event."""
    root_path = root or repo_root()

    if event_name == "merge_group":
        return {
            "schema": "archlucid.ci-path-lanes.v1",
            "generatedUtc": datetime.now(timezone.utc).isoformat(),
            "baseRef": base_ref,
            "eventName": event_name,
            "run_openapi": True,
            "run_dotnet": True,
            "run_terraform": True,
            "run_infra_diagrams_layout": True,
            "run_fnd167_reconciliation": True,
            "run_fnd195_registry": True,
            "run_fnd199_hosting_leaves": True,
            "run_fnd240_platform_ai_hardening": True,
            "force_all": True,
            "reason": "merge_group_semantic_conflict_guard",
            "changedPaths": [],
            "matched_openapi": [],
            "matched_dotnet": [],
            "matched_terraform": [],
            "matched_infra_diagrams_layout": [],
            "matched_fnd167_reconciliation": [],
            "matched_fnd195_registry": [],
            "matched_fnd199_hosting_leaves": [],
            "matched_fnd240_platform_ai_hardening": [],
        }

    if event_name != "pull_request":
        return {
            "schema": "archlucid.ci-path-lanes.v1",
            "generatedUtc": datetime.now(timezone.utc).isoformat(),
            "baseRef": base_ref,
            "eventName": event_name,
            "run_openapi": True,
            "run_dotnet": True,
            "run_terraform": True,
            "run_infra_diagrams_layout": True,
            "run_fnd167_reconciliation": True,
            "run_fnd195_registry": True,
            "run_fnd199_hosting_leaves": True,
            "run_fnd240_platform_ai_hardening": True,
            "force_all": True,
            "reason": "non_pull_request_full_lanes",
            "changedPaths": [],
            "matched_openapi": [],
            "matched_dotnet": [],
            "matched_terraform": [],
            "matched_infra_diagrams_layout": [],
            "matched_fnd167_reconciliation": [],
            "matched_fnd195_registry": [],
            "matched_fnd199_hosting_leaves": [],
            "matched_fnd240_platform_ai_hardening": [],
        }

    changed = git_diff_name_only(base_ref, root_path)
    lanes = classify_paths(changed)

    return {
        "schema": "archlucid.ci-path-lanes.v1",
        "generatedUtc": datetime.now(timezone.utc).isoformat(),
        "baseRef": base_ref,
        "eventName": event_name,
        "changedPaths": changed,
        **lanes,
    }


def write_github_output(payload: dict[str, object], output_path: Path | None = None) -> None:
    path = output_path

    if path is None:
        output_path_env = os.environ.get("GITHUB_OUTPUT", "").strip()
        path = Path(output_path_env) if output_path_env else None

    if path is None:
        return

    if not path.parent.exists():
        return

    def flag(name: str) -> str:
        return "true" if payload.get(name) else "false"

    lines = [
        f"run_openapi={flag('run_openapi')}",
        f"run_dotnet={flag('run_dotnet')}",
        f"run_terraform={flag('run_terraform')}",
        f"run_infra_diagrams_layout={flag('run_infra_diagrams_layout')}",
        f"run_fnd167_reconciliation={flag('run_fnd167_reconciliation')}",
        f"run_fnd195_registry={flag('run_fnd195_registry')}",
        f"run_fnd199_hosting_leaves={flag('run_fnd199_hosting_leaves')}",
        f"run_fnd240_platform_ai_hardening={flag('run_fnd240_platform_ai_hardening')}",
        f"force_all={flag('force_all')}",
        f"reason={payload.get('reason', '')}",
    ]
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--base-ref",
        default="origin/master",
        help="Git base ref for pull_request comparison.",
    )
    parser.add_argument(
        "--event-name",
        default=os.environ.get("GITHUB_EVENT_NAME", "pull_request"),
        help="GitHub event name (non-pull_request forces all lanes).",
    )
    parser.add_argument("--json-out", type=Path, default=None)
    parser.add_argument(
        "--write-github-output",
        action="store_true",
        help="Write run_* flags to GITHUB_OUTPUT when present.",
    )
    args = parser.parse_args(argv)

    payload = detect_ci_path_lanes(base_ref=args.base_ref, event_name=args.event_name)

    if args.json_out is not None:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")

    if args.write_github_output:
        write_github_output(payload)

    print(
        "ci-path-lanes:"
        f" openapi={payload.get('run_openapi')}"
        f" dotnet={payload.get('run_dotnet')}"
        f" terraform={payload.get('run_terraform')}"
        f" infra_diagrams_layout={payload.get('run_infra_diagrams_layout')}"
        f" fnd167={payload.get('run_fnd167_reconciliation')}"
        f" fnd195={payload.get('run_fnd195_registry')}"
        f" fnd199={payload.get('run_fnd199_hosting_leaves')}"
        f" fnd240={payload.get('run_fnd240_platform_ai_hardening')}"
        f" reason={payload.get('reason')}"
    )

    return 0


if __name__ == "__main__":
    sys.exit(main())
