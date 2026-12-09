"""Guard CSA AICM rollup honesty: bundled slugs exist; no false STAR/AICM certification in corpus."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
MANIFEST = (
    REPO_ROOT
    / "ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json"
)
ROLLUP = REPO_ROOT / "docs/library/CSA_AICM_PACK_CROSSWALK_ROLLUP.md"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CSA_AICM_V1_1_RESPONSE_PLAN.md"
AI_GOV_RULES = REPO_ROOT / "docs/samples/policy-packs/ai-governance-responsible-ai-rules-v1.json"

REQUIRED_SHIPPED_SLUGS = (
    "ai-governance-responsible-ai",
    "agentic-ai-mcp",
    "security-architecture-baseline",
    "nist-csf-2-architecture",
)

FALSE_CLAIM_RE = re.compile(
    r"\b(?:CSA\s+)?(?:AICM|STAR)\s+(?:aligned|certified|certification)\b",
    re.IGNORECASE,
)


class CsaAicmPackCrosswalkTests(unittest.TestCase):
    def test_response_plan_and_rollup_exist(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file(), "CSA AICM response plan missing")
        self.assertTrue(ROLLUP.is_file(), "CSA AICM pack rollup missing")

    def test_rollup_references_only_bundled_pack_basenames_for_shipped_slugs(self) -> None:
        manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        basenames = {Path(name).stem for name in manifest["contentFiles"]}

        for slug in REQUIRED_SHIPPED_SLUGS:
            self.assertIn(slug, ROLLUP.read_text(encoding="utf-8"))
            self.assertIn(slug, basenames, f"slug {slug} must exist in bundled manifest")

    def test_rollup_and_ai_gov_pack_avoid_false_csa_star_certification_wording(self) -> None:
        rollup_text = ROLLUP.read_text(encoding="utf-8")
        self.assertIsNone(FALSE_CLAIM_RE.search(rollup_text))

        pack = json.loads(AI_GOV_RULES.read_text(encoding="utf-8"))
        pack_blob = json.dumps(pack)
        self.assertIsNone(FALSE_CLAIM_RE.search(pack_blob))
        self.assertNotIn("247 control", pack_blob.lower())


if __name__ == "__main__":
    unittest.main()