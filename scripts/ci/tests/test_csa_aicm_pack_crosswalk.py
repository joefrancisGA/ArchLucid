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

SLUG_IN_BACKTICKS_RE = re.compile(r"`([a-z0-9][a-z0-9-]*)`")

FALSE_CLAIM_RE = re.compile(
    r"\b(?:CSA\s+)?(?:AICM|STAR)[\s-]+(?:aligned|certified|certification)\b",
    re.IGNORECASE,
)

# Pack rollup table: | Pack | Bundled slug | Status | ...
_BUNDLED_SLUG_COLUMN_INDEX = 2


def shipped_slugs_from_rollup(rollup_text: str) -> set[str]:
    slugs: set[str] = set()

    for line in rollup_text.splitlines():
        stripped = line.strip()

        if not stripped.startswith("|") or "**Shipped**" not in line:
            continue

        columns = [cell.strip() for cell in stripped.strip("|").split("|")]

        if len(columns) <= _BUNDLED_SLUG_COLUMN_INDEX:
            continue

        slug_cell = columns[_BUNDLED_SLUG_COLUMN_INDEX]
        slugs.update(SLUG_IN_BACKTICKS_RE.findall(slug_cell))

    return slugs


def bundled_manifest_stems(manifest: dict) -> set[str]:
    content_files = manifest["contentFiles"]

    return {Path(name).stem for name in content_files}


def slug_listed_in_bundled_manifest(slug: str, manifest_stems: set[str]) -> bool:
    if slug in manifest_stems:
        return True

    prefix = f"{slug}-"

    return any(stem.startswith(prefix) for stem in manifest_stems)


class CsaAicmPackCrosswalkTests(unittest.TestCase):
    def test_response_plan_and_rollup_exist(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file(), "CSA AICM response plan missing")
        self.assertTrue(ROLLUP.is_file(), "CSA AICM pack rollup missing")

    def test_rollup_references_only_bundled_pack_basenames_for_shipped_slugs(self) -> None:
        self.assertTrue(MANIFEST.is_file(), "bundled policy pack manifest missing")
        manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertIn("contentFiles", manifest)
        manifest_stems = bundled_manifest_stems(manifest)
        rollup_text = ROLLUP.read_text(encoding="utf-8")
        shipped_slugs = shipped_slugs_from_rollup(rollup_text)

        self.assertGreater(len(shipped_slugs), 0, "rollup must list at least one shipped slug")
        self.assertNotIn("frameworkMappings", shipped_slugs)

        for slug in shipped_slugs:
            self.assertTrue(
                slug_listed_in_bundled_manifest(slug, manifest_stems),
                f"shipped slug {slug} must resolve to a bundled manifest entry",
            )

    def test_rollup_and_ai_gov_pack_avoid_false_csa_star_certification_wording(self) -> None:
        rollup_text = ROLLUP.read_text(encoding="utf-8")
        self.assertIsNone(FALSE_CLAIM_RE.search(rollup_text))

        pack = json.loads(AI_GOV_RULES.read_text(encoding="utf-8"))
        pack_blob = json.dumps(pack)
        self.assertIsNone(FALSE_CLAIM_RE.search(pack_blob))
        self.assertNotIn("247 control", pack_blob.lower())


if __name__ == "__main__":
    unittest.main()