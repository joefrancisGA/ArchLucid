"""Exercise the snapshot wrapper's build/reuse boundary without a .NET SDK."""

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

_WRAPPER = Path(__file__).resolve().parents[1] / "check_openapi_contract_snapshot.sh"


class CheckOpenapiContractSnapshotTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.calls = self.root / "calls"
        ci = self.root / "scripts" / "ci"
        ci.mkdir(parents=True)
        self.wrapper = ci / _WRAPPER.name
        shutil.copyfile(_WRAPPER, self.wrapper)
        (ci / "ensure_openapi_contract_build.sh").write_text(
            'echo ensure >> "$CALLS"\nexit "${BUILD_STATUS:-0}"\n', encoding="utf-8"
        )
        fake_dotnet = self.root / "dotnet"
        fake_dotnet.write_text(
            '#!/bin/bash\necho "$*" >> "$CALLS"\n'
            'if [[ "$1" == msbuild ]]; then printf "%s\\n" "$TARGET"; fi\n',
            encoding="utf-8",
        )
        fake_dotnet.chmod(0o755)
        self.target = self.root / "workspace with spaces" / "ArchLucid.Api.Tests.dll"
        self.env = {
            **os.environ,
            "PATH": f"{self.root}:{os.environ['PATH']}",
            "CALLS": str(self.calls),
            "TARGET": str(self.target),
            "ARCHLUCID_UPDATE_OPENAPI_SNAPSHOT": "0",
        }

    def run_wrapper(self, *args):
        return subprocess.run(
            ["bash", str(self.wrapper), *args], env=self.env, capture_output=True, text=True, check=False
        )

    def test_default_builds_then_runs_both_exact_suites(self):
        result = self.run_wrapper()
        self.assertEqual(result.returncode, 0, result.stderr)
        lines = self.calls.read_text().splitlines()
        self.assertEqual(lines[0], "ensure")
        self.assertIn("FullyQualifiedName~OpenApiContractSnapshotTests", lines[1])
        self.assertIn("FullyQualifiedName~OpenApiBuyerContractSnapshotTests", lines[2])

    def test_explicit_reuse_requires_release_output_and_runs_both_suites(self):
        self.target.parent.mkdir()
        self.target.write_text("existing output", encoding="utf-8")
        result = self.run_wrapper("--use-existing-build")
        self.assertEqual(result.returncode, 0, result.stderr)
        lines = self.calls.read_text().splitlines()
        self.assertIn("-p:Configuration=Release -getProperty:TargetPath", lines[0])
        self.assertIn("FullyQualifiedName~OpenApiContractSnapshotTests", lines[1])
        self.assertIn("FullyQualifiedName~OpenApiBuyerContractSnapshotTests", lines[2])
        self.assertNotIn("ensure", lines)

    def test_missing_build_fails_before_either_suite(self):
        result = self.run_wrapper("--use-existing-build")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("OpenAPI Release build missing", result.stderr)
        self.assertNotIn("test ", self.calls.read_text())

    def test_legacy_failed_build_still_stops_testing(self):
        self.env["BUILD_STATUS"] = "1"
        result = self.run_wrapper()
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(self.calls.read_text(), "ensure\n")
