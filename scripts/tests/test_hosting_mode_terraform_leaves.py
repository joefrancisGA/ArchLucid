"""Unit tests for FND-199 hosting-mode Terraform leaf guards."""
from __future__ import annotations

import subprocess
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "scripts" / "ci" / "validate_hosting_mode_terraform_leaves.py"
DECLARATION = ROOT / "docs" / "architecture" / "data" / "hosting-mode-terraform-leaves.v1.json"


class HostingModeTerraformLeavesTests(unittest.TestCase):
    def test_declaration_file_exists(self) -> None:
        self.assertTrue(DECLARATION.is_file())

    def test_sync_guard_passes(self) -> None:
        result = subprocess.run(
            ["python3", str(SCRIPT), "--sync-only"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(
            0,
            result.returncode,
            msg=result.stderr or result.stdout,
        )

    def test_fixture_plan_fails_when_required_hosted_leaf_is_dropped(self) -> None:
        hosted_required = [
            "infra/terraform-private",
            "infra/terraform-keyvault",
            "infra/terraform-sql-failover",
            "infra/terraform-storage",
            "infra/terraform-servicebus",
            "infra/terraform-openai",
            "infra/terraform-acr",
            "infra/terraform-entra",
            "infra/terraform-container-apps",
            "infra/terraform-edge",
            "infra/terraform",
            "infra/terraform-monitoring",
        ]
        dropped = [leaf for leaf in hosted_required if leaf != "infra/terraform-private"]
        result = subprocess.run(
            [
                "python3",
                str(SCRIPT),
                "--hosting-mode",
                "ArchLucidHosted",
                "--plan-roots",
                ",".join(dropped),
            ],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertNotEqual(0, result.returncode)
        self.assertIn("infra/terraform-private", result.stderr)


if __name__ == "__main__":
    unittest.main()