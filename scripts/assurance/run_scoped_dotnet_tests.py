#!/usr/bin/env python3
"""Preflight declared runtime dependencies in a built scoped harness, then run its tests."""

import argparse
from pathlib import Path
import shutil
import subprocess
import tempfile


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("test_dll", type=Path)
    parser.add_argument("--require", action="append", required=True, help="Required managed assembly name, repeatable")
    parser.add_argument("--filter", help="Optional dotnet test filter")
    parser.add_argument("--dotnet", default="dotnet", help="Path to the .NET CLI")
    args = parser.parse_args()

    dll = args.test_dll.resolve()
    deps = dll.with_suffix(".deps.json")
    runtime = dll.with_suffix(".runtimeconfig.json")
    for path in (dll, deps, runtime):
        if not path.is_file():
            parser.error(f"missing built test artifact: {path}")

    project = Path(__file__).resolve().with_name("scoped-runtime-preflight") / "RuntimePreflight.csproj"
    with tempfile.TemporaryDirectory(prefix="archlucid-preflight-") as directory:
        tmp = Path(directory)
        output = tmp / "out"
        build = subprocess.run(
            [args.dotnet, "build", str(project), "-c", "Release", "--nologo", "-o", str(output),
             "-p:BaseIntermediateOutputPath=" + str(tmp / "obj") + "/"],
            check=False,
        )
        if build.returncode:
            return build.returncode

        # The probe must share the harness's application directory and dependency manifest,
        # not use its own runtime context or a developer's package cache as a fallback.
        with tempfile.NamedTemporaryFile(
            prefix="runtime-preflight-", suffix=".dll", dir=dll.parent, delete=False
        ) as handle:
            local_probe = Path(handle.name)
        try:
            shutil.copyfile(output / "RuntimePreflight.dll", local_probe)
            probe = subprocess.run(
                [args.dotnet, "exec", "--depsfile", str(deps), "--runtimeconfig", str(runtime),
                 str(local_probe), *args.require],
                check=False,
            )
        finally:
            local_probe.unlink(missing_ok=True)
        if probe.returncode:
            return probe.returncode

    command = [args.dotnet, "test", str(dll), "--nologo"]
    if args.filter:
        command += ["--filter", args.filter]
    return subprocess.run(command, check=False).returncode


if __name__ == "__main__":
    raise SystemExit(main())
