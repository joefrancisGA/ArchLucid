#!/usr/bin/env python3
"""TB-910: every infra/terraform-* root must use archlucid-finops-tags or document exemption."""

from __future__ import annotations

import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
INFRA = REPO_ROOT / "infra"

EXEMPT = {
    "terraform-analysis-sandbox",
    "terraform-app",
    "terraform-customer-onboarding",
    "terraform-entra",
    "terraform-foundation",
    "terraform-logicapps",
    "terraform-orchestrator",
    "terraform-otel-collector",
    "terraform-pilot",
    "terraform-platform",
    "terraform-securenow-in-tenant",
    "terraform-sql-app",
}

MARKER = "archlucid-finops-tags"


def main() -> int:
    failures: list[str] = []
    for root in sorted(INFRA.glob("terraform-*")):
        if not root.is_dir() or root.name in EXEMPT:
            continue

        main_tf = root / "main.tf"
        if not main_tf.is_file():
            failures.append(f"{root.name}: missing main.tf")
            continue

        text = main_tf.read_text(encoding="utf-8")
        if MARKER not in text and "Application = \"ArchLucid\"" not in text:
            failures.append(f"{root.name}: main.tf must reference {MARKER} module or Application tag merge")

    if failures:
        print("Terraform FinOps tag convention check failed:", file=sys.stderr)
        for line in failures:
            print(f"  - {line}", file=sys.stderr)
        return 1

    print(f"OK: FinOps tag convention satisfied for {len(list(INFRA.glob('terraform-*'))) - len(EXEMPT)} roots (exemptions: {len(EXEMPT)})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())