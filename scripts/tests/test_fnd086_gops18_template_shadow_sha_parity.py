#!/usr/bin/env python3
"""FND-086: G-OPS-18 template pins the same control-change shadow SHA as the optional runner."""

import subprocess
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
TEMPLATE = REPO / "scripts/assurance/print_fnd086_gops18_pilot_evidence_template.py"
OPTIONAL_RUNNER = REPO / "scripts/ci/run_optional_agent_slices.sh"

PINNED_CONTROL_CHANGE_SHA = "7c81dcaea7d0a95055f16c83c9386e165fdfe25738cd96c963c316cbdfbe1134"
PINNED_NEW_PATH_SHA = "ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843"


class Fnd086Gops18TemplateShadowShaParityTests(unittest.TestCase):
    def test_template_runner_and_smoke_agree_on_control_change_sha(self) -> None:
        template_source = TEMPLATE.read_text(encoding="utf-8")
        runner = OPTIONAL_RUNNER.read_text(encoding="utf-8")

        self.assertIn(PINNED_CONTROL_CHANGE_SHA, template_source)
        self.assertIn(PINNED_CONTROL_CHANGE_SHA, runner)
        self.assertIn("fnd086-control-change-recompute.json", template_source)

        completed = subprocess.run(
            ["python3", str(TEMPLATE)],
            cwd=REPO,
            check=True,
            capture_output=True,
            text=True,
        )
        self.assertIn(PINNED_CONTROL_CHANGE_SHA, completed.stdout)

    def test_optional_runner_pins_new_path_shadow_sha(self) -> None:
        runner = OPTIONAL_RUNNER.read_text(encoding="utf-8")
        self.assertIn(PINNED_NEW_PATH_SHA, runner)
        self.assertIn("fnd086-new-path.json", runner)


if __name__ == "__main__":
    unittest.main()