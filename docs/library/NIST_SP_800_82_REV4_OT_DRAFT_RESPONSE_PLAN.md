> **Scope:** Contributor-response plan for H2 rank **#40** — [SP 800-82 Rev. 4: Guide to Operational Technology Security (draft IPD)](https://csrc.nist.gov/pubs/sp/800/82/r4/ipd) (NIST, September 2026). **SecureNow** path and dependency honesty. Not legal advice and **not** an SP 800-82 or NIST OT conformity assessment.

# NIST SP 800-82 Rev. 4 OT draft — response plan (rank #40)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-82-rev4-ot-draft-pin.json`](nist-sp-800-82-rev4-ot-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_82_REV4_OT_SECURENOW_CROSSWALK.md`](NIST_SP_800_82_REV4_OT_SECURENOW_CROSSWALK.md)

**Related:** rank **#18** SP 800-18 Rev. 2 system plans — [`NIST_SP_800_18_REV2_RESPONSE_PLAN.md`](NIST_SP_800_18_REV2_RESPONSE_PLAN.md) · path rank — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) · inspect — [`SECURENOW_PATH_INSPECT_WORKBENCH.md`](SECURENOW_PATH_INSPECT_WORKBENCH.md).

## Decision

**Do** position the **draft IPD** as OT security guidance buyers may cite when **cloud estates** can **bridge to OT-adjacent dependencies** — SecureNow answers **may-reach paths** on **declared Azure inventory**, not OT plant-floor discovery.

**Do** label **draft** status in procurement and re-pin when NIST publishes final Rev. 4.

**Do not** claim SecureNow **discovers ICS assets**, **maps Purdue levels**, **certifies SP 800-82 Rev. 4**, or **replaces** customer OT segmentation programs.

## Do not (buyer copy)

- **Do not** imply **NIST SP 800-82 compliant**, **OT certified**, or **ICS validated** from path rank on a cloud snapshot.
- **Do not** treat draft IPD chapters as implemented SecureNow controls.
- **Do not** mint OT-themed findings because a buyer cited rank **#40** without a **cited `PathId`** on the snapshot.
- **Do not** merge OT draft guidance with rank **#18** IT system-plan slice as one NIST **authorization** story.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| OT segmentation and Purdue zoning | Customer OT / plant security | Document out of scope |
| Cloud-to-OT dependency modeling | Customer architecture | Intake honesty in crosswalk |
| Path rank and inspect UX | Product | Existing `SA09-rank-v1` contracts |
| NIST IPD updates | GTM / security | Re-pin on final publication |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_82_rev4_ot_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`