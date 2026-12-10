"""Guard CISA agentic offensive frameworks alert pin and honesty (rank #19 slice)."""

from __future__ import annotations

import json
import re
import unittest

try:
    from .ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )
except ImportError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )

PIN = REPO_ROOT / "docs/library/cisa-agentic-offensive-frameworks-alert-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_SECURENOW_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
PATH_RANKING = REPO_ROOT / "docs/library/SECURENOW_PATH_RANKING.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
FALSE_CISA_ALERT_COMPLIANCE_RE = re.compile(
    rf"\bCISA{_FALSE_CLAIM_SEPARATOR}alert{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|validated|coverage)\b",
    re.IGNORECASE,
)
FALSE_DETECTS_OFFENSIVE_FRAMEWORK_RE = re.compile(
    r"\b(?:detects?|identifies?|discovers?|flags?)\s+(?:agentic\s+)?offensive\s+frameworks?\b",
    re.IGNORECASE,
)
FALSE_BLOCKS_AGENTIC_ATTACK_RE = re.compile(
    r"\b(?:blocks?|quarantines?|stops?|prevents?)\s+(?:malicious\s+)?agentic\s+(?:offensive\s+)?frameworks?\b",
    re.IGNORECASE,
)
FALSE_ALERT_COVERAGE_RE = re.compile(
    r"\b(?:implements|provides|offers)\s+CISA{_FALSE_CLAIM_SEPARATOR}alert{_FALSE_CLAIM_SEPARATOR}coverage\b".format(
        _FALSE_CLAIM_SEPARATOR=_FALSE_CLAIM_SEPARATOR
    ),
    re.IGNORECASE,
)
FALSE_CISA_AGENTIC_PATTERNS = (
    FALSE_CISA_ALERT_COMPLIANCE_RE,
    FALSE_DETECTS_OFFENSIVE_FRAMEWORK_RE,
    FALSE_BLOCKS_AGENTIC_ATTACK_RE,
    FALSE_ALERT_COVERAGE_RE,
)
EXPECTED_THEME_IDS = (
    "frameworks-in-operational-use",
    "exposure-and-privilege-on-targets",
    "no-runtime-framework-detection",
    "cited-path-before-findings",
    "machine-speed-triage-not-new-engine",
)
SCOPE_NOT_ALERT_CONFORMITY = "cisa alert conformity assessment"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


def _first_false_cisa_agentic_claim(text: str) -> re.Match[str] | None:
    for pattern in FALSE_CISA_AGENTIC_PATTERNS:
        match = first_non_negated_pattern_match(text, pattern)

        if match is not None:
            return match

    return None


class CisaAgenticOffensiveFrameworksHonestyTests(unittest.TestCase):
    def test_false_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            _first_false_cisa_agentic_claim("This is not CISA alert certified."),
        )
        self.assertIsNone(
            _first_false_cisa_agentic_claim("This is not a CISA alert conformity assessment."),
        )
        self.assertIsNone(
            _first_false_cisa_agentic_claim("This is not CISA alert compliant."),
        )
        self.assertIsNone(
            _first_false_cisa_agentic_claim("SecureNow does not detect offensive frameworks at runtime."),
        )
        self.assertIsNotNone(
            _first_false_cisa_agentic_claim("SecureNow detects agentic offensive frameworks automatically."),
        )
        self.assertIsNotNone(
            _first_false_cisa_agentic_claim("Product is CISA alert certified for agentic defense."),
        )

    def test_pin_lists_five_defender_themes(self) -> None:
        self.assertTrue(PIN.is_file(), "alert pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 19)
        themes = document.get("themes")
        self.assertIsInstance(themes, list)
        self.assertEqual(len(themes), 5)
        theme_ids: list[str] = []
        for index, item in enumerate(themes):
            self.assertIsInstance(item, dict, f"themes[{index}] must be an object")
            theme_id = item.get("id")
            self.assertIsInstance(theme_id, str, f"themes[{index}] must include id string")
            self.assertTrue(theme_id, f"themes[{index}].id must be non-empty")
            theme_ids.append(theme_id)

        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        self.assertIn(SCOPE_NOT_ALERT_CONFORMITY, document.get("scope", "").lower())

    def test_response_docs_avoid_false_cisa_agentic_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(_first_false_cisa_agentic_claim(combined))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_ALERT_CONFORMITY, plan_plain)
        self.assertIn("do not claim securenow detects", plan_plain)
        self.assertIn("cited path", crosswalk_text.lower())

    def test_h2_index_links_cisa_agentic_offensive_frameworks_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md", h2_text)
        self.assertIn("cisa-agentic-offensive-frameworks-alert-pin.json", h2_text)

    def test_path_ranking_references_rank_19_correspondence(self) -> None:
        self.assertTrue(PATH_RANKING.is_file(), "SECURENOW_PATH_RANKING.md missing")
        ranking_text = PATH_RANKING.read_text(encoding="utf-8")
        self.assertIn("Rank **#19**", ranking_text)
        self.assertIn("CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md", ranking_text)
        self.assertIsNone(_first_false_cisa_agentic_claim(ranking_text))


if __name__ == "__main__":
    unittest.main()