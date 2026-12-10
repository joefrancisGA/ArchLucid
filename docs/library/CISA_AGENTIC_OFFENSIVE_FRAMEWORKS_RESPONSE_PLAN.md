> **Scope:** Contributor-response plan for H2 rank **#19** — CISA [alert on defending against malicious use of agentic offensive frameworks](https://www.cisa.gov/news-events/alerts/2026/11/30/defending-against-malicious-use-agentic-offensive-frameworks) (November 2026). SecureNow primary. Not legal advice and **not** a CISA alert conformity assessment.

# CISA agentic offensive frameworks alert — response plan (rank #19)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`cisa-agentic-offensive-frameworks-alert-pin.json`](cisa-agentic-offensive-frameworks-alert-pin.json) · **Crosswalk:** [`CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_SECURENOW_CROSSWALK.md`](CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_SECURENOW_CROSSWALK.md)

**Related:** path rank — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) · architect plane — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md) · MITRE ATT&CK v20 honesty (H2 rank #5, when shipped) — [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)

## Why this alert matters

CISA warns that **agentic offensive frameworks** (autonomous tooling chains) are **in operational use**. Buyers will ask whether SecureNow **detects** those frameworks or **blocks** agentic attacks. SecureNow answers with **exposure, privilege, and cited paths on an inventory snapshot** — the same honesty model as rank #5 ATT&CK correspondence and rank #41 NCSC “familiar weaknesses, faster” messaging.

## Do

- **Do** document the five-theme pin and SecureNow crosswalk for procurement and reviewer training.
- **Do** point operators at **path inspect** and **`SA09-rank-v1`** when they need to explain what an offensive framework would touch in **their** Azure estate on the **captured** snapshot.
- **Do** keep alert intake **distinct from exploit framework binaries** — advisory URLs are evidence metadata, not runtime detection.

## Do not

- **Do not** claim SecureNow **detects**, **blocks**, or **quarantines** agentic offensive frameworks.
- **Do not** market path rank as satisfying the November 2026 CISA alert or as **alert conformity**.
- **Do not** mint findings solely because a buyer cited the November 2026 CISA alert without a cited path on the snapshot.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Federal / critical-infrastructure messaging | GTM / solutions | Maintain docs + honesty tests |
| Runtime detection of offensive-agent tooling | Out of scope (customer SOC/EDR) | Document limits in crosswalk |
| Path rank and inspect UX | Product | Existing `SA09-rank-v1` contracts |
| Honesty guards on new buyer copy | Engineering | `test_cisa_agentic_offensive_frameworks_honesty.py` |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_cisa_agentic_offensive_frameworks_honesty`
- `python3 scripts/ci/check_doc_links.py`