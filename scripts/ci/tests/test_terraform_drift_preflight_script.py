"""Smoke test: Assert-TerraformDeploymentDriftPreflight.ps1 emits schema v1 JSON on Linux pwsh."""

from __future__ import annotations

import json
import subprocess
import tempfile
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
_PREFLIGHT = REPO_ROOT / "scripts" / "Assert-TerraformDeploymentDriftPreflight.ps1"


class TerraformDriftPreflightScriptTests(unittest.TestCase):
    def test_preflight_writes_json_without_parser_error(self) -> None:
        self.assertTrue(_PREFLIGHT.is_file(), msg="drift preflight script missing")

        with tempfile.TemporaryDirectory(prefix="tf-drift-preflight-") as tmp:
            json_out = Path(tmp) / "terraform-drift-preflight.json"
            md_out = Path(tmp) / "terraform-drift-preflight.md"
            completed = subprocess.run(
                [
                    "pwsh",
                    "-NoProfile",
                    "-File",
                    str(_PREFLIGHT),
                    "-JsonOut",
                    str(json_out),
                    "-MarkdownOut",
                    str(md_out),
                ],
                cwd=REPO_ROOT,
                capture_output=True,
                text=True,
                check=False,
            )

            self.assertNotIn(
                "ordered attribute can be specified only on a hash literal",
                completed.stderr,
                msg=completed.stderr,
            )
            self.assertTrue(json_out.is_file(), msg=completed.stderr or completed.stdout)
            self.assertTrue(md_out.is_file(), msg=completed.stderr or completed.stdout)

            payload = json.loads(json_out.read_text(encoding="utf-8"))
            self.assertEqual(payload.get("schema"), "archlucid.terraform-drift-preflight.v1")
            self.assertIn(payload.get("rollup"), {"PASS", "WARN", "FAIL"})
            self.assertIsInstance(payload.get("checks"), list)
            self.assertGreater(len(payload["checks"]), 0)


if __name__ == "__main__":
    unittest.main()