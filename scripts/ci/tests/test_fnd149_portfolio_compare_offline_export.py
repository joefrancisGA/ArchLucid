"""CI: FND-149 portfolio compare offline export CLI emits the canonical envelope."""

from __future__ import annotations

import json
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / "scripts/assurance/fnd149-portfolio-compare-offline-export/ArchLucidPortfolioCompareOfflineExport.csproj"
RELEASE = "b" * 40
RUN_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"


class Fnd149PortfolioCompareOfflineExportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release"], cwd=ROOT, check=True)
        candidates = sorted((PROJECT.parent / "bin/Release").glob("*/ArchLucidPortfolioCompareOfflineExport.dll"))
        if not candidates:
            raise FileNotFoundError("ArchLucidPortfolioCompareOfflineExport.dll was not built.")
        cls.dll = candidates[-1]

    def test_cli_maps_compare_response_to_export_scope(self):
        compare = {
            "secondOrderBlocksRecommendation": True,
            "advisoryGaps": ["second_order_per_option_contingency_simulated"],
            "secondOrderAdvisoryGaps": [],
            "perOptionConcentrationContingencySimulations": [
                {
                    "optionId": "resource:a",
                    "matchedContingencyDeltas": [{"definiteNewCriticalOutages": ["svc-1"]}],
                    "evidenceGaps": [],
                }
            ],
            "perOptionConcentrationGraphPreviews": [],
        }
        payload = json.dumps(compare, separators=(",", ":")).encode("utf-8")
        completed = subprocess.run(
            ["dotnet", str(self.dll), RUN_ID, RELEASE],
            input=payload,
            capture_output=True,
            check=True,
        )
        document = json.loads(completed.stdout.decode("utf-8"))
        self.assertEqual(1, document["schemaVersion"])
        self.assertEqual("fnd149-portfolio-compare-per-option-export", document["scope"])
        self.assertEqual(RELEASE, document["releaseSha"])
        self.assertEqual(RUN_ID, document["runId"])
        self.assertEqual(1, len(document["perOptionConcentrationContingencySimulations"]))


if __name__ == "__main__":
    unittest.main()