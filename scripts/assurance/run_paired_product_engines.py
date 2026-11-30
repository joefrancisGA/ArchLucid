#!/usr/bin/env python3
"""Run the bounded FND-078 product pilot against two immutable source revisions."""

from __future__ import annotations

import argparse
import os
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

import paired_engine_evaluation as pair

ROOT = Path(__file__).resolve().parents[2]
CASES = Path(__file__).with_name("product-pairs")
REVISIONS = {
    "baseline": "1118f429d56e6cdcc06f5a0acf70289a69233e81",
    "candidate": "6604b63a24def3d3e33a19f997f63e6a0db5f5da",
}
ENGINES = {
    "ArchLucid": "security-baseline",
    "SecureNow": "securenow-intended-reachability",
}
SDK = "10.0.100"
LAUNCHER = """import hashlib
import os
from pathlib import Path
import shutil

self = Path(__file__)
binary = self.with_name("ProductPair.dll")
digest = lambda file: hashlib.sha256(file.read_bytes()).hexdigest()
if digest(binary) != {pin!r}:
    raise SystemExit("Compiled engine digest mismatch.")
dotnet = shutil.which("dotnet")
if dotnet is None:
    raise SystemExit(".NET is required.")
os.execv(dotnet, [dotnet, str(binary), digest(self)])
"""


def save(path: Path, value) -> None:
    path.write_bytes(pair.canonical(value) + b"\n")


def source(repo: Path, revision: str, name: str) -> bytes:
    result = subprocess.run(
        ["git", "show", f"{revision}:{name}"], cwd=repo,
        capture_output=True, timeout=10, check=False,
        env=os.environ | {"GIT_NO_LAZY_FETCH": "1", "GIT_TERMINAL_PROMPT": "0"},
    )
    if result.returncode:
        raise pair.EvaluationError(f"pinned source unavailable locally: {revision}:{name}")
    return result.stdout


def build(repo: Path, directory: Path, product: str, revision: str) -> tuple[Path, str]:
    for template in ("ProductPair.csproj", "Receipt.cs", product + ".cs"):
        (directory / template).write_bytes((CASES / template).read_bytes())
    save(directory / "global.json", {"sdk": {"version": SDK, "rollForward": "disable"}})
    # The small source-closure adapters have no package dependencies and should not contact NuGet.
    (directory / "NuGet.Config").write_text(
        '<?xml version="1.0" encoding="utf-8"?><configuration><packageSources><clear/></packageSources></configuration>',
        encoding="utf-8",
    )
    names = (CASES / (product.lower() + "-sources.txt")).read_text(encoding="utf-8").splitlines()
    if not names or len(names) != len(set(names)):
        raise pair.EvaluationError("invalid source closure")
    for name in names:
        path = Path(name)
        if path.is_absolute() or ".." in path.parts or path.suffix != ".cs" or not name.startswith("ArchLucid."):
            raise pair.EvaluationError(f"invalid source path: {name}")
        target = directory / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(source(repo, revision, name))

    result = subprocess.run(
        ["dotnet", "build", "ProductPair.csproj", "-c", "Release", "--disable-build-servers",
         f"-p:PairProduct={product}", f"-p:EngineRevision={revision}", "-o", "compiled"],
        cwd=directory, capture_output=True, text=True, timeout=90, check=False,
    )
    if result.returncode:
        print((result.stdout + result.stderr)[-6000:], file=sys.stderr)
        raise pair.EvaluationError(f"the {product} adapter did not build at {revision}")
    binary = directory / "compiled" / "ProductPair.dll"
    pin = pair.sha(binary.read_bytes())
    entry = binary.with_name("launch.py")
    entry.write_text(LAUNCHER.format(pin=pin), encoding="utf-8")
    return entry, pin


def run(repo: Path, output: Path, product: str) -> dict:
    fixture = pair.read(CASES / (product.lower() + ".json"))
    with TemporaryDirectory(prefix="fnd078-product-pair-") as temp:
        staging = Path(temp)
        plan = {"schemaVersion": 1, "fixtureSha256": pair.sha(pair.canonical(fixture))}
        adapters, binary_hashes = {}, {}
        for role, revision in REVISIONS.items():
            directory = staging / role
            directory.mkdir()
            adapters[role], binary_hashes[role] = build(repo, directory, product, revision)
            plan[role] = {
                "id": ENGINES[product], "revision": revision, "model": None,
                "promptVersion": None, "adapterSha256": pair.sha(adapters[role].read_bytes()),
            }
        report = pair.run_pair(fixture, plan, adapters, retain_receipts=output / "receipts")
        reversed_report = pair.run_pair(fixture, plan, adapters, order=pair.ROLES[::-1])
        if reversed_report != report:
            raise pair.EvaluationError("reversing actual engine execution order changed the evidence")
        save(output / "plan.json", plan)
        save(output / "report.json", report)
        save(output / "build.json", {"sdk": SDK, "reverseExecutionIdentical": True,
                                     "binarySha256": binary_hashes})
        return report


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=ROOT,
                        help="Git checkout with the pinned source objects available locally")
    parser.add_argument("--output", type=Path, required=True, help="new directory for internal evidence")
    parser.add_argument("--product", choices=ENGINES)
    args = parser.parse_args()
    try:
        args.output.mkdir(parents=True, exist_ok=False)
        products = (args.product,) if args.product else tuple(ENGINES)
        for product in products:
            result = run(args.repo.resolve(), args.output / product.lower(), product)
            print(f"{product}: {result['status']} {result['countsByFamily']}", flush=True)
    except (pair.EvaluationError, OSError, subprocess.TimeoutExpired) as error:
        print(f"Product replay failed: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
