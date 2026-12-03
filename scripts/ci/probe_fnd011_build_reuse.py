#!/usr/bin/env python3
"""Test exact-checkout Release test-host reuse without changing a CI trigger."""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import re

ENTRY_FILES = (
    "ArchLucid.Api.Tests.dll",
    "ArchLucid.Api.Tests.deps.json",
    "ArchLucid.Api.Tests.runtimeconfig.json",
)


def witness(root: Path, checkout: str, sdk: str, platform: str) -> dict:
    if not re.fullmatch(r"[0-9a-f]{40}", checkout):
        raise ValueError("the checkout must be the exact Git commit, not a branch or PR head alias")
    if not sdk or not platform or any(not (root / entry).is_file() for entry in ENTRY_FILES):
        raise ValueError("missing producer platform, SDK, or Release test-host entry files")
    files = {}
    for item in sorted(root.rglob("*")):
        if item.is_symlink():
            raise ValueError("test-host evidence must contain regular files, not symlinks")
        if item.is_file():
            with item.open("rb") as stream:
                files[item.relative_to(root).as_posix()] = hashlib.file_digest(stream, "sha256").hexdigest()
    return {
        "schema": "fnd011-release-test-host-reuse.v1",
        "checkout": checkout,
        "configuration": "Release",
        "sdk": sdk,
        "platform": platform,
        "files": files,
    }


def verify(root: Path, expected: dict, checkout: str, sdk: str, platform: str) -> int:
    if (expected.get("checkout"), expected.get("sdk"), expected.get("platform")) != (checkout, sdk, platform):
        raise ValueError("producer checkout, SDK or platform does not exactly match the consumer")
    actual = witness(root, checkout, sdk, platform)
    if actual != expected:
        raise ValueError("Release test-host files or manifest identity changed")
    return len(actual["files"])


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("witness", "verify"))
    parser.add_argument("--directory", type=Path, required=True)
    parser.add_argument("--checkout", required=True)
    parser.add_argument("--sdk", required=True)
    parser.add_argument("--platform", required=True)
    parser.add_argument("--manifest", type=Path, required=True)
    args = parser.parse_args()
    try:
        if args.action == "witness":
            # Place this outside the hashed tree so it can be compared unchanged.
            if args.manifest.resolve().is_relative_to(args.directory.resolve()):
                raise ValueError("the manifest must be outside the Release test-host directory")
            args.manifest.write_text(
                json.dumps(witness(args.directory, args.checkout, args.sdk, args.platform), sort_keys=True) + "\n",
                encoding="utf-8",
            )
        else:
            manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
            if not isinstance(manifest, dict):
                raise ValueError("the manifest must be an object")
            count = verify(args.directory, manifest, args.checkout, args.sdk, args.platform)
            print(f"Verified {count} exact Release files. This is not a test or merge witness.")
    except (OSError, ValueError) as error:
        parser.exit(1, f"FND-011 reuse is ineligible: {error}\n")


if __name__ == "__main__":
    main()
