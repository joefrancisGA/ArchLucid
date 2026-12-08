"""Replay committed FND-140 receipt pins and oracle compare."""

import hashlib
import json
import subprocess
import sys
import unittest
from pathlib import Path

_ci_tests = Path(__file__).resolve().parent
if str(_ci_tests) not in sys.path:
    sys.path.insert(0, str(_ci_tests))

from fnd140_receipt_test_support import (
    HARNESS,
    SUITE,
    SUITE_PIN,
    build_receipt_project,
    harness_request,
    load_latest_evidence_dir,
    produce_receipt,
)


def digest(document: object) -> str:
    payload = json.dumps(document, sort_keys=True, separators=(",", ":"), ensure_ascii=True, allow_nan=False)
    return hashlib.sha256(payload.encode("ascii")).hexdigest()


class Fnd140CommittedEvidenceTests(unittest.TestCase):
    def test_committed_receipt_pins_replay(self):
        evidence_dir = load_latest_evidence_dir()
        manifest = json.loads((evidence_dir / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual("pass", manifest["oracleCompareStatus"])
        release = manifest["releaseSha"]
        pins = manifest["receiptSha256"]

        dll = build_receipt_project(release)

        args = [
            sys.executable,
            str(HARNESS),
            "--suite",
            str(SUITE),
            "--suite-sha256",
            SUITE_PIN,
            "--release-sha",
            release,
            "compare",
        ]
        for product in ("ArchLucid", "SecureNow"):
            for mode in ("full", "incremental"):
                label = f"{product}:{mode}"
                request = harness_request(release, product, mode)
                replayed = json.loads(produce_receipt(dll, product, request).decode("utf-8"))
                self.assertEqual(pins[label], digest(replayed))
                path = evidence_dir / "receipts" / f"{product}-{mode}-receipt.json"
                self.assertEqual(pins[label], digest(json.loads(path.read_text(encoding="utf-8"))))
                args.extend(["--receipt", str(path), pins[label]])

        compared = subprocess.run(args, check=True, capture_output=True, text=True)
        report = json.loads(compared.stdout)
        self.assertEqual("pass", report["status"])


if __name__ == "__main__":
    unittest.main()