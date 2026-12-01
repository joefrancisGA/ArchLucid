"""Run the manual evidence step with synthetic pins, without GitHub or cloud access."""

from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import subprocess
import tempfile
import textwrap
import unittest

import test_check_engine_release_promotion as preflight
from test_evaluate_engine_promotion import CANDIDATE, ROOT


class HostedShadowEvidenceStepTests(unittest.TestCase):
    def test_dispatch_step_distinguishes_critical_block_from_missing_or_mismatched_evidence(self):
        workflow = (ROOT / ".github/workflows/fnd081-preprod-shadow.yml").read_text(encoding="utf-8")
        self.assertIn("if: github.ref == 'refs/heads/master'", workflow)
        self.assertNotIn("azure/login", workflow)
        self.assertNotIn("FND081_ENFORCEMENT", workflow)
        evidence_step = workflow.split("name: Check the independently pinned shadow outcome", 1)[1]
        script = textwrap.dedent(evidence_step.split("        run: |\n", 1)[1].split("      - uses:", 1)[0])
        fixture = preflight.EngineReleasePreflightTests()
        fixture.setUp()
        self.addCleanup(fixture.doCleanups)
        now = datetime.now(timezone.utc)
        fixture.approval.update(approvedAtUtc=(now - timedelta(minutes=1)).isoformat().replace("+00:00", "Z"),
                                expiresAtUtc=(now + timedelta(minutes=2)).isoformat().replace("+00:00", "Z"))
        for miss in (False, True):
            if miss:
                fixture.run["cases"][0]["candidate"]["findings"].clear()
            fixture.prepare()
            expected = "confirmed-critical-block" if miss else "pass-with-rollback"
            mismatch = "pass-with-rollback" if miss else "confirmed-critical-block"
            for mode, approval, should_pass in [
                (expected, fixture.approval, True),
                (mismatch, fixture.approval, False),
                (expected, {}, False),
            ]:
                with self.subTest(miss=miss, mode=mode, valid_approval=bool(approval)):
                    with tempfile.TemporaryDirectory() as name:
                        destination = Path(name) / "fnd081-shadow"
                        destination.mkdir()
                        (destination / "input").symlink_to(fixture.path, target_is_directory=True)
                        result = subprocess.run(
                            ["bash", "-c", script], cwd=ROOT, check=False, capture_output=True, text=True,
                            env={**os.environ, "RUNNER_TEMP": name, "EXPECTED": mode,
                                 "CANDIDATE": CANDIDATE, "FND081_APPROVAL_PINS": json.dumps(approval)})
                        self.assertEqual(result.returncode == 0, should_pass, result.stderr)
                        receipt = json.loads((destination / "decision.json").read_bytes())
                        self.assertIs(receipt["promotionAuthorized"], False)
