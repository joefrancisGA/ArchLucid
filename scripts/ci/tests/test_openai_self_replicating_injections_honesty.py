"""Guard OpenAI self-replicating injections pin and honesty (rank #25 platform slice)."""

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
except ModuleNotFoundError:
    from ci_test_helpers import (
        REPO_ROOT,
        first_non_negated_pattern_match,
        join_honesty_corpus,
        normalize_honesty_negation_prefix,
    )

PIN = REPO_ROOT / "docs/library/openai-self-replicating-injections-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/OPENAI_SELF_REPLICATING_INJECTIONS_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/OPENAI_SELF_REPLICATING_INJECTIONS_PLATFORM_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,\-]+"
FALSE_OPENAI_CLAIM_RE = re.compile(
    rf"\bOpenAI{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliance|compliant|validated|endorsed|partner)\b",
    re.IGNORECASE,
)
FALSE_SELF_REPLICATION_ENGINE_RE = re.compile(
    r"\bArchLucid\s+(?:detects|disinfects|prevents|blocks)\s+"
    r"(?:(?:self[\s-]replicating\s+)(?:prompt\s+)?|(?:prompt\s+)(?:self[\s-]replicating\s+)?)injections?\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "replication-through-channels",
    "document-intake-untrusted",
    "outbound-connector-propagation",
    "research-disclosure-no-incident",
    "separate-from-rank-3-owasp-llm",
)
PLAN_SCOPE_NOT_OPENAI_PARTNERSHIP_RE = re.compile(
    r"not\s+an?\s+openai\s+safety\s+partnership",
    re.IGNORECASE,
)
PIN_SCOPE_NOT_DISINFECTION = "do not prove customer documents are free"


def _markdown_plain(text: str) -> str:
    return normalize_honesty_negation_prefix(text.replace("\n", " ")).lower()


class OpenAiSelfReplicatingInjectionsHonestyTests(unittest.TestCase):
    def test_false_openai_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "We are not OpenAI certified for your tenant.",
                FALSE_OPENAI_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim OpenAI validated our safety program.",
                FALSE_OPENAI_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ArchLucid prevents self-replicating prompt injections in customer files.",
                FALSE_SELF_REPLICATION_ENGINE_RE,
            )
        )

    def test_false_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Procurement lists OpenAI compliance as a platform feature.",
                FALSE_OPENAI_CLAIM_RE,
            )
        )
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid detects self-replicating prompt injections in uploads.",
                FALSE_SELF_REPLICATION_ENGINE_RE,
            )
        )

    def test_theme_pin_lists_five_self_replication_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 25)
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

        # Pin theme order matches crosswalk table and response plan narrative.
        self.assertEqual(tuple(theme_ids), EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_DISINFECTION, scope.lower())

    def test_docs_exist_without_false_openai_or_disinfection_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_OPENAI_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SELF_REPLICATION_ENGINE_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIsNotNone(PLAN_SCOPE_NOT_OPENAI_PARTNERSHIP_RE.search(plan_plain))
        self.assertIn("eval-datasets/prompt-injection", crosswalk_text)

    def test_h2_index_links_openai_self_replicating_injections_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("OPENAI_SELF_REPLICATING_INJECTIONS_RESPONSE_PLAN.md", h2_text)
        self.assertIn("openai-self-replicating-injections-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()