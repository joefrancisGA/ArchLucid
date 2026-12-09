"""Guard OWASP Agent Control Standard pin and honesty (rank #15 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

try:
    from .ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus
except ImportError:
    from ci_test_helpers import first_non_negated_pattern_match, join_honesty_corpus

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/owasp-agent-control-standard-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/OWASP_AGENT_CONTROL_STANDARD_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/OWASP_AGENT_CONTROL_STANDARD_2026_PLATFORM_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212-]+"
_FALSE_OWASP_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_OWASP_CLAIM_RE = re.compile(
    rf"\bOWASP{_FALSE_OWASP_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|certified|certification|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_ACS_CERTIFIED_RE = re.compile(
    r"\bACS[\s-]*(?:certified|certification|compliant|validated)\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "runtime-middleware-hooks",
    "portable-safety-policy",
    "tool-allowlist-comparison",
    "separate-from-llm-top10-rank-3",
    "evidence-not-acs-conformity-claim",
)
SCOPE_NOT_OWASP_ACS_CONFORMITY = "not an owasp acs conformity assessment"
PIN_SCOPE_NOT_OWASP_ENDORSEMENT = "not owasp endorsement"
EXPECTED_SOURCE_URL = "https://genai.owasp.org/resource/agent-control-standard-acs/"


def _first_false_owasp_claim(text: str) -> re.Match[str] | None:
    for pattern in (FALSE_OWASP_CLAIM_RE, FALSE_ACS_CERTIFIED_RE):
        match = first_non_negated_pattern_match(text, pattern)

        if match is not None:
            return match

    return None


def _markdown_plain(text: str) -> str:
    return text.replace("*", "").lower()


class OwaspAgentControlStandard2026HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_acs_themes(self) -> None:
        self.assertTrue(PIN.is_file())
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 15)
        self.assertEqual(document.get("sourceLandingPage"), EXPECTED_SOURCE_URL)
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
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_OWASP_ENDORSEMENT, scope.lower())
        self.assertIn(SCOPE_NOT_OWASP_ACS_CONFORMITY, scope.lower())

    def test_docs_exist_without_false_owasp_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        self.assertTrue(PIN.is_file())
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        self.assertIsNone(_first_false_owasp_claim(combined))
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(SCOPE_NOT_OWASP_ACS_CONFORMITY, plan_plain)
        self.assertIn("OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md", RESPONSE_PLAN.read_text(encoding="utf-8"))

    def test_h2_index_links_owasp_acs_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("OWASP_AGENT_CONTROL_STANDARD_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("owasp-agent-control-standard-2026-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()