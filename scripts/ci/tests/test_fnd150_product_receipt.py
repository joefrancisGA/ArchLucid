"""CI: FND-150 .NET receipt producer must match the independent second-order-worlds oracle."""

import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd150_receipt_test_support import (  # noqa: E402
    HARNESS,
    ROOT,
    SUITE,
    SUITE_PIN,
    build_receipt_project,
    receipt_document,
    release_sha,
)


def digest(document):
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd150ProductReceiptTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.release = release_sha()
        cls.dll = build_receipt_project(cls.release)

    def test_four_product_receipts_match_reviewed_expectations(self):
        receipts = []
        args = [
            sys.executable,
            str(HARNESS),
            "--suite",
            str(SUITE),
            "--suite-sha256",
            SUITE_PIN,
            "--release-sha",
            self.release,
            "compare",
        ]
        for product in ("ArchLucid", "SecureNow"):
            for mode in ("full", "incremental"):
                document = receipt_document(self.release, product, mode, self.dll)
                receipts.append((document, digest(document)))

        with tempfile.TemporaryDirectory() as temp:
            for (document, pin), name in zip(
                receipts,
                (
                    "ArchLucid-full",
                    "ArchLucid-incremental",
                    "SecureNow-full",
                    "SecureNow-incremental",
                ),
            ):
                path = Path(temp) / f"{name}.json"
                path.write_text(
                    json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True),
                    encoding="ascii",
                )
                args.extend(["--receipt", str(path), pin])

            compared = subprocess.run(args, check=True, capture_output=True)
        report = json.loads(compared.stdout.decode("utf-8"))
        self.assertEqual("pass", report["status"])
        self.assertEqual(4, len(report["runs"]))
        self.assertFalse(report["promotionAuthorized"])

    def test_fnd123_native_runtime_matches_scope_pinned_projections(self):
        path_env = os.environ.copy()
        path_env["PATH"] = f"{os.environ['HOME']}/.dotnet:{path_env.get('PATH', '')}"
        fnd123_project = ROOT / "scripts/assurance/fnd123-runtime/OperationalImpactRuntime.csproj"
        dotnet = shutil.which("dotnet", path=path_env["PATH"])
        self.assertIsNotNone(dotnet)
        subprocess.run(
            [dotnet, "build", str(fnd123_project), "-c", "Release"],
            cwd=ROOT,
            check=True,
            capture_output=True,
            env=path_env,
        )
        assembly = fnd123_project.parent / "bin/Release/net10.0/OperationalImpactRuntime.dll"
        verify = subprocess.run(
            [
                sys.executable,
                str(_ci_tests / "verify_second_order_operational_runtime.py"),
                "--dotnet",
                dotnet,
                "--assembly",
                str(assembly.resolve()),
            ],
            cwd=ROOT,
            check=True,
            capture_output=True,
            text=True,
            env=path_env,
        )
        self.assertIn("scope-pinned contingency cases matched", verify.stdout)


if __name__ == "__main__":
    unittest.main()