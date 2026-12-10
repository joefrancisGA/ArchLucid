"""Guard ENISA AI-assisted software development draft pin and honesty (rank #27 slice)."""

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

PIN = REPO_ROOT / "docs/library/enisa-ai-assisted-software-dev-draft-pin.json"
RESPONSE_PLAN = REPO_ROOT / "docs/library/ENISA_AI_ASSISTED_SOFTWARE_DEV_RESPONSE_PLAN.md"
CROSSWALK = REPO_ROOT / "docs/library/ENISA_AI_ASSISTED_SOFTWARE_DEV_PLATFORM_CROSSWALK.md"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
CLAIM_BOUNDARY = REPO_ROOT / "docs/library/PUBLIC_CLAIM_BOUNDARY_GUIDE.md"

_FALSE_CLAIM_SEPARATOR = r"[\s\u00A0\u2010-\u2015\u2212:,/-]+"
_FALSE_ENISA_POSSESSIVE = r"(?:['\u2019]s)?"
FALSE_ENISA_CLAIM_RE = re.compile(
    rf"\bENISA{_FALSE_ENISA_POSSESSIVE}{_FALSE_CLAIM_SEPARATOR}"
    r"(?:aligned|alignment|certification|certified|compliance|compliant|approved|endorsed|validated)\b",
    re.IGNORECASE,
)
FALSE_SECURE_CODE_CERT_RE = re.compile(
    r"\bArchLucid\s+(?:certifies|guarantees)\s+(?:secure|security[\s-]reviewed)\s+"
    r"(?:AI[\s-]generated|agent[\s-]generated)\s+code\b",
    re.IGNORECASE,
)
EXPECTED_THEME_IDS = (
    "functional-code-not-security-evidence",
    "security-in-task-prompt",
    "security-in-human-review",
    "security-in-verification",
    "draft-advisory-separate-from-final",
)
SCOPE_NOT_ENISA_CONFORMITY = "not an enisa conformity assessment"
PIN_SCOPE_NOT_SECURE_CODE_CERT = "not a secure code certification"


def _markdown_plain(text: str) -> str:
    plain = text.replace("\n", " ")
    plain = plain.replace("*", "").replace("_", "").replace("`", "")
    plain = plain.replace(">", " ")

    return re.sub(r"\s+", " ", plain).lower()


class EnisaAiAssistedSoftwareDevHonestyTests(unittest.TestCase):
    def test_false_enisa_claim_scan_skips_negated_disclaimers(self) -> None:
        self.assertIsNone(
            first_non_negated_pattern_match(
                "**Do not** claim ENISA aligned for AI-assisted development.",
                FALSE_ENISA_CLAIM_RE,
            )
        )
        self.assertIsNone(
            first_non_negated_pattern_match(
                "Do not claim: ENISA compliant without assessor evidence.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

    def test_false_enisa_claim_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "Datasheet lists ENISA certified AI coding workflow.",
                FALSE_ENISA_CLAIM_RE,
            )
        )

    def test_false_secure_code_cert_scan_finds_non_negated_matches(self) -> None:
        self.assertIsNotNone(
            first_non_negated_pattern_match(
                "ArchLucid certifies secure AI-generated code on every merge.",
                FALSE_SECURE_CODE_CERT_RE,
            )
        )

    def test_theme_pin_lists_five_advisory_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"theme pin missing: {PIN}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), 27)
        self.assertEqual(document.get("documentStatus"), "draft")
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
        pin_scope_plain = normalize_honesty_negation_prefix(document.get("scope", "")).lower()
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, pin_scope_plain)
        self.assertIn(PIN_SCOPE_NOT_SECURE_CODE_CERT, pin_scope_plain)

    def test_docs_exist_without_false_enisa_or_secure_code_wording(self) -> None:
        self.assertTrue(PIN.is_file())
        self.assertTrue(RESPONSE_PLAN.is_file())
        self.assertTrue(CROSSWALK.is_file())
        response_text = RESPONSE_PLAN.read_text(encoding="utf-8")
        crosswalk_text = CROSSWALK.read_text(encoding="utf-8")
        pin_text = PIN.read_text(encoding="utf-8")
        combined = join_honesty_corpus(response_text, crosswalk_text, pin_text)
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_ENISA_CLAIM_RE))
        self.assertIsNone(first_non_negated_pattern_match(combined, FALSE_SECURE_CODE_CERT_RE))
        plan_plain = _markdown_plain(response_text)
        self.assertIn(SCOPE_NOT_ENISA_CONFORMITY, plan_plain)
        self.assertIn("PUBLIC_CLAIM_BOUNDARY_GUIDE.md", crosswalk_text)
        self.assertIn("draft", response_text.lower())

    def test_h2_index_links_enisa_ai_assisted_software_dev_plan(self) -> None:
        self.assertTrue(H2_INDEX.is_file(), "H2 security publications index missing")
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn("ENISA_AI_ASSISTED_SOFTWARE_DEV_RESPONSE_PLAN.md", h2_text)
        self.assertIn("enisa-ai-assisted-software-dev-draft-pin.json", h2_text)
        self.assertRegex(h2_text, r"\*\*Rank 27\b")

    def test_claim_boundary_guide_still_avoids_enisa_certification(self) -> None:
        self.assertTrue(CLAIM_BOUNDARY.is_file(), "PUBLIC_CLAIM_BOUNDARY_GUIDE.md missing")
        boundary_text = CLAIM_BOUNDARY.read_text(encoding="utf-8")
        self.assertIsNone(
            first_non_negated_pattern_match(join_honesty_corpus(boundary_text), FALSE_ENISA_CLAIM_RE)
        )


if __name__ == "__main__":
    unittest.main()