> **Scope:** FND-069 application publication paths in ArchLucid and advisory explanations in SecureNow. Repository verification, not a production or historical attestation.

# Independent factual verification for generated findings

Cited material and a model's inference about it can inform review. They do not authorize a specialist finding for a snapshot, a manifest decision, a rollup or an export. A supported property observation establishes the exact recorded configuration at capture time. It does not establish effective access, reachability, successful authentication, or the truth of any surrounding prose.

## Claim coverage

| Tool-generated claim | Deterministic source | Decision or presentation |
| --- | --- | --- |
| Azure resource has explicit public network access disabled | A successful, scoped Azure inventory snapshot binds the exact resource row and its unique unredacted public network setting. | Scoped ArchLucid publication rereads the observation. SecureNow can render the narrow observed setting after checking a cited stored path hop. |
| Azure Storage account records minimum TLS exactly 1.2 | The exact Storage account row has a unique unredacted minimum-TLS value in the authorized snapshot. A different recognized value contradicts the claim. | Same split. This is not a protocol handshake or proof that the endpoint is reachable. |
| Azure Storage account records Shared Key access explicitly disabled | The exact Storage account row has an explicit, unique, unredacted `allowSharedKeyAccess=false` value. True contradicts the claim. An omitted setting is not a disabling observation. | Same split. This is not proof about any authentication attempt. |
| Other prose, mixed claims, or unsupported evidence | No typed verifier admits these specialist claims to the authority lanes in this pass. | Keep them in the review/advisory response. Do not promote them based on source presence, confidence, agreement, or a cached judgment. |

The shared inventory checks reject stale, future-dated, ambiguous, redacted and out-of-scope observations. Verification failures do not imply that a control is absent. Evidence alternatives and the model's confidence remain available for review.

## Publication and persistence routes

| Route | Enforcement |
| --- | --- |
| ArchLucid closed-loop review/finalize | The existing trust gate requires a single supported typed claim and the matching property observation. The review still distinguishes citation integrity from independent confirmation. |
| ArchLucid linked run publication | The scoped publisher clears carried receipts, reauthorizes run and inventory binding, rereads the observation, and issues the receipt only for the exact normalized statement. The same result is passed to manifest strengthening after the reread. |
| Specialist contributor, incremental merge and inline Authority runs | The authority snapshot gate, commit provenance and manifest merge refuse unverified specialist rows. An unlinked run can't supply the scoped inventory observation used by the linked route. |
| Historical, cached and exported results | Cached reviews remain advisory. The decision-grade export filter and mutable authority rollups use the receipt boundary without rewriting sealed history or retroactively attesting its contents. |
| SecureNow analyst explanation and download | The scoped path and cited hop bind the typed observation and structured receipt. Free-form model commentary is explicitly advisory, including when the same explanation contains a verified configuration statement. |

## AgentResult authority

The AgentResult parser accepts the typed proposal, never a verification receipt from model JSON. The normal execute path and quality-retry path reread authorized inventory before a finding can enter the product result. Confirmed output is an advisory configuration observation using the exact server-rendered statement. It does not inherit model severity, compliance tags, remediation or risk language. Unproven and contradicted findings use the existing withheld review lane. Coverage is limited to the three rows above, including on new or unlinked runs where no authorized binding exists.

The Authority findings stage binds the persisted receipt to the exact run and scope before projecting it into the findings snapshot. The commit integrity check rereads evidence and requires the same scoped receipt. CSV and native ITSM export guards reject unverified agent findings. Existing sealed records are not rewritten. Independent deterministic findings and non-finding proposal lanes retain their own authorities. No approval, remediation, collection, cost policy or licensed feature changes.

## Representative review cohort

The Release fixture compares the same AgentResult inputs against structural citation eligibility on [pre-#8800 master](https://github.com/joefrancisGA/ArchLucid/commit/941a662d7482a59aa357479a0fc465e9978949fa) and the scoped verification path on [master tested December 1, 2026](https://github.com/joefrancisGA/ArchLucid/commit/9d3f471f211be735a506709fbfb0832c99b2388c). The old emission gate delegated to the same Kind B predicate used for the comparison. Its count indicates admission by that gate, not a claim that all 13 rows passed historical finalization. The new path exercises the actual parser, authorization and inventory checks with synthetic repository responses, persisted JSON round-trip, snapshot merge, scoped CSV export gate, and a fresh commit reread for each verified row.

| Fixtures | Cases | Before | After |
| --- | ---: | --- | --- |
| Inventory confirms the exact claim for minimum TLS, public network access or Shared Key | 3 | Citation-eligible | All three become verified observations and remain advisory in severity and enforcement |
| Inventory contradicts the claim for each of those same settings | 3 | Citation-eligible | All three are withheld with the contradiction recorded |
| Missing or stale observation, foreign project, revoked authorization, wrong run, citation-only prose and raw Shared Key assertion | 7 | Citation-eligible | All seven are withheld as unverified or held at emission, with no authority or CSV row |
| Prose without a citation | 1 | Withheld | Still withheld |
| Deterministic policy and topology controls | 2 | Decision-grade | Both retain decision-grade status and pass provenance validation |

Local result: **13 of 14** agent cases met the old citation gate. **3 of 14** entered the verified snapshot and scoped CSV view. The other **11** remained in review. The fixture also verifies direct intake still holds the raw Shared Key assertion after #8801. One composite test asserts each case, separate outcome totals and the two independent deterministic controls.

This is an offline fixture cohort, not a production sample, a model-quality benchmark or the locked Golden Cohort. No customer data, paid model calls, baseline re-lock or change to archived records was involved. The [hosted regression workflow](../../.github/workflows/fnd069-finding-verification.yml) now requires exactly one passing cohort result and preserves the focused TRX.

## Verified closeout

[Hosted run 46919822709](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709) tested checkout
`a16c9f5bbfe6a809e5853b54cb529b58839305cf` from merged
[PR #8913](https://github.com/joefrancisGA/ArchLucid/pull/8913). The
[retained TRX archive](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709/artifacts/15634740305) matched the GitHub ZIP
SHA-256 digest `36b622752ef2dd6875520e57ad41790a2c844bc7d0a42d1d6a5d42fda3594634`. All 262 focused results passed with no skips.
The expanded AgentResult cohort and the critical-review timeout regression
each executed exactly once and passed. The focus includes the actual ITSM
payload gate and formatter, in addition to the source, Authority and CSV
checks. The companion UI job completed successfully. The wider Architecture
Intelligence suite separately reported 1,219 passes and one skip.

The timeout test now requires no reviewer call on an all-deferred case and
retains the withheld result and finding-linked human handoff assertions.
No authority behavior changed. This closes the delivered three-claim
inventory scope only. It does not attest production false-positive rates,
arbitrary claims, or general provider correctness. Verification budgets and
operational measurements are tracked separately in the [FND-072 handoff](FND072_VERIFICATION_BUDGET_HANDOFF.md). Additional verification producers
beyond the three-claim inventory scope were engineering-closed as **FND-180** with
owner remainders on [G-ASSURANCE-06](../go-to-market/GTM_BACKLOG.md),
[G-ASSURANCE-47](../go-to-market/GTM_BACKLOG.md), and [G-OPS-30](../go-to-market/GTM_BACKLOG.md)
([engineering closeout](../assurance/FND180_ENGINEERING_CLOSEOUT.md)).
