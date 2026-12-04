#!/usr/bin/env python3
"""Record the exact checkout and local TRX digest inside the runner that executed the test."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

from reconcile_verification_receipt import MAX_BYTES, REVISION, trx_outcomes


def record(path, workspace, environ):
    run, attempt = (environ.get(name, "") for name in ("GITHUB_RUN_ID", "GITHUB_RUN_ATTEMPT"))
    if not all(value.isascii() and value.isdigit() and 0 < int(value) for value in (run, attempt)):
        raise ValueError("runner run ID and attempt required")
    def token(args):
        return subprocess.check_output(["git", *args], cwd=workspace, text=True, timeout=15).strip()
    checkout = token(["rev-parse", "--verify", "HEAD^{commit}"])
    if not REVISION.fullmatch(checkout):
        raise ValueError("unexpected checkout format")
    if token(["status", "--porcelain=v1", "--untracked-files=no"]):
        raise ValueError("tracked source changed after checkout")
    with path.open("rb") as file:
        raw = file.read(MAX_BYTES + 1)
    if len(raw) > MAX_BYTES:
        raise ValueError("TRX is too large")
    trx_outcomes(raw)
    return {"run_id": int(run), "attempt": int(attempt), "checkout_sha": checkout,
            "artifact_sha256": hashlib.sha256(raw).hexdigest()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trx", type=Path)
    parser.add_argument("--workspace", type=Path, default=Path.cwd())
    args = parser.parse_args()
    try:
        print(json.dumps([record(args.trx, args.workspace, os.environ)], indent=2))
    except (ValueError, OSError, subprocess.SubprocessError, ET.ParseError) as exc:
        parser.exit(2, f"Runner provenance unavailable: {exc}\n")


if __name__ == "__main__":
    main()
