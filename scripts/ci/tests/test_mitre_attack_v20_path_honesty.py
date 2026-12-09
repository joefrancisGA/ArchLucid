"""Guard MITRE ATT&CK v20 pin and SecureNow path-rank honesty (rank #5 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

try:
    from .ci_test_helpers import REPO_ROOT
except ImportError:
    from ci_test_helpers import REPO_ROOT

PIN = REPO_ROOT / "docs/library/mitre-attack-v20-ai-technique-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"
RANK_BUILDER = (
    REPO_ROOT
    / "ArchLucid.Application/InfraEvidence/SecureNowArchitect/SecurityEvidencePathRankExplanationBuilder.cs"
)

TECHNIQUE_ID_RE = re.compile(r"^T\d{4}(?:\.\d{3})?$")
EXPECTED_TECHNIQUE_COUNT = 5
EXPECTED_PINNED_TECHNIQUE_IDS = frozenset(
    {
        "T1698",
        "T1699",
        "T1700",
        "T1608.007",
        "T1685.007",
    }
)


def pinned_technique_ids_from_pin(document: dict) -> list[str]:
    techniques = document.get("techniques")
    if not isinstance(techniques, list):
        raise AssertionError("techniques must be a list")

    ids: list[str] = []
    for index, item in enumerate(techniques):
        if not isinstance(item, dict):
            raise AssertionError(f"techniques[{index}] must be an object")

        technique_id = item.get("id")
        if not isinstance(technique_id, str) or not technique_id:
            raise AssertionError(f"techniques[{index}] must include a non-empty id string")

        ids.append(technique_id)

    return ids


class MitreAttackV20PathHonestyTests(unittest.TestCase):
    def test_pin_json_covers_rank_five_ai_techniques(self) -> None:
        self.assertTrue(PIN.is_file(), "technique pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("attackRelease"), "v20.0")
        techniques = document.get("techniques")
        self.assertIsInstance(techniques, list)
        self.assertEqual(len(techniques), EXPECTED_TECHNIQUE_COUNT)
        ids = pinned_technique_ids_from_pin(document)
        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(set(ids), EXPECTED_PINNED_TECHNIQUE_IDS)
        for index, item in enumerate(techniques):
            self.assertIsInstance(item, dict, f"techniques[{index}] must be an object")
            technique_id = item.get("id")
            self.assertIsInstance(technique_id, str)
            self.assertRegex(technique_id, TECHNIQUE_ID_RE)
            url = item.get("url")
            self.assertIsInstance(url, str, f"techniques[{index}] must include url string")
            self.assertTrue(url.startswith("https://attack.mitre.org/"))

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
        document = json.loads(PIN.read_text(encoding="utf-8"))
        pinned_ids = pinned_technique_ids_from_pin(document)
        source = RANK_BUILDER.read_text(encoding="utf-8")
        for technique_id in pinned_ids:
            self.assertNotIn(technique_id, source)


if __name__ == "__main__":
    unittest.main()