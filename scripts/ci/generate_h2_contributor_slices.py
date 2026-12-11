#!/usr/bin/env python3
"""Generate H2 contributor slices (plan, pin, crosswalk, honesty test) for ranked rows."""

from __future__ import annotations

import argparse
import json
import re
import textwrap
from dataclasses import dataclass
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
H2_PATH = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"
LIBRARY = REPO_ROOT / "docs/library"
TESTS = REPO_ROOT / "scripts/ci/tests"

TABLE_ROW_RE = re.compile(
    r"^\|\s*(?P<rank>\d+)\s*\|\s*(?P<score>\d+)\s*\|\s*(?P<date>[^|]+)\|\s*"
    r"\[(?P<title>[^\]]+)\]\((?P<url>[^)]+)\)\s*\|\s*(?P<publisher>[^|]+)\|\s*"
    r"(?P<kind>[^|]+)\|\s*(?P<surface>[^|]+)\|\s*(?P<why>[^|]+)\s*\|\s*$"
)

QUICK_LINK_ANCHOR = "**Interactive copy:**"


@dataclass(frozen=True)
class H2Row:
    rank: int
    score: int
    date: str
    title: str
    url: str
    publisher: str
    kind: str
    surface: str
    why: str


def parse_table(h2_text: str) -> list[H2Row]:
    rows: list[H2Row] = []
    for line in h2_text.splitlines():
        match = TABLE_ROW_RE.match(line.strip())
        if not match:
            continue
        rows.append(
            H2Row(
                rank=int(match.group("rank")),
                score=int(match.group("score")),
                date=match.group("date").strip(),
                title=match.group("title").strip(),
                url=match.group("url").strip(),
                publisher=match.group("publisher").strip(),
                kind=match.group("kind").strip(),
                surface=match.group("surface").strip(),
                why=match.group("why").strip(),
            )
        )
    return rows


def crosswalk_suffix(surface: str) -> str:
    if surface == "SecureNow":
        return "SECURENOW_CROSSWALK"
    if surface == "Platform":
        return "PLATFORM_CROSSWALK"
    if surface == "Both":
        return "PRODUCT_CROSSWALK"
    return "ARCHITECTURE_CROSSWALK"


def short_label(title: str, rank: int) -> str:
    label = title
    if len(label) > 72:
        label = label[:69] + "…"
    return label


def plan_prefix(row: H2Row) -> str:
    title = row.title
    arxiv = re.search(r"arXiv:(\d{4}\.\d+)", row.publisher, re.I)
    if arxiv or "arxiv.org" in row.url.lower():
        arxiv_id = re.search(r"arxiv\.org/abs/(\d{4}\.\d+)", row.url, re.I)
        id_part = (arxiv_id.group(1) if arxiv_id else f"rank{row.rank}").replace(".", "_")
        words = re.sub(r"[^a-zA-Z0-9]+", " ", title).strip().upper().split()
        abbrev = "_".join(words[:6]) if words else "PREPRINT"
        return f"ARXIV_{id_part}_{abbrev}"[:80]

    sp = re.search(r"SP\s*800[\s\-/]*(\d+)", title, re.I)
    if sp:
        num = sp.group(1)
        rev = re.search(r"Rev\.\s*(\d+)", title, re.I)
        rev_part = f"_REV{rev.group(1)}" if rev else ""
        tail_words = re.sub(r"[^a-zA-Z0-9]+", " ", title).upper().split()
        tail = "_".join([w for w in tail_words if w not in {"SP", "800", num, "REV", rev.group(1) if rev else ""}][:5])
        draft = "_DRAFT" if "draft" in title.lower() or "/ipd" in row.url.lower() else ""
        return f"NIST_SP_800_{num}{rev_part}_{tail}{draft}"[:80]

    if "NCSC" in row.publisher or "ncsc.gov.uk" in row.url:
        words = re.sub(r"[^a-zA-Z0-9]+", " ", title).upper().split()[:6]
        return f"NCSC_{'_'.join(words)}"[:80]

    if "CISA" in row.publisher or "cisa.gov" in row.url:
        words = re.sub(r"[^a-zA-Z0-9]+", " ", title).upper().split()[:6]
        return f"CISA_{'_'.join(words)}"[:80]

    if "AISI" in row.publisher or "aisi.gov.uk" in row.url:
        words = re.sub(r"[^a-zA-Z0-9]+", " ", title).upper().split()[:6]
        return f"UK_AISI_{'_'.join(words)}"[:80]

    words = re.sub(r"[^a-zA-Z0-9]+", " ", title).upper().split()[:8]
    return f"H2_RANK_{row.rank:03d}_{'_'.join(words)}"[:80]


def pin_slug(plan_prefix_value: str) -> str:
    return re.sub(r"_+", "-", plan_prefix_value.lower()).strip("-")[:72] + "-pin.json"


def test_module(plan_prefix_value: str) -> str:
    slug = re.sub(r"_+", "_", plan_prefix_value.lower()).strip("_")
    return f"test_{slug}_honesty.py"


def theme_ids_and_labels(row: H2Row) -> list[tuple[str, str, str]]:
    why_sentences = [part.strip() for part in re.split(r"(?<=[.!?])\s+", row.why) if part.strip()]
    while len(why_sentences) < 5:
        why_sentences.append(row.why)
    themes: list[tuple[str, str, str]] = []
    for index in range(5):
        sid = f"theme-{index + 1}"
        label = f"Buyer signal {index + 1}"
        summary = why_sentences[index]
        themes.append((sid, label, summary))
    themes[0] = ("buyer-signal", "Primary buyer signal", why_sentences[0])
    themes[1] = ("evidence-in-review", "Declared evidence in review", why_sentences[1])
    themes[2] = ("honest-limits", "Honest product limits", why_sentences[2])
    themes[3] = ("separate-from-attestation", "Separate from attestation", why_sentences[3])
    themes[4] = ("not-certification", "Not certification or conformity", why_sentences[4])
    return themes


def conformity_disclaimer(row: H2Row) -> str:
    if row.kind == "Preprint":
        return "not an official control baseline and not a product conformity assessment"
    if "NIST" in row.publisher:
        return "not a NIST conformity assessment"
    if "NCSC" in row.publisher:
        return "not an NCSC conformity assessment"
    if "CISA" in row.publisher:
        return "not a CISA conformity assessment"
    if "ENISA" in row.publisher:
        return "not an ENISA conformity assessment"
    return "not a regulatory conformity assessment"


def scope_header(row: H2Row) -> str:
    surface_phrase = {
        "ArchLucid": "ArchLucid",
        "SecureNow": "SecureNow",
        "Platform": "hosted platform",
        "Both": "ArchLucid and SecureNow",
    }.get(row.surface, "ArchLucid")
    disclaimer = conformity_disclaimer(row)
    return (
        f"> **Scope:** Contributor-response plan for H2 rank **#{row.rank}** — "
        f"[{row.title}]({row.url}) ({row.publisher}, {row.date.strip()}). "
        f"**{surface_phrase}** buyer honesty. Not legal advice and **not** {disclaimer}."
    )


def write_plan(row: H2Row, prefix: str, crosswalk_file: str, pin_file: str) -> None:
    path = LIBRARY / f"{prefix}_RESPONSE_PLAN.md"
    if path.is_file():
        return
    crosswalk_kind = crosswalk_suffix(row.surface).replace("_CROSSWALK", "").lower().replace("_", " ")
    body = f"""{scope_header(row)}

# {row.title} — response plan (rank #{row.rank})

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`{pin_file}`]({pin_file}) · **Crosswalk:** [`{crosswalk_file}`]({crosswalk_file})

## Decision

**Do** treat the publication as H2 rank **#{row.rank}** context for buyer conversations: {row.why}

**Do** keep sealed review and path-ranking honesty: cited evidence on committed packages — not live telemetry, not attestation.

**Do not** imply certification, regulatory endorsement, or automated enforcement of this publication in-product.

## Do not (buyer copy)

- **Do not** claim **compliant**, **certified**, **endorsed**, or **validated** by the publisher for exports or marketing.
- **Do not** merge this publication with unrelated slices into a single attestation sentence.
- **Do not** replace customer-owned programs (risk, crypto, OT, or operations) with architecture-review manifests alone.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Interpretation and risk acceptance | Customer | Crosswalk + honesty unittest |
| Evidence in review or paths | Product | Intake and compare UX |
| Final publication tracking | GTM | Re-pin when sources finalize |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.{test_module(prefix)[:-3].replace('/', '.')}`
- `python3 scripts/ci/check_doc_links.py`
"""
    path.write_text(body, encoding="utf-8")


def write_crosswalk(row: H2Row, prefix: str, plan_file: str, pin_file: str) -> None:
    suffix = crosswalk_suffix(row.surface)
    path = LIBRARY / f"{prefix}_{suffix}.md"
    if path.is_file():
        return
    themes = theme_ids_and_labels(row)
    table_rows = "\n".join(
        f"| `{tid}` | {label} | [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) | {summary} |"
        for tid, label, summary in themes
    )
    body = f"""> **Scope:** Contributor-reference {crosswalk_suffix(row.surface).replace('_', ' ').lower()} for H2 rank **#{row.rank}**. Not legal advice.

# {row.title} — crosswalk (rank #{row.rank})

**Pin:** [`{pin_file}`]({pin_file}) · **Plan:** [`{plan_file}`]({plan_file})

| Pin theme | Intent (paraphrase) | Artifact | Honest limit |
| --- | --- | --- | --- |
{table_rows}

## Suggested procurement sentence

“This H2 row cites **{row.title}** as buyer context — it is **not** product certification. ArchLucid helps teams **document and compare declared evidence** on committed packages where this topic applies. We **do not** attest to the publisher, **do not** execute customer programs automatically, and **do not** replace assessor or regulator engagement.”
"""
    path.write_text(body, encoding="utf-8")


def write_pin(row: H2Row, prefix: str, pin_file: str) -> None:
    path = LIBRARY / pin_file
    if path.is_file():
        return
    themes = [
        {"id": tid, "label": label, "summary": summary}
        for tid, label, summary in theme_ids_and_labels(row)
    ]
    doc = {
        "schemaVersion": 1,
        "kind": f"archlucid.h2Rank{row.rank}.pin.v1",
        "publication": row.title,
        "publishedDate": row.date.strip(),
        "source": row.url,
        "h2Rank": row.rank,
        "scope": (
            f"H2 rank #{row.rank} themes. {conformity_disclaimer(row).capitalize()} — "
            "architecture and path evidence only, not attestation."
        ),
        "themes": themes,
    }
    path.write_text(json.dumps(doc, indent=2) + "\n", encoding="utf-8")


def publisher_false_claim_block(row: H2Row, prefix: str) -> str:
    glue = r"(?:[\s\u00A0\u2010-\u2015\u2212-]+|[-\u2010-\u2015\u2212])"
    if row.kind == "Preprint":
        return textwrap.dedent(
            f'''
            FALSE_OFFICIAL_BASELINE_RE = re.compile(
                r"\\b(?:official\\s+control\\s+baseline|{re.escape(prefix.split('_')[0])}{glue}"
                r"(?:certified|endorsed|validated))\\b",
                re.IGNORECASE,
            )
            FALSE_PRODUCT_IMPLEMENTS_RE = re.compile(
                r"\\bArchLucid\\s+implements\\s+this\\s+preprint\\b",
                re.IGNORECASE,
            )
            '''
        ).strip()

    if "NIST" in row.publisher and re.search(r"800[\s\-/]*(\d+)", row.title):
        num = re.search(r"800[\s\-/]*(\d+)", row.title).group(1)
        return textwrap.dedent(
            f'''
            FALSE_NIST_SP_RE = re.compile(
                r"\\b(?:NIST\\s+)?SP[\\s\\u2011\\u2013\\u2014\\-/]*800[\\s\\u2011\\u2013\\u2014\\-/]*{num}"
                r"[\\s\\u2010-\\u2015\\u2212:,\\/\\-]+"
                r"(?:aligned|certified|certification|compliant|compliance|validated)\\b",
                re.IGNORECASE,
            )
            '''
        ).strip()

    if "NCSC" in row.publisher:
        return textwrap.dedent(
            f'''
            FALSE_NCSC_CERT_RE = re.compile(
                rf"\\b(?:UK\\s+)?NCSC{glue}"
                r"(?:certified|certification|compliant|endorsed|validated)\\b",
                re.IGNORECASE,
            )
            '''
        ).strip()

    if "CISA" in row.publisher:
        return textwrap.dedent(
            f'''
            FALSE_CISA_CERT_RE = re.compile(
                rf"\\bCISA{glue}(?:certified|certification|compliant|endorsed|validated)\\b",
                re.IGNORECASE,
            )
            '''
        ).strip()

    return textwrap.dedent(
        '''
        FALSE_ENDORSEMENT_RE = re.compile(
            r"\\b(?:certified|endorsed|validated)\\s+by\\s+the\\s+publisher\\b",
            re.IGNORECASE,
        )
        '''
    ).strip()


def write_honesty_test(
    row: H2Row,
    prefix: str,
    pin_file: str,
    plan_file: str,
    crosswalk_file: str,
    *,
    force: bool,
) -> None:
    module = test_module(prefix)
    path = TESTS / module
    if path.is_file() and not force:
        return
    theme_ids = tuple(tid for tid, _, _ in theme_ids_and_labels(row))
    scope_snippet = conformity_disclaimer(row).lower()
    false_block = publisher_false_claim_block(row, prefix)
    scan_vars = []
    if "FALSE_OFFICIAL_BASELINE_RE" in false_block:
        scan_vars = ["FALSE_OFFICIAL_BASELINE_RE", "FALSE_PRODUCT_IMPLEMENTS_RE"]
    elif "FALSE_NIST_SP_RE" in false_block:
        scan_vars = ["FALSE_NIST_SP_RE"]
    elif "FALSE_NCSC_CERT_RE" in false_block:
        scan_vars = ["FALSE_NCSC_CERT_RE"]
    elif "FALSE_CISA_CERT_RE" in false_block:
        scan_vars = ["FALSE_CISA_CERT_RE"]
    else:
        scan_vars = ["FALSE_ENDORSEMENT_RE"]

    scans = "\n        ".join(
        f"self.assertIsNone(first_non_negated_pattern_match(combined, {name}))"
        for name in scan_vars
    )
    body = f'''"""Guard H2 rank #{row.rank} pin and honesty (generated contributor slice)."""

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

PIN = REPO_ROOT / "docs/library/{pin_file}"
RESPONSE_PLAN = REPO_ROOT / "docs/library/{plan_file}"
CROSSWALK = REPO_ROOT / "docs/library/{crosswalk_file}"
H2_INDEX = REPO_ROOT / "docs/library/SECURITY_AI_PUBLICATIONS_2026_H2.md"

{false_block}

EXPECTED_THEME_IDS = {theme_ids!r}
PLAN_SCOPE_SNIPPET = {scope_snippet!r}
EXPECTED_SOURCE = {row.url!r}


class H2Rank{row.rank}HonestyTests(unittest.TestCase):
    def test_theme_pin_lists_five_themes(self) -> None:
        self.assertTrue(PIN.is_file(), f"pin missing: {{PIN}}")
        document = json.loads(PIN.read_text(encoding="utf-8"))
        self.assertEqual(document.get("h2Rank"), {row.rank})
        self.assertEqual(document.get("source"), EXPECTED_SOURCE)
        theme_ids = tuple(item.get("id") for item in document.get("themes", []))
        self.assertEqual(theme_ids, EXPECTED_THEME_IDS)

    def test_docs_exist_without_false_endorsement_wording(self) -> None:
        combined = join_honesty_corpus(
            RESPONSE_PLAN.read_text(encoding="utf-8"),
            CROSSWALK.read_text(encoding="utf-8"),
            PIN.read_text(encoding="utf-8"),
        )
        {scans}
        plan_plain = normalize_honesty_negation_prefix(
            RESPONSE_PLAN.read_text(encoding="utf-8").replace("\\n", " ")
        ).lower()
        self.assertIn(PLAN_SCOPE_SNIPPET, plan_plain)

    def test_h2_index_links_response_plan(self) -> None:
        h2_text = H2_INDEX.read_text(encoding="utf-8")
        self.assertNotIn("<<<<<<<", h2_text)
        self.assertIn({plan_file!r}, h2_text)
        self.assertIn({pin_file!r}, h2_text)
        self.assertRegex(h2_text, r"\\*\\*Rank {row.rank}\\b")


if __name__ == "__main__":
    unittest.main()
'''
    path.write_text(body, encoding="utf-8")


def quick_link_line(row: H2Row, prefix: str, pin_file: str) -> str:
    suffix = crosswalk_suffix(row.surface)
    plan_file = f"{prefix}_RESPONSE_PLAN.md"
    crosswalk_file = f"{prefix}_{suffix}.md"
    label = short_label(row.title, row.rank)
    return (
        f"**Rank {row.rank} ({label}):** [`{plan_file}`]({plan_file}) · "
        f"pin [`{pin_file}`]({pin_file}) · crosswalk [`{crosswalk_file}`]({crosswalk_file})."
    )


def rebuild_quick_links(h2_text: str, rows: list[H2Row]) -> str:
    head, tail = h2_text.split(QUICK_LINK_ANCHOR, 1)
    kept_lines = [
        line
        for line in head.splitlines()
        if not re.match(r"\*\*Rank (3[9]|[4-9]\d|100) ", line)
    ]
    extension_rows = sorted((r for r in rows if r.rank >= 39), key=lambda item: item.rank)
    extension_lines = [
        quick_link_line(row, plan_prefix(row), pin_slug(plan_prefix(row))) for row in extension_rows
    ]
    head_text = "\n".join(kept_lines).rstrip() + "\n\n" + "\n\n".join(extension_lines) + "\n\n"
    return head_text + QUICK_LINK_ANCHOR + tail


def generate_slice(row: H2Row, *, force_tests: bool) -> None:
    prefix = plan_prefix(row)
    pin_file = pin_slug(prefix)
    plan_file = f"{prefix}_RESPONSE_PLAN.md"
    crosswalk_file = f"{prefix}_{crosswalk_suffix(row.surface)}.md"
    write_pin(row, prefix, pin_file)
    write_plan(row, prefix, crosswalk_file, pin_file)
    write_crosswalk(row, prefix, plan_file, pin_file)
    write_honesty_test(row, prefix, pin_file, plan_file, crosswalk_file, force=force_tests)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--start", type=int, default=44)
    parser.add_argument("--end", type=int, default=100)
    parser.add_argument("--write-h2-quick-links", action="store_true")
    parser.add_argument("--force-tests", action="store_true")
    args = parser.parse_args()

    h2_text = H2_PATH.read_text(encoding="utf-8")
    rows = parse_table(h2_text)
    for row in rows:
        if row.rank < args.start or row.rank > args.end:
            continue
        generate_slice(row, force_tests=args.force_tests)

    if args.write_h2_quick_links:
        all_rows = [r for r in rows if r.rank >= 39]
        new_text = rebuild_quick_links(h2_text, all_rows)
        # Full ordered insert: read existing rank lines and merge
        H2_PATH.write_text(new_text, encoding="utf-8")


if __name__ == "__main__":
    main()