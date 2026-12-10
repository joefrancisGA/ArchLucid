"""Guard UK NCSC agentic AI risk pin and honesty (rank #17 slice)."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
PIN = REPO_ROOT / "docs/library/ncsc-agentic-ai-risk-2026-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/NCSC_AGENTIC_AI_RISK_2026_PRODUCT_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

_FALSE_CLAIM_GLUE = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
FALSE_NCSC_CERT_RE = re.compile(
    rf"\b(?:UK\s+)?NCSC{_FALSE_CLAIM_GLUE}"
    r"(?:certified|certification|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_NCSC_AGENTIC_ALIGNED_RE = re.compile(
    r"\bfollows\s+NCSC\s+agentic\s+AI\s+guidance\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "scale-controls-to-autonomy",
    "sandbox-runtime-boundary",
    "human-accountability",
    "beyond-prompt-only-defenses",
    "separate-from-enisa-soc-agentic-rank-6",
)
PIN_SCOPE_NOT_NCSC_ENDORSEMENT = "not ncsc endorsement"
PIN_SCOPE_NOT_NCSC_CONFORMITY = "not an ncsc conformity assessment"
PLAN_SCOPE_NOT_NCSC_ATTESTATION = "not uk government or ncsc attestation"
EXPECTED_SOURCE_PDF = (
    "https://www.ncsc.gov.uk/sites/default/files/2026-08/Managing-the-cyber-risk-of-agentic-AI_0.pdf"
)


def _join_corpus(*parts: str) -> str:
    return "\n\n".join(parts)


def _first_false_ncsc_claim(text: str) -> re.Match[str] | None:
    for pattern in (FALSE_NCSC_CERT_RE, FALSE_NCSC_AGENTIC_ALIGNED_RE):
        match = pattern.search(text)

        if match is not None:
            return match

    return None


def _markdown_plain(text: str) -> str:
    # Normalize away harmless Markdown formatting differences so disclaimer checks
    # are resilient to wrapping/spacing/emphasis changes.
    text = re.sub(r"[*_`]+", "", text)
    text = re.sub(r"\s+", " ", text).strip()
    return text.lower()


class NcscAgenticAiRisk2026HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_ncsc_themes(self) -> None:
        self.assertTrue(PIN.is_file(), "NCSC agentic risk pin JSON missing")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 17)
        self.assertEqual(document.get("sourcePdf"), EXPECTED_SOURCE_PDF)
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

        self.assertCountEqual(theme_ids, EXPECTED_THEME_IDS)
        scope = document.get("scope", "")
        self.assertIn(PIN_SCOPE_NOT_NCSC_ENDORSEMENT, scope.lower())
        self.assertIn(PIN_SCOPE_NOT_NCSC_CONFORMITY, scope.lower())

    def test_docs_exist_without_false_ncsc_certification_wording(self) -> None:
        self.assertTrue(RESPONSE_PLAN.is_file(), "NCSC agentic response plan missing")
        self.assertTrue(CROSSWALK.is_file(), "NCSC agentic product crosswalk missing")
        combined = _join_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        match = _first_false_ncsc_claim(combined)
        if match is not None:
            start, end = match.span()
            window = 80
            snippet_start = max(0, start - window)
            snippet_end = min(len(combined), end + window)
            context = combined[snippet_start:snippet_end].replace("\n", "\\n")
            self.fail(
                "False NCSC certification/endorsement-style wording detected. "
                f"Matched: {match.group(0)!r} at span=({start}, {end}). "
                f"Context: {context!r}"
            )
        self.assertIsNone(match)
        plan_plain = _markdown_plain(RESPONSE_PLAN.read_text(encoding="utf-8"))
        self.assertIn(PLAN_SCOPE_NOT_NCSC_ATTESTATION, plan_plain)
        self.assertIn("agentic-ai-mcp", CROSSWALK.read_text(encoding="utf-8"))

    def test_h2_index_links_ncsc_agentic_ai_response_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertIn("NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md", h2_text)
        self.assertIn("ncsc-agentic-ai-risk-2026-pin.json", h2_text)


if __name__ == "__main__":
    unittest.main()