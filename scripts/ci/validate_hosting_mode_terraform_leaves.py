#!/usr/bin/env python3
"""FND-199: validate hosting-mode Terraform leaf declarations and plan roots."""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path


def _repo_root() -> Path:
    return Path(__file__).resolve().parent.parent.parent


def _read_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def _paths_from_ps1_array(content: str, marker: str) -> list[str]:
    lines = content.splitlines()
    start = -1
    for i, line in enumerate(lines):
        if marker in line and "@(" in line:
            start = i + 1
            break
    if start < 0:
        raise ValueError(f"Could not find array start for marker {marker!r}")

    out: list[str] = []
    for j in range(start, len(lines)):
        line = lines[j].strip()
        if line.startswith(")"):
            break
        m = re.match(r'^"([^"]+)"\s*,?\s*$', line)
        if m:
            out.append(m.group(1))
    return out


def _collect_sync_errors(root: Path, document: dict) -> list[str]:
    errors: list[str] = []
    apply_ps1 = (root / "infra" / "apply-saas.ps1").read_text(encoding="utf-8")
    hosted = document["hostingModes"]["ArchLucidHosted"]
    foundation = _paths_from_ps1_array(apply_ps1, "$foundationWaveLeaves")
    platform = _paths_from_ps1_array(apply_ps1, "$platformWaveLeaves")
    app_wave = _paths_from_ps1_array(apply_ps1, "$appWaveLeaves")
    wave_leaves = foundation + platform + app_wave
    optional = hosted.get("optionalLeaves") or []
    expected_required = [p for p in wave_leaves if p not in optional]
    if hosted["requiredLeaves"] != expected_required:
        errors.append(
            "ArchLucidHosted requiredLeaves must equal apply-saas hosted waves minus optionalLeaves.\n"
            f"  declaration ({len(hosted['requiredLeaves'])}): {hosted['requiredLeaves']}\n"
            f"  expected ({len(expected_required)}): {expected_required}",
        )

    composition = _paths_from_ps1_array(apply_ps1, "$hostedCompositionRoots")
    if hosted["compositionRoots"] != composition:
        errors.append(
            "ArchLucidHosted compositionRoots must match $hostedCompositionRoots in apply-saas.ps1.\n"
            f"  declaration: {hosted['compositionRoots']}\n  apply-saas: {composition}",
        )

    hosted_ca = root / "infra" / "terraform-container-apps" / "main.tf"
    in_tenant_apps = root / "infra" / "terraform-securenow-in-tenant" / "apps.tf"
    policy = document.get("hostedContainerAppsImageLifecycleIgnoreChanges") or {}
    ignore_path = policy.get("ignoreChangesPath", "")
    if ignore_path and hosted_ca.is_file():
        if ignore_path not in hosted_ca.read_text(encoding="utf-8"):
            errors.append(
                f"Hosted container-apps must declare lifecycle ignore_changes for {ignore_path!r}.",
            )
    if in_tenant_apps.is_file() and "ignore_changes" in in_tenant_apps.read_text(encoding="utf-8"):
        errors.append(
            "In-tenant apps.tf must not declare lifecycle ignore_changes (digest pins stay Terraform-owned).",
        )

    in_tenant_root = root / "infra" / "terraform-securenow-in-tenant"
    in_tenant_entry = document["hostingModes"]["InTenant"]
    if not in_tenant_root.is_dir():
        errors.append("Missing infra/terraform-securenow-in-tenant directory.")
    elif in_tenant_entry["requiredLeaves"] != ["infra/terraform-securenow-in-tenant"]:
        errors.append("InTenant requiredLeaves must be only infra/terraform-securenow-in-tenant.")

    return errors


def _collect_plan_errors(document: dict, hosting_mode: str, plan_roots: list[str]) -> list[str]:
    modes = document.get("hostingModes") or {}
    if hosting_mode not in modes:
        return [f"Unknown hosting mode {hosting_mode!r}."]

    entry = modes[hosting_mode]
    selected = {p.strip() for p in plan_roots if p.strip()}
    errors: list[str] = []

    for required in entry.get("requiredLeaves") or []:
        if required not in selected:
            errors.append(
                f"Terraform plan for hosting mode {hosting_mode!r} is missing required leaf {required!r}.",
            )

    if hosting_mode == "InTenant":
        for forbidden in entry.get("forbiddenHostedOnlyLeaves") or []:
            if forbidden in selected:
                errors.append(
                    f"Terraform plan for InTenant must not include hosted-only leaf {forbidden!r}.",
                )

    return errors


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--hosting-mode", default="ArchLucidHosted")
    parser.add_argument(
        "--plan-roots",
        default="",
        help="Comma-separated Terraform root paths relative to repo root.",
    )
    parser.add_argument(
        "--sync-only",
        action="store_true",
        help="Validate declaration sync with apply-saas.ps1 only (no plan roots).",
    )
    args = parser.parse_args()

    root = _repo_root()
    doc_path = root / "docs" / "architecture" / "data" / "hosting-mode-terraform-leaves.v1.json"
    if not doc_path.is_file():
        print(f"Missing declaration: {doc_path}", file=sys.stderr)
        return 2

    document = _read_json(doc_path)
    errors = _collect_sync_errors(root, document)

    if not args.sync_only and args.plan_roots.strip():
        plan_roots = [part.strip() for part in args.plan_roots.split(",") if part.strip()]
        errors.extend(_collect_plan_errors(document, args.hosting_mode.strip(), plan_roots))

    if errors:
        for msg in errors:
            print(msg, file=sys.stderr)
        return 1

    print("OK: hosting-mode Terraform leaves declaration and plan guard passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())