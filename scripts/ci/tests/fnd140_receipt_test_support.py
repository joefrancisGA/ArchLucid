"""Shared helpers for FND-140 product receipt CI tests."""

from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HARNESS = ROOT / "scripts/assurance/evaluate_conditional_risk_acceptance.py"
SUITE = ROOT / "tests/assurance/fnd140/waiver-worlds.json"
SUITE_PIN = "53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931"
PROJECT = ROOT / "scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj"
EVIDENCE_ROOT = ROOT / "docs/assurance/evidence/fnd140"
LATEST_POINTER = EVIDENCE_ROOT / "LATEST"


def release_sha() -> str:
    return subprocess.run(
        ["git", "-C", str(ROOT), "rev-parse", "HEAD"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.strip()


def resolve_receipt_dll() -> Path:
    candidates = sorted((PROJECT.parent / "bin/Release").glob("*/ArchLucidConditionalRiskReceipt.dll"))
    if not candidates:
        raise FileNotFoundError("ArchLucidConditionalRiskReceipt.dll was not built.")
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


def produce_receipt(dll: Path, product: str, request_stdout: bytes) -> bytes:
    return subprocess.run(
        ["dotnet", str(dll), SUITE_PIN, product],
        input=request_stdout,
        check=True,
        capture_output=True,
    ).stdout


def receipt_document(release: str, product: str, mode: str, dll: Path | None = None) -> dict:
    import json

    built = dll or build_receipt_project(release)
    raw = produce_receipt(built, product, harness_request(release, product, mode))
    return json.loads(raw.decode("utf-8"))


def load_latest_evidence_dir() -> Path:
    if LATEST_POINTER.is_file():
        pinned = LATEST_POINTER.read_text(encoding="utf-8").strip()
        evidence_dir = EVIDENCE_ROOT / pinned
        if (evidence_dir / "manifest.json").is_file():
            return evidence_dir
    manifest_paths = list(EVIDENCE_ROOT.glob("*/manifest.json"))
    if not manifest_paths:
        raise FileNotFoundError("No FND-140 evidence manifests found.")
    return max(manifest_paths, key=lambda path: path.parent.name).parent