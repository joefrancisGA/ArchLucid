#!/usr/bin/env python3
"""Exercise the hosted wrapper's real provider-free preflight without Azure."""

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


REPO = Path(__file__).resolve().parents[2]
REQUIRED_LEAVES = (
    "private", "keyvault", "sql-failover", "storage", "openai", "acr", "entra", "container-apps",
)

# Only the real pilot plan is permitted to run. The composition and leaf
# invocations are recorded, not initialized or planned against any provider.
TERRAFORM_STUB = """
function global:terraform {
    if ((Split-Path -Leaf (Get-Location).Path) -eq 'terraform-pilot' -and $args[0] -eq 'plan') {
        & $env:FND199_REAL_TERRAFORM @args
    } else {
        Write-Host "STUB: $(Split-Path -Leaf (Get-Location).Path): $($args -join ' ')"
        $global:LASTEXITCODE = 0
    }
}
"""


class HostedTerraformProfileTests(unittest.TestCase):
    def setUp(self):
        self.terraform = shutil.which("terraform")
        self.pwsh = shutil.which("pwsh")
        self.assertIsNotNone(self.terraform, "These plan tests require Terraform on PATH.")
        self.assertIsNotNone(self.pwsh, "These wrapper tests require PowerShell on PATH.")
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        self.root = Path(workspace.name)
        infra = self.root / "infra"
        pilot = infra / "terraform-pilot"
        pilot.mkdir(parents=True)
        for source in (REPO / "infra/terraform-pilot").glob("*.tf"):
            shutil.copyfile(source, pilot / source.name)
        for name in (*REQUIRED_LEAVES, "foundation", "platform", "app"):
            leaf = infra / f"terraform-{name}"
            leaf.mkdir()
            (leaf / "main.tf").touch()
        self.wrapper = infra / "apply-saas.ps1"
        shutil.copyfile(REPO / "infra/apply-saas.ps1", self.wrapper)

    def run_wrapper(self, flags):
        env = os.environ.copy()
        env.update({
            "FND199_REAL_TERRAFORM": self.terraform,
            "TF_DATA_DIR": str(self.root / ".terraform"),
            "TF_IN_AUTOMATION": "1",
            "TF_CLI_ARGS_plan": "-no-color",
        })
        return subprocess.run(
            [self.pwsh, "-NoProfile", "-Command", f"{TERRAFORM_STUB}\n& ./infra/apply-saas.ps1 {flags}"],
            cwd=self.root, env=env, capture_output=True, text=True, timeout=30, check=False,
        )

    def test_complete_wave_plans_when_optional_leaves_are_absent(self):
        result = self.run_wrapper("-MultiRoot")
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertIn("ArchLucidHosted: required leaf preflight", result.stdout)
        self.assertIn("STUB: terraform-storage: plan", result.stdout)
        for optional in ("redis", "cosmos", "logicapps"):
            self.assertIn(f"Skipping missing directory: infra/terraform-{optional}", result.stdout)

    def test_missing_required_directory_fails_before_leaf_initialization(self):
        shutil.rmtree(self.root / "infra/terraform-storage")
        result = self.run_wrapper("-MultiRoot")
        self.assert_missing_required_leaf(result)

    def test_required_directory_omitted_from_wave_fails_before_leaf_initialization(self):
        # Leave the root present, but regress the operator wave selection.
        original = self.wrapper.read_text(encoding="utf-8")
        start = original.index("[string[]] $platformWaveLeaves = @(")
        wave = original[start:].replace('    "infra/terraform-storage",\n', "", 1)
        self.wrapper.write_text(original[:start] + wave, encoding="utf-8")
        result = self.run_wrapper("-MultiRoot")
        self.assert_missing_required_leaf(result)

    def test_explicit_partial_override_does_not_assert_full_profile(self):
        shutil.rmtree(self.root / "infra/terraform-storage")
        result = self.run_wrapper("-MultiRoot -TerraformRoots infra/terraform-keyvault")
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertNotIn("required leaf preflight", result.stdout)
        self.assertIn("STUB: terraform-keyvault: plan", result.stdout)
        self.assertNotIn("STUB: terraform-foundation", result.stdout)

    def assert_missing_required_leaf(self, result):
        output = result.stdout + result.stderr
        self.assertNotEqual(result.returncode, 0, output)
        self.assertIn("ArchLucidHosted is missing required Terraform leaves:", output)
        self.assertIn("infra/terraform-storage.", output)
        self.assertNotIn("STUB:", output, output)


if __name__ == "__main__":
    unittest.main()
