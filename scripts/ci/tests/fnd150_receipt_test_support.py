"""Shared helpers for FND-150 second-order risk receipt CI tests."""

from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HARNESS = ROOT / "scripts/assurance/evaluate_second_order_risk.py"
SUITE = ROOT / "tests/assurance/fnd150/second-order-worlds.json"
SUITE_PIN = "7babe597a100a5e813633ebce9d2d8363425ef598691847e12d60434b9f1232c"
PROJECT = ROOT / "scripts/assurance/fnd150-second-order-receipt/ArchLucidSecondOrderRiskReceipt.csproj"


def release_sha() -> str:
    return subprocess.run(
        ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.strip()


def resolve_receipt_dll() -> Path:
    candidates = sorted((PROJECT.parent / "bin/Release").glob("*/ArchLucidSecondOrderRiskReceipt.dll"))
    if not candidates:
        raise FileNotFoundError("ArchLucidSecondOrderRiskReceipt.dll was not built.")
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


def harness_request(release: str, product: str, mode: str) -> bytes:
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
            "--mode",
            mode,
        ],
        check=True,
        capture_output=True,
    ).stdout


def produce_receipt(dll: Path, product: str, mode: str, request_stdout: bytes) -> bytes:
    return subprocess.run(
        ["dotnet", str(dll), SUITE_PIN, product, mode],
        input=request_stdout,
        check=True,
        capture_output=True,
    ).stdout


def receipt_document(release: str, product: str, mode: str, dll: Path | None = None) -> dict:
    built = dll or build_receipt_project(release)
    raw = produce_receipt(built, product, mode, harness_request(release, product, mode))
    return json.loads(raw.decode("utf-8"))