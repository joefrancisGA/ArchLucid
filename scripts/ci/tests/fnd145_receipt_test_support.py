"""Shared helpers for FND-145 systemic remediation receipt CI tests."""

from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HARNESS = ROOT / "scripts/assurance/evaluate_systemic_remediation.py"
SUITE = ROOT / "tests/assurance/fnd145/systemic-worlds.json"
SUITE_PIN = "5f5bdf50f2ccb5af72b5a6b2dedd807c1e9ffc1a0b073e342efcb8e9e854d9fc"
PROJECT = ROOT / "scripts/assurance/fnd145-systemic-receipt/ArchLucidSystemicRemediationReceipt.csproj"


def release_sha() -> str:
    return subprocess.run(
        ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.strip()


def resolve_receipt_dll() -> Path:
    candidates = sorted((PROJECT.parent / "bin/Release").glob("*/ArchLucidSystemicRemediationReceipt.dll"))
    if not candidates:
        raise FileNotFoundError("ArchLucidSystemicRemediationReceipt.dll was not built.")
    return candidates[-1]


def build_receipt_project(revision: str | None = None) -> Path:
    sha = revision or release_sha()
    subprocess.run(
        ["dotnet", "build", str(PROJECT), "-c", "Release", f"-p:EngineRevision={sha}"],
        cwd=ROOT,
        check=True,
        capture_output=True,
    )
    return resolve_receipt_dll()


def harness_request(release: str, product: str) -> bytes:
    return subprocess.run(
        [
            sys.executable,
            str(HARNESS),
            "--suite",
            str(SUITE),
            "--suite-sha256",
            SUITE_PIN,
            "--release-sha",
            release,
            "request",
            "--product",
            product,
        ],
        check=True,
        capture_output=True,
    ).stdout


def produce_receipt(dll: Path, product: str, request_stdout: bytes) -> bytes:
    return subprocess.run(
        ["dotnet", str(dll), SUITE_PIN, product],
        input=request_stdout,
        check=True,
        capture_output=True,
    ).stdout


def receipt_document(release: str, product: str, dll: Path | None = None) -> dict:
    built = dll or build_receipt_project(release)
    raw = produce_receipt(built, product, harness_request(release, product))
    return json.loads(raw.decode("utf-8"))