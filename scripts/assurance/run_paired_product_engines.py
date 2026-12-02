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
# Keep the original reports and pins intact: downstream verification and agreement
# evidence are bound to their exact input and receipt bytes.
FOLLOWUPS = {
    "ArchLucid": (
        "archlucid-control-status", "ArchLucid.cs", "archlucid-sources.txt", ENGINES["ArchLucid"],
        {"baseline": "007f725f4a833854903889b55602ca3e9b76d22b",
         "candidate": "8af63fedd8166e9521a92ac191cd1e56e8fc78d4"},
    ),
    "SecureNow": (
        "securenow-cut-points", "SecureNowCutPoints.cs", "securenow-cut-points-sources.txt",
        "securenow-cut-points", REVISIONS,
    ),
}
HISTORICAL_ARCHLUCID_ABSENCES = {
    "007f725f4a833854903889b55602ca3e9b76d22b": {
        "ArchLucid.Contracts/Serialization/DefinedEnum.cs",
        "ArchLucid.Decisioning/Services/SecurityBaselineFindingHonesty.cs",
    },
    "8af63fedd8166e9521a92ac191cd1e56e8fc78d4": {
        "ArchLucid.Contracts/Serialization/DefinedEnum.cs",
    },
}
SDK = "10.0.100"


def case_config(product: str, followup: bool = False) -> tuple[str, str, str, str, dict[str, str]]:
    if followup:
        return FOLLOWUPS[product]
    name = product.lower()
    return name, product + ".cs", name + "-sources.txt", ENGINES[product], REVISIONS


def pinned_revisions() -> tuple[str, ...]:
    return tuple(dict.fromkeys([
        *REVISIONS.values(), *(pin for case in FOLLOWUPS.values() for pin in case[4].values())
    ]))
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


def build(repo: Path, directory: Path, product: str, revision: str, *,
          followup: bool = False) -> tuple[Path, str, str]:
    _, adapter, closure, _, _ = case_config(product, followup)
    inputs = {}

    def stage(name: str, content: bytes) -> None:
        path = directory / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        inputs[name] = pair.sha(content)

    for template in ("ProductPair.csproj", "Receipt.cs", adapter):
        stage(template, (CASES / template).read_bytes())
    stage("global.json", pair.canonical({"sdk": {"version": SDK, "rollForward": "disable"}}) + b"\n")
    # The small source-closure adapters have no package dependencies and should not contact NuGet.
    stage(
        "NuGet.Config",
        b'<?xml version="1.0" encoding="utf-8"?><configuration><packageSources><clear/></packageSources></configuration>',
    )
    names = (CASES / closure).read_text(encoding="utf-8").splitlines()
    if not names or len(names) != len(set(names)):
        raise pair.EvaluationError("invalid source closure")
    for name in names:
        path = Path(name)
        if path.is_absolute() or ".." in path.parts or path.suffix != ".cs" or not name.startswith("ArchLucid."):
            raise pair.EvaluationError(f"invalid source path: {name}")
        # These two specific types did not yet exist in the archived graph
        # engine. No runtime source or other required file is substituted.
        if followup and product == "ArchLucid" and name in HISTORICAL_ARCHLUCID_ABSENCES[revision]:
            continue
        stage(name, source(repo, revision, name))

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
    return entry, pin, pair.sha(pair.canonical(inputs))


def read_evidence(product: str, folder: Path, *, followup: bool = False) -> tuple[dict, dict]:
    name, _, _, engine, revisions = case_config(product, followup)
    fixture = pair.read(CASES / (name + ".json"))
    plan = pair.read(folder / "plan.json")
    report = pair.read(folder / "report.json")
    build_info = pair.read(folder / "build.json")
    receipts = {role: pair.read(folder / "receipts" / (role + ".json")) for role in pair.ROLES}
    if (not isinstance(build_info, dict) or not isinstance(report, dict)
            or set(build_info) != {"sdk", "reverseExecutionIdentical", "binarySha256", "sourceSha256"}
            or build_info["sdk"] != SDK or build_info["reverseExecutionIdentical"] is not True):
        raise pair.EvaluationError(f"{product}: missing or invalid build provenance")
    for kind in ("binarySha256", "sourceSha256"):
        hashes = build_info[kind]
        if (not isinstance(hashes, dict) or set(hashes) != set(pair.ROLES)
                or not all(isinstance(pin, str) and pair.DIGEST.fullmatch(pin) for pin in hashes.values())):
            raise pair.EvaluationError(f"{product}: invalid {kind} provenance")

    # Reconstruct the report from the actual receipt bytes. Offline comparison
    # cannot authenticate the original executable, so zero only that recorded flag.
    reconstructed = pair.compare(fixture, plan, receipts["baseline"], receipts["candidate"])
    runs = report.get("runs")
    if not isinstance(runs, dict):
        raise pair.EvaluationError(f"{product}: retained report does not contain runs")
    for role, revision in revisions.items():
        hashed_launcher = pair.sha(LAUNCHER.format(pin=build_info["binarySha256"][role]).encode())
        pin = plan[role]
        if pin != {"id": engine, "revision": revision, "model": None,
                   "promptVersion": None, "adapterSha256": hashed_launcher}:
            raise pair.EvaluationError(f"{product}: {role} build or engine pin does not match the receipt")
        run = runs.get(role)
        if not isinstance(run, dict) or run.get("adapterDigestVerifiedByRunner") is not True:
            raise pair.EvaluationError(f"{product}: {role} does not record executable digest verification")
        run["adapterDigestVerifiedByRunner"] = False
    if reconstructed != report:
        raise pair.EvaluationError(f"{product}: retained report differs from its validated receipts")
    return build_info, reconstructed


def verify_reproduction(product: str, reference: Path, observed: Path, *, followup: bool = False) -> None:
    def behavior(folder: Path) -> tuple[dict, dict]:
        build_info, report = read_evidence(product, folder, followup=followup)
        for run in report["runs"].values():
            # These differ for a legitimate independent rebuild. They have
            # already been checked against this run's own receipt and plan.
            del run["receiptSha256"]
            del run["engine"]["adapterSha256"]
        return build_info["sourceSha256"], report

    if behavior(reference) != behavior(observed):
        raise pair.EvaluationError(f"{product}: independent rebuild changed source, findings, or coverage")


def run(repo: Path, output: Path, product: str, *, followup: bool = False) -> dict:
    name, _, _, engine, revisions = case_config(product, followup)
    fixture = pair.read(CASES / (name + ".json"))
    with TemporaryDirectory(prefix="fnd078-product-pair-") as temp:
        staging = Path(temp)
        plan = {"schemaVersion": 1, "fixtureSha256": pair.sha(pair.canonical(fixture))}
        adapters, binary_hashes, source_hashes = {}, {}, {}
        for role, revision in revisions.items():
            directory = staging / role
            directory.mkdir()
            adapters[role], binary_hashes[role], source_hashes[role] = build(repo, directory, product, revision, followup=followup)
            plan[role] = {
                "id": engine, "revision": revision, "model": None,
                "promptVersion": None, "adapterSha256": pair.sha(adapters[role].read_bytes()),
            }
        report = pair.run_pair(fixture, plan, adapters, retain_receipts=output / "receipts")
        reversed_report = pair.run_pair(fixture, plan, adapters, order=pair.ROLES[::-1])
        if reversed_report != report:
            raise pair.EvaluationError("reversing actual engine execution order changed the evidence")
        save(output / "plan.json", plan)
        save(output / "report.json", report)
        save(output / "build.json", {"sdk": SDK, "reverseExecutionIdentical": True,
                                     "binarySha256": binary_hashes, "sourceSha256": source_hashes})
        return report


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=ROOT,
                        help="Git checkout with the pinned source objects available locally")
    parser.add_argument("--output", type=Path, required=True, help="new directory for internal evidence")
    parser.add_argument("--verify-against", type=Path, help="reference evidence for cross-build verification")
    parser.add_argument("--product", choices=ENGINES)
    parser.add_argument("--include-followups", action="store_true",
                        help="also reproduce the ArchLucid control-status and SecureNow cut-point cases")
    args = parser.parse_args()
    try:
        args.output.mkdir(parents=True, exist_ok=False)
        products = (args.product,) if args.product else tuple(ENGINES)
        for followup in (False, True) if args.include_followups else (False,):
            for product in products:
                name, *_ = case_config(product, followup)
                folder = args.output / name
                result = run(args.repo.resolve(), folder, product, followup=followup)
                if args.verify_against is not None:
                    verify_reproduction(product, args.verify_against / name, folder, followup=followup)
                print(f"{name}: {result['status']} {result['countsByFamily']}", flush=True)
    except (pair.EvaluationError, OSError, subprocess.TimeoutExpired) as error:
        print(f"Product replay failed: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
