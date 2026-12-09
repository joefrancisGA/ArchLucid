> **Scope:** Contributor-response plan for H2 rank **#9** — CISA [BOD 26-04 implementation guidance](https://www.cisa.gov/news-events/directives/bod-26-04-implementation-guidance-prioritizing-security-updates-based-risk) (June 2026). SecureNow only. Not legal advice and **not** a BOD 26-04 conformity assessment.

# CISA BOD 26-04 implementation guidance — response plan (rank #9)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`cisa-bod-26-04-verify-triage-pin.json`](cisa-bod-26-04-verify-triage-pin.json) · **Crosswalk:** [`CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md`](CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md)

**Related (rank #2 directive):** path rank — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) · finding priority — [`REMEDIATION_PRIORITIZATION_AND_WAVES.md`](REMEDIATION_PRIORITIZATION_AND_WAVES.md)

## Why rank #9 is separate from rank #2

The **binding directive** (rank #2) defines four factors for ordering security updates. The **implementation guidance** (rank #9) stresses *how agencies should operate*: forensic triage before patch, assume compromise may persist after patch, and keep monitoring. ArchLucid already documents honest limits on rank #2 in IE-15 and `SA09-rank-v1`. Rank #9 adds **verify-on-later-snapshot** procurement language without implying BOD compliance.

## Do

- **Do** keep remediation **advisory** and cite **later snapshot** verification in architect-plane copy — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md).
- **Do** point federal buyers at the **crosswalk** and existing IE-15 / path-rank honesty tables when they ask about CISA guidance.
- **Do** maintain the five-theme pin when CISA revises implementation text (update `publishedDate` and the `source` URL in pin JSON).

## Do not

- **Do not** claim SecureNow **executes federal BOD 26-04 patch mandates**, **prioritizes patches per CISA**, or **ingests KEV** automatically.
- **Do not** treat an approved remediation instance or closed ticket as **proof** the path or finding is gone without a **new inventory capture**.
- **Do not** merge path rank (`SA09-rank-v1`) with IE-15 and label the result “BOD-aligned.”

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Federal procurement answers citing CISA guidance | GTM / solutions | Keep docs + honesty tests green |
| KEV or CISA advisory ingest for live known-exploitation | Product backlog (out of scope) | Document “metadata only” on IE-15 |
| Verify UX on snapshot pairs | Product | SA-11 metrics + existing verify templates |
| Honesty guards on new buyer copy | Engineering | `test_cisa_bod_26_04_honesty.py` |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_cisa_bod_26_04_honesty`
- `python3 scripts/ci/check_doc_links.py`