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
_MARKDOWN_EMPHASIS_RE = re.compile(r"[*_`]")

# Whitespace or typographic dash between entity and suffix; also hyphenated forms (e.g. AICM-aligned).
_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_CLAIM_RE = re.compile(
    rf"\b(?:CSA\s+)?(?:AICM|STAR){_FALSE_CLAIM_GLUE}"
    r"(?:aligned|certified|certification)\b",
    re.IGNORECASE,
)


def _table_columns(line: str) -> list[str]:
    stripped = line.strip()

    if not stripped.startswith("|"):
        return []

    return [cell.strip() for cell in stripped.strip("|").split("|")]


def _normalize_table_cell(cell: str) -> str:
    text = _MARKDOWN_EMPHASIS_RE.sub("", cell.lower())
    return re.sub(r"\s+", " ", text).strip()


def _status_cell_is_shipped(status_cell: str) -> bool:
    normalized = _normalize_table_cell(status_cell)

    if not normalized:
        return False

    if "not shipped" in normalized or normalized.startswith("not "):
        return False

    if normalized == "shipped":
        return True

    # Shipped rows may add a short parenthetical after the status keyword.
    shipped_prefix = normalized.split("(", 1)[0].strip()

    return shipped_prefix == "shipped"


def _primary_pack_rollup_table_lines(
    rollup_text: str,
) -> tuple[list[str], int, int]:
    lines = rollup_text.splitlines()
    header_index: int | None = None
    slug_index = -1
    status_index = -1

    for index, line in enumerate(lines):
        columns = _table_columns(line)

        if len(columns) < 3:
            continue

        lowered = [cell.lower() for cell in columns]

        if "pack slug" in lowered and "status" in lowered:
            header_index = index
            slug_index = lowered.index("pack slug")
            status_index = lowered.index("status")
            break

    if header_index is None:
        raise AssertionError("rollup table must contain Pack slug and Status header columns")

    table_lines: list[str] = []
    for line in lines[header_index + 1 :]:
        stripped = line.strip()

        if not stripped:
            break

        if not stripped.startswith("|"):
            break

        table_lines.append(line)

    return table_lines, slug_index, status_index


def shipped_slugs_from_rollup(rollup_text: str) -> set[str]:
    table_lines, slug_index, status_index = _primary_pack_rollup_table_lines(rollup_text)
    slugs: set[str] = set()

    for line in table_lines:
        columns = _table_columns(line)

        if len(columns) <= max(slug_index, status_index):
            continue

        if all(cell.replace("-", "").strip() == "" for cell in columns):
            continue

        status_cell = columns[status_index]

        if not _status_cell_is_shipped(status_cell):
            continue

        slug_cell = columns[slug_index]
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

    def test_status_cell_is_shipped_rejects_not_shipped_wording(self) -> None:
        self.assertFalse(_status_cell_is_shipped("Not shipped"))
        self.assertFalse(_status_cell_is_shipped("**Spec only**"))
        self.assertTrue(_status_cell_is_shipped("**Shipped**"))

    def test_false_claim_regex_catches_hyphenated_star_and_aicm_wording(self) -> None:
        self.assertIsNotNone(FALSE_CLAIM_RE.search("vendor is STAR-certified for workloads"))
        self.assertIsNotNone(FALSE_CLAIM_RE.search("product is AICM-aligned today"))
        self.assertIsNotNone(FALSE_CLAIM_RE.search("CSA STAR—certified deployment"))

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

        self.assertTrue(AI_GOV_RULES.is_file(), "AI governance sample policy pack rules file missing")
        pack_raw = AI_GOV_RULES.read_text(encoding="utf-8")
        self.assertIsNone(FALSE_CLAIM_RE.search(pack_raw))
        self.assertNotIn("247 control", pack_raw.lower())
        json.loads(pack_raw)


if __name__ == "__main__":
    unittest.main()