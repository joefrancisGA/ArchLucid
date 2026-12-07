#!/usr/bin/env python3
"""PR smoke runner must cover the same FND-119/120/121 dotnet harness family as the full optional runner."""

import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
FULL = REPO / "scripts/ci/run_optional_agent_slices.sh"
PR = REPO / "scripts/ci/run_optional_agent_slices_pr_smoke.sh"

OFFLINE_HARNESS_TOKEN = "Fnd119ContinuityOracleHarnessTests"
POLICY_TOKEN = "Fnd120PolicyOracleHarnessTests"
UNCERTAINTY_TOKEN = "Fnd121UncertaintyOracleHarnessTests"
COMMIT_GATE_TOKEN = "Fnd116CommitConflictGateTests"


class OptionalAgentSlicesPrSmokeParityTests(unittest.TestCase):
    def test_offline_oracle_dotnet_filters_present_in_both_runners(self) -> None:
        full_text = FULL.read_text(encoding="utf-8")
        pr_text = PR.read_text(encoding="utf-8")

        for token in (
            OFFLINE_HARNESS_TOKEN,
            POLICY_TOKEN,
            UNCERTAINTY_TOKEN,
            COMMIT_GATE_TOKEN,
        ):
            self.assertIn(token, full_text, msg=f"full runner missing {token}")
            self.assertIn(token, pr_text, msg=f"PR smoke missing {token}")


if __name__ == "__main__":
    unittest.main()