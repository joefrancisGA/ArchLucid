"""Guard MITRE ATT&CK v20 pin and SecureNow path-rank honesty (rank #5 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/mitre-attack-v20-ai-technique-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"
RANK_BUILDER = (
    REPO_ROOT
    / "ArchLucid.Application/InfraEvidence/SecureNowArchitect/SecurityEvidencePathRankExplanationBuilder.cs"
)

TECHNIQUE_ID_RE = re.compile(r"^T\d{4}(?:\.\d{3})?$")
PINNED_IDS = ("T1698", "T1699", "T1700", "T1608.007", "T1685.007")


class MitreAttackV20PathHonestyTests(unittest.TestCase):
    def test_pin_json_covers_rank_five_ai_techniques(self) -> None:
        self.assertTrue(PIN.is_file(), "technique pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("attackRelease"), "v20.0")
        techniques = document.get("techniques")
        self.assertIsInstance(techniques, list)
        ids = {item["id"] for item in techniques}
        self.assertEqual(ids, set(PINNED_IDS))
        for item in techniques:
            self.assertRegex(item["id"], TECHNIQUE_ID_RE)
            self.assertTrue(str(item["url"]).startswith("https://attack.mitre.org/"))

    def test_response_docs_exist_and_path_ranking_states_no_auto_technique_ids(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PATH_RANKING.is_file(), "SECURENOW_PATH_RANKING.md missing")
        ranking_text = PATH_RANKING.read_text(encoding="utf-8")
        self.assertIn("MITRE ATT&CK v20", ranking_text)
        self.assertIn("does not assign technique IDs", ranking_text)
        self.assertIn("auto-label paths", RESPONSE_PLAN.read_text(encoding="utf-8"))

    def test_rank_explanation_builder_source_has_no_hardcoded_attack_technique_ids(self) -> None:
        self.assertTrue(RANK_BUILDER.is_file(), "rank explanation builder source missing")
        source = RANK_BUILDER.read_text(encoding="utf-8")
        for technique_id in PINNED_IDS:
            self.assertNotIn(technique_id, source)
        self.assertNotIn("ATT&CK", source)
        self.assertNotIn("MITRE", source)


if __name__ == "__main__":
    unittest.main()