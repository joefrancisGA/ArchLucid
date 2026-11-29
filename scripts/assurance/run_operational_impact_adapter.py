#!/usr/bin/env python3
"""Run a pinned, local operational-impact adapter against synthetic worlds only."""

import argparse
from datetime import datetime, timezone
import os
from pathlib import Path
import secrets
import sys
import tempfile

import evaluate_operational_impact as impact
from operational_impact_adapter_protocol import SYNTHETIC_SCOPE
import paired_engine_evaluation as paired


def run(suite, suite_pin, release, adapter, adapter_pin, timeout=30):
    impact.pinned(suite, suite_pin, "suite")
    impact.suite_cases(suite)  # Reject an invalid suite before starting the external adapter.
    impact.require(suite["scope"] == SYNTHETIC_SCOPE, "adapter requires the FND-123 synthetic scope")
    impact.require(isinstance(release, str) and paired.REVISION.fullmatch(release), "invalid release revision")
    impact.integer(timeout, 1, paired.MAX_TIMEOUT, "adapter timeout")
    path = Path(adapter).resolve(strict=True)
    impact.require(path.is_file() and isinstance(adapter_pin, str) and paired.DIGEST.fullmatch(adapter_pin),
                   "invalid adapter file or pin")
    impact.require(paired._digest_file(path) == adapter_pin, "adapter digest mismatch before execution")

    # Allowlist input fields. Neither expected outcomes nor oracle results enter the subprocess.
    request = {
        "schemaVersion": 1, "scope": suite["scope"], "releaseSha": release,
        "suiteSha256": suite_pin, "nonce": secrets.token_hex(32),
        "cases": [{"caseId": case["id"], "inputs": case["inputs"]} for case in suite["cases"]],
    }
    payload = paired.canonical(request)
    request_pin = paired.sha(payload)
    impact.require(len(payload) <= paired.MAX_JSON, "adapter input exceeds the JSON byte budget")
    with tempfile.TemporaryDirectory(prefix="fnd123-adapter-") as scratch:
        response = paired._execute(path, payload, scratch, "operational impact adapter", timeout,
                                   env={"PATH": os.defpath, "HOME": scratch, "TMPDIR": scratch})
    impact.require(paired._digest_file(path) == adapter_pin, "adapter digest mismatch after execution")
    impact.versioned(response, "requestSha256 cases", "adapter response")
    impact.require(response["requestSha256"] == request_pin, "adapter response does not match this request")
    prediction = {
        "schemaVersion": 1, "scope": suite["scope"], "suiteSha256": suite_pin, "releaseSha": release,
        "capturedUtc": datetime.now(timezone.utc).isoformat().replace("+00:00", "Z"),
        "cases": response["cases"],
    }
    report = impact.evaluate(suite, suite_pin, prediction, impact.digest(prediction), release)
    report["adapterRun"] = {"adapterSha256": adapter_pin, "requestSha256": request_pin}
    return prediction, report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", required=True)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    parser.add_argument("--adapter", required=True, help="trusted standalone executable or Python file")
    parser.add_argument("--adapter-sha256", required=True)
    parser.add_argument("--timeout", type=int, default=30)
    parser.add_argument("--prediction-out", type=Path, help="optional new file for the captured prediction bundle")
    args = parser.parse_args()
    try:
        prediction, report = run(paired.read(args.suite), args.suite_sha256, args.release_sha,
                                 args.adapter, args.adapter_sha256, args.timeout)
        if args.prediction_out is not None:
            with args.prediction_out.open("xb") as output:
                output.write(paired.canonical(prediction) + b"\n")
        print(paired.canonical(report).decode("ascii"))
        return 0 if report["status"] == "pass" else 1
    except (OSError, ValueError, TypeError, OverflowError) as error:
        print(f"Invalid operational impact adapter run: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
