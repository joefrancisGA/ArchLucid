> **Scope:** QA catalog of demo-video chapters and the screen each chapter depends on. Used to decide which clips to reshoot after a UI change. Not a release gate, buyer script, or proof that a clip matches production.

# Demo video coverage

**Audience:** QA and anyone recording or retiring a product demo.  
**Screen IDs:** [`docs/architecture/ui_route_traffic_estimates.template.md`](../architecture/ui_route_traffic_estimates.template.md).  
**Findings:** [`DEMO_VIDEO_QA_FINDINGS.md`](./DEMO_VIDEO_QA_FINDINGS.md).  
**How to open a route:** [`docs/architecture/ui_routes.md`](../architecture/ui_routes.md).

A **screen** is one workbook row. A **chapter** is one short video. The table below is generated from the workbook by `scripts/ci/demo_video_coverage.py`. Regenerate after the workbook gains or drops a row:

```bash
python3 scripts/ci/demo_video_coverage.py --write
python3 -m unittest scripts/ci/tests/test_demo_video_coverage.py
```

## How a code change maps to a clip

1. Note the files in the diff.
2. If the diff changes shared chrome, every row with that **Shell** is in the blast radius.
3. If the diff changes an App Router page, every row whose **Parent** is that URL is in the blast radius. `?reviewTab=` and `?tab=` rows use the parent page.
4. Reshoot the distinct **Chapter** values on those rows. `—` means no clip exists yet. **out-of-demo** rows are not recording work.
5. Child components are not inferred. If you know a component is only rendered by one parent route, use that parent.

| Shell | Treat a change here as touching every row with that shell |
|-------|------------------------------------------------------------|
| operator shell | Architect workspace layout, sidebar, product-line switch for Architecture |
| SecureNow operator shell | Security product-line workspace for `/security/*` and `/compliance/*` |
| SecureNow admin shell | `/administration/securenow-*` pages |
| marketing shell | Public marketing layout |
| help center | `/help` and help topics |
| auth flow | Sign-in and adjacent auth routes |
| internal shell | `/internal` and workbook rows excluded from buyer UX ranking |

Fixture changes stale a chapter even when no page file moved. AL-01 depends on the Contoso hardened seed. SN-01's operator half depends on a ranked operational-security path.

## Chapters

### AL-01 Finished architecture package

| | |
|--|--|
| Product | ArchLucid |
| Audience | Buyer, first look |
| Length | 60–90 seconds |
| Screens | `HOM` `/`, `RE` `/architecture/reviews`, `RRE` `/architecture/reviews/[reviewId]`, `RRF` `/architecture/reviews/[reviewId]/findings/[findingId]` |
| Fixture | Tier 2 demo seed. Contoso hardened run `6e8c4a10-2b1f-4c9a-9d3e-10b2a4f0c502`. Do not open **New review**. |
| Status | **gesture-recorded** (2026-12-10). Not accepted as the buyer spine. |

**Beats**

1. Home. Show recent packages. Leave the create wizard closed.
2. Architecture packages. Open the hardened Contoso / Retail package.
3. Package detail. Pause on status and the findings area.
4. One finding. Show the title, severity, category, and one evidence or provenance element.
5. Return to the package summary and hold.

**Gesture gap.** The 2026-12-10 clip followed those beats on the InMemory demo seed. The finding was "Demo finding — cost posture". Severity, category, and remediation rendered as "not stored". A simulator practice banner stayed on screen. Two findings made the package look empty. That clip does not meet the acceptance bar below.

**Accepted when**

- The opened package is an existing finalized review, not a wizard.
- The finding on camera has a readable title plus stored severity and category.
- One evidence or provenance element is visible.
- Narration stays inside demo/simulator honesty and does not claim a customer outcome.
- Review tabs, compare, graph, and export stay out of this chapter. They are later corners. A change to the review page still stales this chapter because `RRE` is the parent.

### SN-01 Possible access path

| | |
|--|--|
| Product | SecureNow |
| Audience | Buyer, first look |
| Length | 60–90 seconds |
| Screens | `SE` `/securenow-sample` (gesture stand-in), `SRF` `/security/remediation-factory` (target) |
| Fixture | Ranked operational-security path with hops and one advisory cut point. The InMemory API does not keep those rows (`NoOpOperationalSecurityFindingRepository`). Use a SQL demo seed or the mock harness. The public sample page is allowed as a one-line preface and does not replace `SRF`. |
| Status | **gesture-recorded** on `SE` only (2026-12-10). **blocked-fixture** on `SRF`. |

**Beats (target)**

1. Open Priorities & waves (`/security/remediation-factory`) on a snapshot that has a collection result. A missing capture is a gap, not a clean bill of health.
2. Select one ranked path. The confidence band is a word (Possible, Probable, and the other stored bands), not a percentage.
3. Open Path inspect. Show cited hops and the weakest hop.
4. Show one advisory cut point. Say that SecureNow does not change Azure.
5. Stop. Do not open execute, and do not show an empty queue as if it were the product.

**Gesture gap.** The 2026-12-10 clip scrolled `/securenow-sample` (Reader to Contributor on a storage account, then a second and third synthetic path) and opened `/why-securenow`. Live findings and ranked paths were empty, so Path inspect was not opened. The sample page's NO_GO notice and "not a customer result" line were visible. That is the correct fixture disclaimer and it is not the operator chapter.

**Accepted when**

- The recording shows `/security/remediation-factory` with at least one ranked path.
- Path inspect shows hops, a word confidence band, and an advisory cut point.
- On-screen and spoken claims stay at possible access path. They do not say breach prevented, observed exploit, compliance certified, or Azure changed.
- `/securenow-sample` may introduce the idea. It does not by itself close this chapter.

**Claims this chapter must not make:** prevented a breach, observed exfiltration, compliance certified, autonomously repaired Azure, guaranteed savings, or production detection accuracy. Those limits match [`docs/securenow/BUYER_PROOF_DEMO.md`](../securenow/BUYER_PROOF_DEMO.md).

## Screen table

Scope `buyer-spine` is one of the chapters above. Scope `later-chapter` is a real screen with no video yet (the corner backlog). Scope `out-of-demo` is auth, internal, or a buyer-ranking exclusion. Those rows are listed so a new workbook path cannot skip the catalog.

<!-- demo-video-coverage-table:start -->

**Rows:** 328. **Buyer spine:** 6. **Later chapter:** 294. **Out of demo:** 28.

| ID | Path | Section | Scope | Chapter | Status | Shell | Parent |
|----|------|---------|-------|---------|--------|-------|--------|
| HOM | `/` | Core review | buyer-spine | AL-01 | gesture-recorded | operator shell | `/` |
| RE | `/architecture/reviews` | Core review | buyer-spine | AL-01 | gesture-recorded | operator shell | `/architecture/reviews` |
| RRE | `/architecture/reviews/[reviewId]` | Core review | buyer-spine | AL-01 | gesture-recorded | operator shell | `/architecture/reviews/[reviewId]` |
| RRF | `/architecture/reviews/[reviewId]/findings/[findingId]` | Core review | buyer-spine | AL-01 | gesture-recorded | operator shell | `/architecture/reviews/[reviewId]/findings/[findingId]` |
| SE | `/securenow-sample` | Marketing | buyer-spine | SN-01 | gesture-recorded | marketing shell | `/securenow-sample` |
| SRF | `/security/remediation-factory` | Marketing | buyer-spine | SN-01 | blocked-fixture | SecureNow operator shell | `/security/remediation-factory` |
| SET | `/administration` | Admin | later-chapter | — | uncovered | operator shell | `/administration` |
| SC | `/administration/ai-usage` | Admin | later-chapter | — | uncovered | operator shell | `/administration/ai-usage` |
| ADP | `/administration/api-keys` | Admin | later-chapter | — | uncovered | operator shell | `/administration/api-keys` |
| ADU | `/administration/auth-domains` | Admin | later-chapter | — | uncovered | operator shell | `/administration/auth-domains` |
| ADA | `/administration/baseline` | Admin | later-chapter | — | uncovered | operator shell | `/administration/baseline` |
| ABI | `/administration/billing` | Admin | later-chapter | — | uncovered | operator shell | `/administration/billing` |
| ADB | `/administration/branding` | Admin | later-chapter | — | uncovered | operator shell | `/administration/branding` |
| ADC | `/administration/connection-status` | Admin | later-chapter | — | uncovered | operator shell | `/administration/connection-status` |
| SDX | `/administration/developer` | Admin | later-chapter | — | uncovered | operator shell | `/administration/developer` |
| ADX | `/administration/extract-upload` | Admin | later-chapter | — | uncovered | operator shell | `/administration/extract-upload` |
| AID | `/administration/identity-providers` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity-providers` |
| SEI | `/administration/identity-providers/diagnostics` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity-providers/diagnostics` |
| AOI | `/administration/identity-providers/oidc` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity-providers/oidc` |
| ADO | `/administration/identity-providers/role-mapping` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity-providers/role-mapping` |
| ASA | `/administration/identity-providers/saml` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity-providers/saml` |
| ASS | `/administration/identity/sso-wizard` | Admin | later-chapter | — | uncovered | operator shell | `/administration/identity/sso-wizard` |
| AMO | `/administration/model-governance` | Admin | later-chapter | — | uncovered | operator shell | `/administration/model-governance` |
| ADN | `/administration/notifications` | Admin | later-chapter | — | uncovered | operator shell | `/administration/notifications` |
| ASC | `/administration/scim-provisioning` | Admin | later-chapter | — | uncovered | operator shell | `/administration/scim-provisioning` |
| SAI | `/administration/securenow-accelerator-index` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-accelerator-index` |
| SNA | `/administration/securenow-accessibility` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-accessibility` |
| DSX | `/administration/securenow-compliance-notes` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-compliance-notes` |
| DXX | `/administration/securenow-first-hour` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-first-hour` |
| AD2 | `/administration/securenow-investigation-effort` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-investigation-effort` |
| SNP | `/administration/securenow-pilot-decision` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-pilot-decision` |
| SPN | `/administration/securenow-pilot-spine` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-pilot-spine` |
| AD3 | `/administration/securenow-quote-packet` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-quote-packet` |
| AD7 | `/administration/securenow-readout-pack` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-readout-pack` |
| DSE | `/administration/securenow-return-reasons` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-return-reasons` |
| AD8 | `/administration/securenow-reviewer-packet` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-reviewer-packet` |
| AD4 | `/administration/securenow-scenario-walks` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-scenario-walks` |
| AD5 | `/administration/securenow-self-service` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-self-service` |
| AD6 | `/administration/securenow-sponsor-path` | Admin | later-chapter | — | uncovered | SecureNow admin shell | `/administration/securenow-sponsor-path` |
| WSX | `/administration/security-trust` | Admin | later-chapter | — | uncovered | operator shell | `/administration/security-trust` |
| ASX | `/administration/support` | Admin | later-chapter | — | uncovered | operator shell | `/administration/support` |
| HXX | `/administration/system-health` | Admin | later-chapter | — | uncovered | operator shell | `/administration/system-health` |
| AUX | `/administration/users` | Admin | later-chapter | — | uncovered | operator shell | `/administration/users` |
| SRI | `/administration/users/invite-reviewer` | Admin | later-chapter | — | uncovered | operator shell | `/administration/users/invite-reviewer` |
| ATE | `/administration/workspace-settings` | Admin | later-chapter | — | uncovered | operator shell | `/administration/workspace-settings` |
| STR | `/administration/workspace-settings/recycle-bin` | Admin | later-chapter | — | uncovered | operator shell | `/administration/workspace-settings/recycle-bin` |
| SAX | `/governance/alert-rules` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/alert-rules` |
| AL | `/governance/alerts` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/alerts` |
| GOP | `/governance/approval-queue` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/approval-queue` |
| GAI | `/governance/approval-requests/[id]/lineage` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/approval-requests/[id]/lineage` |
| AUD | `/governance/audit` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/audit` |
| GOA | `/governance/audit-evidence` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/audit-evidence` |
| GOO | `/governance/audit-evidence/[assessmentId]/snapshots/[snapshotId]/controls/[controlId]` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/audit-evidence/[assessmentId]/snapshots/[snapshotId]/controls/[controlId]` |
| GOD | `/governance/dashboard` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/dashboard` |
| GDO | `/governance/decision-register` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/decision-register` |
| GOE | `/governance/environments` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/environments` |
| GRO | `/governance/exceptions` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/exceptions` |
| GFN | `/governance/findings` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/findings` |
| GOF | `/governance/findings/assigned-to-me` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/findings/assigned-to-me` |
| GIN | `/governance/infrastructure` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure` |
| GAS | `/governance/infrastructure/ask` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/ask` |
| GDE | `/governance/infrastructure/declared-connections` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/declared-connections` |
| GDI | `/governance/infrastructure/diagram-reconcile` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/diagram-reconcile` |
| OIN | `/governance/infrastructure/diagrams` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/diagrams` |
| GOR | `/governance/infrastructure/drift` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/drift` |
| GOI | `/governance/infrastructure/engineering-coverage-impacts` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/engineering-coverage-impacts` |
| GEX | `/governance/infrastructure/extract-upload` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/extract-upload` |
| GRE | `/governance/infrastructure/remediation` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/remediation` |
| GIR | `/governance/infrastructure/resources` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/resources` |
| GOL | `/governance/infrastructure/resources/[cloudResourceId]` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/resources/[cloudResourceId]` |
| GTE | `/governance/infrastructure/terraform` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/infrastructure/terraform` |
| GON | `/governance/needs-attention` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/needs-attention` |
| GPP | `/governance/policy-packs` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/policy-packs` |
| GPI | `/governance/policy-packs/[id]` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/policy-packs/[id]` |
| GRX | `/governance/recurrence-schedules` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/recurrence-schedules` |
| ORE | `/governance/remediation-factory` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/remediation-factory` |
| GOX | `/governance/remediation-patterns` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/remediation-patterns` |
| GSE | `/governance/sealed-records` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/sealed-records` |
| MMX | `/governance/sealed-records/[manifestId]` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/sealed-records/[manifestId]` |
| GAR | `/governance/sealed-records/[manifestId]/artifacts/[artifactId]` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/sealed-records/[manifestId]/artifacts/[artifactId]` |
| GFX | `/governance/setup` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/setup` |
| GRS | `/governance/standards-and-rules` | Alerts/gov | later-chapter | — | uncovered | operator shell | `/governance/standards-and-rules` |
| AIN | `/architecture/architecture-intelligence` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architecture-intelligence` |
| AR | `/architecture/architectures` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures` |
| ARR | `/architecture/architectures/[architectureId]` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]` |
| AAQ | `/architecture/architectures/[architectureId]/ask` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/ask` |
| ARO | `/architecture/architectures/[architectureId]/compare` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/compare` |
| RAR | `/architecture/architectures/[architectureId]/drafts/[draftId]` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/drafts/[draftId]` |
| ARI | `/architecture/architectures/[architectureId]/findings` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/findings` |
| AGR | `/architecture/architectures/[architectureId]/graph` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/graph` |
| ARM | `/architecture/architectures/[architectureId]/impact-preview` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/impact-preview` |
| ARE | `/architecture/architectures/[architectureId]/reviews/[reviewId]` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/reviews/[reviewId]` |
| REN | `/architecture/architectures/[architectureId]/reviews/new` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/reviews/new` |
| ASE | `/architecture/architectures/[architectureId]/search` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/[architectureId]/search` |
| ANE | `/architecture/architectures/new` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/architectures/new` |
| ERU | `/architecture/reviews/[reviewId]/findings/[findingId]/evidence-trace` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]/findings/[findingId]/evidence-trace` |
| APR | `/architecture/reviews/[reviewId]/print` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]/print` |
| RRP | `/architecture/reviews/[reviewId]/provenance` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]/provenance` |
| RNX | `/architecture/reviews/new` | Core review | later-chapter | — | uncovered | operator shell | `/architecture/reviews/new` |
| ASK | `/insights/ask-review-questions` | Core review | later-chapter | — | uncovered | operator shell | `/insights/ask-review-questions` |
| ARD | `/architecture/digests` | Digests | later-chapter | — | uncovered | operator shell | `/architecture/digests` |
| HEC | `/help/cloud-connections/aws` | Help alias | later-chapter | — | uncovered | help center | `/help/cloud-connections/aws` |
| HC | `/help/cloud-connections/azure` | Help alias | later-chapter | — | uncovered | help center | `/help/cloud-connections/azure` |
| HGC | `/help/cloud-connections/gcp` | Help alias | later-chapter | — | uncovered | help center | `/help/cloud-connections/gcp` |
| HEL | `/help` | Help hub | later-chapter | — | uncovered | help center | `/help` |
| HE. | `/help/[...topic]` | Help topic | later-chapter | — | uncovered | help center | `/help/[...topic]` |
| HAX | `/help/accelerator-chooser` | Help topic | later-chapter | — | uncovered | help center | `/help/accelerator-chooser` |
| HAE | `/help/admin-diagnostics` | Help topic | later-chapter | — | uncovered | help center | `/help/admin-diagnostics` |
| HAD | `/help/advisory-scans` | Help topic | later-chapter | — | uncovered | help center | `/help/advisory-scans` |
| HAI | `/help/ai-usage` | Help topic | later-chapter | — | uncovered | help center | `/help/ai-usage` |
| HA | `/help/alerts` | Help topic | later-chapter | — | uncovered | help center | `/help/alerts` |
| HG | `/help/api-contracts` | Help topic | later-chapter | — | uncovered | help center | `/help/api-contracts` |
| HEP | `/help/api-keys` | Help topic | later-chapter | — | uncovered | help center | `/help/api-keys` |
| EAR | `/help/architecture-desk` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-desk` |
| EAX | `/help/architecture-draft-editing` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-draft-editing` |
| HER | `/help/architecture-drafts` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-drafts` |
| HAR | `/help/architecture-intelligence` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-intelligence` |
| HAS | `/help/architecture-scorecard` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-scorecard` |
| EAS | `/help/architecture-sharing` | Help topic | later-chapter | — | uncovered | help center | `/help/architecture-sharing` |
| H | `/help/audit-trail` | Help topic | later-chapter | — | uncovered | help center | `/help/audit-trail` |
| HEA | `/help/authentication-sign-in` | Help topic | later-chapter | — | uncovered | help center | `/help/authentication-sign-in` |
| HEZ | `/help/azure-boards` | Help topic | later-chapter | — | uncovered | help center | `/help/azure-boards` |
| HAZ | `/help/azure-permissions` | Help topic | later-chapter | — | uncovered | help center | `/help/azure-permissions` |
| HBA | `/help/background-wait` | Help topic | later-chapter | — | uncovered | help center | `/help/background-wait` |
| HEB | `/help/baseline-settings` | Help topic | later-chapter | — | uncovered | help center | `/help/baseline-settings` |
| HBX | `/help/billing-and-plans` | Help topic | later-chapter | — | uncovered | help center | `/help/billing-and-plans` |
| ECA | `/help/caiq-sig-response` | Help topic | later-chapter | — | uncovered | help center | `/help/caiq-sig-response` |
| HCA | `/help/career-rehearsal-doors` | Help topic | later-chapter | — | uncovered | help center | `/help/career-rehearsal-doors` |
| ECX | `/help/career-vs-rehearsal` | Help topic | later-chapter | — | uncovered | help center | `/help/career-vs-rehearsal` |
| HPX | `/help/choose-your-next-step` | Help topic | later-chapter | — | uncovered | help center | `/help/choose-your-next-step` |
| HCX | `/help/cli-usage` | Help topic | later-chapter | — | uncovered | help center | `/help/cli-usage` |
| HCE | `/help/cloud-connections` | Help topic | later-chapter | — | uncovered | help center | `/help/cloud-connections` |
| CO | `/help/comparison-replay` | Help topic | later-chapter | — | uncovered | help center | `/help/comparison-replay` |
| HCO | `/help/connection-status` | Help topic | later-chapter | — | uncovered | help center | `/help/connection-status` |
| ECO | `/help/contact-support` | Help topic | later-chapter | — | uncovered | help center | `/help/contact-support` |
| HED | `/help/data-handling` | Help topic | later-chapter | — | uncovered | help center | `/help/data-handling` |
| HEE | `/help/decision-register` | Help topic | later-chapter | — | uncovered | help center | `/help/decision-register` |
| HDG | `/help/digests` | Help topic | later-chapter | — | uncovered | help center | `/help/digests` |
| HDP | `/help/dpa-template` | Help topic | later-chapter | — | uncovered | help center | `/help/dpa-template` |
| HDX | `/help/engineering-troubleshooting` | Help topic | later-chapter | — | uncovered | help center | `/help/engineering-troubleshooting` |
| HEX | `/help/enterprise-onboarding` | Help topic | later-chapter | — | uncovered | help center | `/help/enterprise-onboarding` |
| HEV | `/help/evidence-graph` | Help topic | later-chapter | — | uncovered | help center | `/help/evidence-graph` |
| EVI | `/help/evidence-intake` | Help topic | later-chapter | — | uncovered | help center | `/help/evidence-intake` |
| EV | `/help/evidence-trail` | Help topic | later-chapter | — | uncovered | help center | `/help/evidence-trail` |
| EFI | `/help/extraction-fidelity` | Help topic | later-chapter | — | uncovered | help center | `/help/extraction-fidelity` |
| HEF | `/help/false-hard-infeasibility` | Help topic | later-chapter | — | uncovered | help center | `/help/false-hard-infeasibility` |
| HFX | `/help/findings` | Help topic | later-chapter | — | uncovered | help center | `/help/findings` |
| COR | `/help/first-architecture-review` | Help topic | later-chapter | — | uncovered | help center | `/help/first-architecture-review` |
| HFI | `/help/first-login-workspace` | Help topic | later-chapter | — | uncovered | help center | `/help/first-login-workspace` |
| HGX | `/help/getting-started` | Help topic | later-chapter | — | uncovered | help center | `/help/getting-started` |
| HGE | `/help/glossary` | Help topic | later-chapter | — | uncovered | help center | `/help/glossary` |
| GO | `/help/governance-approval` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-approval` |
| EGO | `/help/governance-infrastructure-ask` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-ask` |
| EGX | `/help/governance-infrastructure-diagram-reconcile` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-diagram-reconcile` |
| GID | `/help/governance-infrastructure-diagrams` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-diagrams` |
| HEG | `/help/governance-infrastructure-drift` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-drift` |
| HE4 | `/help/governance-infrastructure-remediation` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-remediation` |
| HGO | `/help/governance-infrastructure-resources` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-resources` |
| HE5 | `/help/governance-infrastructure-terraform` | Help topic | later-chapter | — | uncovered | help center | `/help/governance-infrastructure-terraform` |
| HEM | `/help/impact-preview` | Help topic | later-chapter | — | uncovered | help center | `/help/impact-preview` |
| EIM | `/help/impact-preview-vs-architecture-envelope` | Help topic | later-chapter | — | uncovered | help center | `/help/impact-preview-vs-architecture-envelope` |
| HIM | `/help/improvement-planning` | Help topic | later-chapter | — | uncovered | help center | `/help/improvement-planning` |
| HIN | `/help/inhabit-the-architecture` | Help topic | later-chapter | — | uncovered | help center | `/help/inhabit-the-architecture` |
| EIN | `/help/inspect-stored-evidence` | Help topic | later-chapter | — | uncovered | help center | `/help/inspect-stored-evidence` |
| HEI | `/help/integration-readiness` | Help topic | later-chapter | — | uncovered | help center | `/help/integration-readiness` |
| HEJ | `/help/jira-integration` | Help topic | later-chapter | — | uncovered | help center | `/help/jira-integration` |
| HMO | `/help/model-governance` | Help topic | later-chapter | — | uncovered | help center | `/help/model-governance` |
| HEN | `/help/notifications` | Help topic | later-chapter | — | uncovered | help center | `/help/notifications` |
| HPE | `/help/pilot-feedback` | Help topic | later-chapter | — | uncovered | help center | `/help/pilot-feedback` |
| HP | `/help/pilot-guide` | Help topic | later-chapter | — | uncovered | help center | `/help/pilot-guide` |
| EPO | `/help/policy-pack-delta-demo` | Help topic | later-chapter | — | uncovered | help center | `/help/policy-pack-delta-demo` |
| HEO | `/help/policy-packs` | Help topic | later-chapter | — | uncovered | help center | `/help/policy-packs` |
| EPR | `/help/preferences` | Help topic | later-chapter | — | uncovered | help center | `/help/preferences` |
| HPR | `/help/prior-manifest-retrieval` | Help topic | later-chapter | — | uncovered | help center | `/help/prior-manifest-retrieval` |
| PRO | `/help/procurement` | Help topic | later-chapter | — | uncovered | help center | `/help/procurement` |
| EPX | `/help/proxy-timeout-real-execute` | Help topic | later-chapter | — | uncovered | help center | `/help/proxy-timeout-real-execute` |
| HRC | `/help/recurrence-schedules` | Help topic | later-chapter | — | uncovered | help center | `/help/recurrence-schedules` |
| HRX | `/help/repeat-review-loop` | Help topic | later-chapter | — | uncovered | help center | `/help/repeat-review-loop` |
| HRE | `/help/report-a-problem` | Help topic | later-chapter | — | uncovered | help center | `/help/report-a-problem` |
| HR | `/help/review-guide` | Help topic | later-chapter | — | uncovered | help center | `/help/review-guide` |
| REV | `/help/review-packages` | Help topic | later-chapter | — | uncovered | help center | `/help/review-packages` |
| HRO | `/help/roi-summary` | Help topic | later-chapter | — | uncovered | help center | `/help/roi-summary` |
| HSX | `/help/scope` | Help topic | later-chapter | — | uncovered | help center | `/help/scope` |
| HE2 | `/help/sealed-record-vs-decision-register` | Help topic | later-chapter | — | uncovered | help center | `/help/sealed-record-vs-decision-register` |
| ESE | `/help/search-review-evidence` | Help topic | later-chapter | — | uncovered | help center | `/help/search-review-evidence` |
| HE3 | `/help/security-evidence-paths` | Help topic | later-chapter | — | uncovered | help center | `/help/security-evidence-paths` |
| HSE | `/help/security-trust` | Help topic | later-chapter | — | uncovered | help center | `/help/security-trust` |
| HSN | `/help/servicenow-integration` | Help topic | later-chapter | — | uncovered | help center | `/help/servicenow-integration` |
| HEK | `/help/sketch-a-change` | Help topic | later-chapter | — | uncovered | help center | `/help/sketch-a-change` |
| HSL | `/help/slack-integration` | Help topic | later-chapter | — | uncovered | help center | `/help/slack-integration` |
| HES | `/help/soc2-self-assessment` | Help topic | later-chapter | — | uncovered | help center | `/help/soc2-self-assessment` |
| HS | `/help/specialty-walkthroughs` | Help topic | later-chapter | — | uncovered | help center | `/help/specialty-walkthroughs` |
| HSP | `/help/sponsor-dashboard` | Help topic | later-chapter | — | uncovered | help center | `/help/sponsor-dashboard` |
| ESP | `/help/sponsor-report` | Help topic | later-chapter | — | uncovered | help center | `/help/sponsor-report` |
| HSR | `/help/standards-and-rules` | Help topic | later-chapter | — | uncovered | help center | `/help/standards-and-rules` |
| HET | `/help/structured-brief` | Help topic | later-chapter | — | uncovered | help center | `/help/structured-brief` |
| HEU | `/help/subprocessors` | Help topic | later-chapter | — | uncovered | help center | `/help/subprocessors` |
| HSY | `/help/system-gravity` | Help topic | later-chapter | — | uncovered | help center | `/help/system-gravity` |
| HEY | `/help/system-health` | Help topic | later-chapter | — | uncovered | help center | `/help/system-health` |
| HTE | `/help/teams-integration` | Help topic | later-chapter | — | uncovered | help center | `/help/teams-integration` |
| HTX | `/help/troubleshooting` | Help topic | later-chapter | — | uncovered | help center | `/help/troubleshooting` |
| HUX | `/help/users-and-roles` | Help topic | later-chapter | — | uncovered | help center | `/help/users-and-roles` |
| HEW | `/help/webhooks-integration` | Help topic | later-chapter | — | uncovered | help center | `/help/webhooks-integration` |
| HEH | `/help/which-mode-am-i-in` | Help topic | later-chapter | — | uncovered | help center | `/help/which-mode-am-i-in` |
| HWO | `/help/workspace-settings` | Help topic | later-chapter | — | uncovered | help center | `/help/workspace-settings` |
| SCX | `/insights/architecture-scorecard` | Insights | later-chapter | — | uncovered | operator shell | `/insights/architecture-scorecard` |
| INZ | `/integrations/azure-boards` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/azure-boards` |
| SCE | `/integrations/cloud-connections` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/cloud-connections` |
| INC | `/integrations/cloud-connections/aws` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/cloud-connections/aws` |
| IAZ | `/integrations/cloud-connections/azure` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/cloud-connections/azure` |
| IGC | `/integrations/cloud-connections/gcp` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/cloud-connections/gcp` |
| IIO | `/integrations/itsm/oauth/callback` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/itsm/oauth/callback` |
| IJX | `/integrations/jira` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/jira` |
| ISX | `/integrations/servicenow` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/servicenow` |
| ISN | `/integrations/slack` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/slack` |
| ITX | `/integrations/teams` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/teams` |
| IWX | `/integrations/webhooks` | Integrations | later-chapter | — | uncovered | operator shell | `/integrations/webhooks` |
| WH | `/why-archlucid` | Learning | later-chapter | — | uncovered | operator shell | `/why-archlucid` |
| AXX | `/accessibility` | Marketing | later-chapter | — | uncovered | marketing shell | `/accessibility` |
| ADR | `/account/preferences` | Marketing | later-chapter | — | uncovered | operator shell | `/account/preferences` |
| ADS | `/account/security` | Marketing | later-chapter | — | uncovered | operator shell | `/account/security` |
| SEC | `/assurance-status` | Marketing | later-chapter | — | uncovered | operator shell | `/assurance-status` |
| COM | `/compliance-journey` | Marketing | later-chapter | — | uncovered | marketing shell | `/compliance-journey` |
| COA | `/compliance/audit-evidence` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/audit-evidence` |
| COO | `/compliance/audit-evidence/[assessmentId]/snapshots/[snapshotId]/controls/[controlId]` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/audit-evidence/[assessmentId]/snapshots/[snapshotId]/controls/[controlId]` |
| COF | `/compliance/findings` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/findings` |
| COP | `/compliance/policy-packs` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/policy-packs` |
| COD | `/compliance/policy-packs/[id]` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/policy-packs/[id]` |
| COS | `/compliance/standards-and-rules` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/compliance/standards-and-rules` |
| DIS | `/digest/sponsor` | Marketing | later-chapter | — | uncovered | operator shell | `/digest/sponsor` |
| DIU | `/digest/sponsor/run/[runId]` | Marketing | later-chapter | — | uncovered | operator shell | `/digest/sponsor/run/[runId]` |
| FXX | `/faq` | Marketing | later-chapter | — | uncovered | marketing shell | `/faq` |
| GXX | `/get-started` | Marketing | later-chapter | — | uncovered | marketing shell | `/get-started` |
| IN | `/infrastructure` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure` |
| INS | `/infrastructure/ask` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/ask` |
| ICO | `/infrastructure/collection-agent` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/collection-agent` |
| IND | `/infrastructure/declared-connections` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/declared-connections` |
| IDI | `/infrastructure/diagram-reconcile` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/diagram-reconcile` |
| NDI | `/infrastructure/diagrams` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/diagrams` |
| IDR | `/infrastructure/drift` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/drift` |
| INX | `/infrastructure/extract-upload` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/extract-upload` |
| INM | `/infrastructure/manual-upload` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/manual-upload` |
| IRE | `/infrastructure/resources` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/resources` |
| ICL | `/infrastructure/resources/[cloudResourceId]` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/resources/[cloudResourceId]` |
| INN | `/infrastructure/snapshots-drift` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/snapshots-drift` |
| ITE | `/infrastructure/terraform` | Marketing | later-chapter | — | uncovered | operator shell | `/infrastructure/terraform` |
| CXX | `/insights/compare-two-reviews` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/compare-two-reviews` |
| INI | `/insights/impact-preview` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/impact-preview` |
| PLA | `/insights/improvement-planning` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/improvement-planning` |
| INL | `/insights/improvement-planning/plans/[planId]` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/improvement-planning/plans/[planId]` |
| INP | `/insights/patterns` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/patterns` |
| INA | `/insights/patterns/[patternKey]` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/patterns/[patternKey]` |
| SXX | `/insights/search-review-evidence` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/search-review-evidence` |
| INW | `/insights/workspace-health` | Marketing | later-chapter | — | uncovered | operator shell | `/insights/workspace-health` |
| P | `/pricing` | Marketing | later-chapter | — | uncovered | marketing shell | `/pricing` |
| PRB | `/privacy` | Marketing | later-chapter | — | uncovered | marketing shell | `/privacy` |
| QXX | `/quick-scan` | Marketing | later-chapter | — | uncovered | marketing shell | `/quick-scan` |
| SE2 | `/securenow-sku` | Marketing | later-chapter | — | uncovered | marketing shell | `/securenow-sku` |
| SEA | `/security/assigned-to-me` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/security/assigned-to-me` |
| SEP | `/security/public-ip-assessment` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/security/public-ip-assessment` |
| SRE | `/security/remediation-instances` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/security/remediation-instances` |
| ERE | `/security/remediation-patterns` | Marketing | later-chapter | — | uncovered | SecureNow operator shell | `/security/remediation-patterns` |
| SEE | `/see-it` | Marketing | later-chapter | — | uncovered | marketing shell | `/see-it` |
| SRH | `/showcase/[runId]` | Marketing | later-chapter | — | uncovered | marketing shell | `/showcase/[runId]` |
| SIG | `/signup` | Marketing | later-chapter | — | uncovered | marketing shell | `/signup` |
| SVX | `/signup/verify` | Marketing | later-chapter | — | uncovered | marketing shell | `/signup/verify` |
| TXX | `/trust` | Marketing | later-chapter | — | uncovered | marketing shell | `/trust` |
| WXX | `/welcome` | Marketing | later-chapter | — | uncovered | marketing shell | `/welcome` |
| WHY | `/why` | Marketing | later-chapter | — | uncovered | marketing shell | `/why` |
| WHX | `/why-securenow` | Marketing | later-chapter | — | uncovered | marketing shell | `/why-securenow` |
| ARF | `/architecture/first-review-guide` | Onboarding | later-chapter | — | uncovered | operator shell | `/architecture/first-review-guide` |
| GRA | `/insights/evidence-graph` | Planning | later-chapter | — | uncovered | operator shell | `/insights/evidence-graph` |
| HPO | `/help/pilot-outcomes` | Redirect shim | later-chapter | — | uncovered | help center | `/help/pilot-outcomes` |
| HCD | `/shell/contextual-help-drawer` | Shell overlay | later-chapter | — | uncovered | operator shell | `/shell/contextual-help-drawer` |
| DSH | `/architecture/sponsor-dashboard` | Sponsor | later-chapter | — | uncovered | operator shell | `/architecture/sponsor-dashboard` |
| SPP | `/insights/pilot-outcomes` | Sponsor report | later-chapter | — | uncovered | operator shell | `/insights/pilot-outcomes` |
| SPR | `/insights/roi-summary` | Sponsor report | later-chapter | — | uncovered | operator shell | `/insights/roi-summary` |
| SPE | `/insights/sponsor-report` | Sponsor report | later-chapter | — | uncovered | operator shell | `/insights/sponsor-report` |
| SER | `/administration/users?tab=roles` | Tab surface | later-chapter | — | uncovered | operator shell | `/administration/users` |
| SSU | `/administration/users?tab=users` | Tab surface | later-chapter | — | uncovered | operator shell | `/administration/users` |
| ARB | `/architecture/digests?tab=get-started` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/digests` |
| ARS | `/architecture/digests?tab=schedule` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/digests` |
| AIS | `/architecture/digests?tab=subscriptions` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/digests` |
| REA | `/architecture/reviews/[reviewId]?reviewTab=activity` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| RED | `/architecture/reviews/[reviewId]?reviewTab=architecture` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| REC | `/architecture/reviews/[reviewId]?reviewTab=decisions-remediation` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| REE | `/architecture/reviews/[reviewId]?reviewTab=evidence` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| REF | `/architecture/reviews/[reviewId]?reviewTab=findings` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| REO | `/architecture/reviews/[reviewId]?reviewTab=overview` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| REG | `/architecture/reviews/[reviewId]?reviewTab=policies` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| RPK | `/architecture/reviews/[reviewId]?reviewTab=review-package` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/[reviewId]` |
| AED | `/architecture/reviews/new?path=detailed` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/new` |
| ARG | `/architecture/reviews/new?path=guided-intake` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/new` |
| ARQ | `/architecture/reviews/new?path=quick-review` | Tab surface | later-chapter | — | uncovered | operator shell | `/architecture/reviews/new` |
| ADT | `/governance/advisory-scans?tab=scans` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/advisory-scans` |
| AD | `/governance/advisory-scans?tab=schedules` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/advisory-scans` |
| GOC | `/governance/alert-rules?tab=advanced-rules` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/alert-rules` |
| ALE | `/governance/alert-rules?tab=notifications` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/alert-rules` |
| GLR | `/governance/alert-rules?tab=rules` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/alert-rules` |
| GOS | `/governance/alert-rules?tab=test-alerts` | Tab surface | later-chapter | — | uncovered | operator shell | `/governance/alert-rules` |
| ACX | `/internal/configuration` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/configuration` |
| ADD | `/internal/demo-readiness` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/demo-readiness` |
| ADE | `/internal/deployment-status` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/deployment-status` |
| AEX | `/internal/evidence-proposals` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/evidence-proposals` |
| AFX | `/internal/fleet-llm-cogs` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/fleet-llm-cogs` |
| AHX | `/internal/health` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/health` |
| AII | `/internal/integrations/itsm` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/integrations/itsm` |
| INO | `/internal/operational-errors` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/operational-errors` |
| APX | `/internal/pricing-quote-aging` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/pricing-quote-aging` |
| IPR | `/internal/product-line` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/product-line` |
| ARX | `/internal/rag-health` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/rag-health` |
| INE | `/internal/recommendation-learning` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/recommendation-learning` |
| ATX | `/internal/tenant-health` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/tenant-health` |
| INT | `/internal/tenants` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/tenants` |
| ATD | `/internal/trial-funnel` | Admin | out-of-demo | — | out-of-demo | internal shell | `/internal/trial-funnel` |
| OID | `/internal/failed-integration-messages` | Advisory | out-of-demo | — | out-of-demo | internal shell | `/internal/failed-integration-messages` |
| 4XX | `/403` | Auth | out-of-demo | — | out-of-demo | auth flow | `/403` |
| AUB | `/auth/bootstrap` | Auth | out-of-demo | — | out-of-demo | auth flow | `/auth/bootstrap` |
| ACB | `/auth/callback` | Auth | out-of-demo | — | out-of-demo | auth flow | `/auth/callback` |
| AUI | `/auth/invite` | Auth | out-of-demo | — | out-of-demo | auth flow | `/auth/invite` |
| ASU | `/auth/session-expired` | Auth | out-of-demo | — | out-of-demo | auth flow | `/auth/session-expired` |
| ASI | `/auth/signin` | Auth | out-of-demo | — | out-of-demo | auth flow | `/auth/signin` |
| DEX | `/demo/explain` | Internal | out-of-demo | — | out-of-demo | internal shell | `/demo/explain` |
| CON | `/help/configuration-reference` | Internal | out-of-demo | — | out-of-demo | internal shell | `/help/configuration-reference` |
| ING | `/internal/agent-model-catalog` | Internal | out-of-demo | — | out-of-demo | internal shell | `/internal/agent-model-catalog` |
| IPL | `/internal/platform-bundled-policy-packs` | Internal | out-of-demo | — | out-of-demo | internal shell | `/internal/platform-bundled-policy-packs` |
| REP | `/internal/validate-route` | Marketing | out-of-demo | — | out-of-demo | internal shell | `/internal/validate-route` |
| INR | `/internal/product-learning` | Onboarding | out-of-demo | — | out-of-demo | internal shell | `/internal/product-learning` |

<!-- demo-video-coverage-table:end -->

## Maintenance

- Add a chapter by extending the path sets in `scripts/ci/demo_video_coverage.py`, then run `--write`.
- Do not hand-edit the table between the markers. The unit test compares it to the generator.
- Do not record customer data to fill an empty row.
