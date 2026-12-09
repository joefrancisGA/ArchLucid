"""Guard MITRE ATT&CK v20 pin and SecureNow path-rank honesty (rank #5 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

try:
    from .ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
    )
except ImportError:
    from ci_test_helpers import REPO_ROOT, first_non_negated_pattern_match, join_honesty_corpus

PIN = REPO_ROOT / "docs/library/mitre-attack-v20-ai-technique-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
RANK_BUILDER = (
    REPO_ROOT
    / "ArchLucid.Application/InfraEvidence/SecureNowArchitect/SecurityEvidencePathRankExplanationBuilder.cs"
)

TECHNIQUE_ID_RE = re.compile(r"^T\d{4}(?:\.\d{3})?$")
_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_MITRE_ATTACK_COVERAGE_RE = re.compile(
    rf"\b(?:MITRE[\s-]+ATT&CK|ATT&CK){_FALSE_CLAIM_SEPARATOR}(?:coverage|detects|detection)\b",
    re.IGNORECASE,
)
FALSE_MAPPED_TO_ATTACK_RE = re.compile(
    r"\b(?:mapped|maps)\s+to\s+(?:MITRE|ATT&CK)\b",
    re.IGNORECASE,
)


def validate_pinned_techniques(document: dict) -> list[str]:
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

        if not TECHNIQUE_ID_RE.fullmatch(technique_id):
            raise AssertionError(f"techniques[{index}].id has unexpected format: {technique_id!r}")

        url = item.get("url")
        if not isinstance(url, str) or not url.startswith("https://attack.mitre.org/"):
            raise AssertionError(f"techniques[{index}] must include attack.mitre.org url")

        ids.append(technique_id)

    return ids


class MitreAttackV20PathHonestyTests(unittest.TestCase):
    def test_false_mitre_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "SA09-rank-v1 does not assign technique IDs and provides no ATT&CK coverage score.",
                FALSE_MITRE_ATTACK_COVERAGE_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Paths are not mapped to MITRE tactics automatically.",
                FALSE_MAPPED_TO_ATTACK_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Rank prose does not provide ATT&CK coverage.",
                FALSE_MITRE_ATTACK_COVERAGE_RE,
            )
        )

    def test_pin_json_covers_rank_five_ai_techniques(self) -> None:
        self.assertTrue(PIN.is_file(), "technique pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("attackRelease"), "v20.0")
        techniques = document.get("techniques")
        self.assertIsInstance(techniques, list)
        ids = validate_pinned_techniques(document)
        self.assertEqual(len(ids), len(techniques))
        self.assertGreaterEqual(len(ids), 1)
        self.assertEqual(len(ids), len(set(ids)))

    def test_response_docs_exist_and_path_ranking_states_no_auto_technique_ids(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PATH_RANKING.is_file(), "SECURENOW_PATH_RANKING.md missing")
        ranking_text = PATH_RANKING.read_text(encoding="utf-8")
        self.assertIn("MITRE ATT&CK v20", ranking_text)
        self.assertIn("does not assign technique IDs", ranking_text)
        self.assertIn("auto-label paths", RESPONSE_PLAN.read_text(encoding="utf-8"))
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
        )
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_MITRE_ATTACK_COVERAGE_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_MAPPED_TO_ATTACK_RE))

    def test_h2_index_links_mitre_attack_v20_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("MITRE_ATTACK_V20_RESPONSE_PLAN.md", h2_text)
        self.assertIn("mitre-attack-v20-ai-technique-pin.json", h2_text)

    def test_rank_explanation_builder_source_has_no_hardcoded_attack_technique_ids(self) -> None:
        self.assertTrue(RANK_BUILDER.is_file(), "rank explanation builder source missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        pinned_ids = validate_pinned_techniques(document)
        source = RANK_BUILDER.read_text(encoding="utf-8")
        for technique_id in pinned_ids:
            self.assertNotIn(technique_id, source)


if __name__ == "__main__":
    unittest.main()