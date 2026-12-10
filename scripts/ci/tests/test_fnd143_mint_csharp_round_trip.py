"""CI: Python custodian mint must produce spools readable by the .NET signed source (FND-143)."""

from __future__ import annotations

import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / "ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj"


class Fnd143MintCsharpRoundTripTests(unittest.TestCase):
    def test_python_mint_matches_signed_source(self):
        subprocess.run(
            [
                "dotnet",
                "test",
                str(PROJECT),
                "-c",
                "Release",
                "--filter",
                "FullyQualifiedName~Python_minted_spool_is_readable_by_signed_source",
            ],
            cwd=ROOT,
            check=True,
        )


if __name__ == "__main__":
    unittest.main()