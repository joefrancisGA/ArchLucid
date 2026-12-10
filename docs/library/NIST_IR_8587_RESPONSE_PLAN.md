> **Scope:** Contributor-reference for platform engineering, security, and GTM owners. Response to rank **#8** in the June–December 2026 publication review. It is not an IR 8587 conformity assessment, not federal ATO evidence, and not a customer architecture-review certification.

# NIST IR 8587 — token and assertion protection — response plan

**Status:** Theme pin + hosted-platform auth crosswalk; **no** IR 8587 control-ID matrix in product.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 8, score 86.

**Publication:** [NIST IR 8587](https://nvlpubs.nist.gov/nistpubs/ir/2026/NIST.IR.8587.pdf) (September 2026). Guidance for agencies and cloud providers on protecting tokens and assertions from forgery, theft, and misuse, including **post-quantum signature sizes** that can strain JWTs, cookies, and HTTP headers.

## Decision

**Do** pin five IR themes in [`nist-ir-8587-token-protection-pin.json`](nist-ir-8587-token-protection-pin.json) and publish a **hosted-platform crosswalk** — [`NIST_IR_8587_PLATFORM_AUTH_CROSSWALK.md`](NIST_IR_8587_PLATFORM_AUTH_CROSSWALK.md).

**Do** track **engineering watch items** for Entra/JWT/OIDC surfaces: header and cookie size budgets when PQC suites land, continued **no JWTs in email URLs**, and SCIM bearer-token hygiene documented in existing threat models.

**Do not** claim IR 8587 **compliance**, **certification**, or that ArchLucid **reviews customer IdP token policies** beyond architecture-intake questions on manifests. **Do not** conflate this platform slice with rank **#12** OMB M-26-15 customer PQC migration planning (ArchLucid product surface).

## Why this shape

IR 8587 is **platform and identity-infrastructure** guidance. The H2 list tags it **Platform**, not SecureNow snapshot evidence. ArchLucid's honest split: **hosted sign-in and API JWT validation** are in scope for engineering documentation; **customer Entra / FedRAMP token policy** remains their architecture review and operations.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Map IR 8587 to policy packs on committed runs | Packs evidence Azure workload posture — not IdP token-format conformance |
| Implement DPoP or mTLS token binding product-wide now | Requires authorized platform contract change and IdP interoperability proof |
| Duplicate OMB M-26-15 response in this slice | Rank #12 already covers customer crypto-inventory planning |
| Assert PQC-ready JWTs before Entra/Azure documents supported suites | Premature certification; watchlist only |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Theme pin, response plan, platform crosswalk, CI honesty test, H2 index link | Tests pass |
| 2 | PQC watch | Engineering note when test vectors or header limits are chosen for staging | Backlog row or ADR — owner decides |
| 3 | GTM | Distinguish platform auth docs from SecureNow path evidence in procurement FAQs | No IR 8587 badge on marketing |

## Owner vs Cursor

| Owner | Cursor agent |
| --- | --- |
| Entra tenant configuration, cookie/header limits in production | Docs, pin JSON, crosswalk, honesty guards |
| Customer IdP architecture decisions on review manifests | Crosswalk cites existing TRIAL_AUTH / OIDC docs only |
| Federal ATO packaging | Out of scope for this rank slice |

## Verification

- `python3 -m unittest scripts.ci.tests.test_nist_ir_8587_honesty`
- `python3 scripts/ci/check_doc_links.py`