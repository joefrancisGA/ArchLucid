> **Scope:** User-facing operator routes in the **Security** product shell (`NEXT_PUBLIC_ARCHLUCID_PRODUCT=security`). This inventory does not claim live reachability, tenant authorization, or participant comprehension. It reconciles navigation exposure, journey membership, and existing synthetic evidence.

# CW-003 — SecureNow route / role / journey matrix

**Pinned UI revision:** `82370a0cf6b9519b58578b34f248b4faeff582e5` (post–#10782 D1–D3). Walkthrough harness (retry + `@cw-stuck`): trunk **`961cbbb9be`** (**#10786** merged).

## Coverage vocabulary

| Code | Meaning |
| --- | --- |
| **CW-syn** | Opt-in cognitive walkthrough packet and/or `securenow-free.browser.ts` (mock Reader, loopback API). |
| **E2E-mock** | Other `securenow-*.mock.spec.ts` on `playwright.securenow-mock.config.ts` (functional mock, not walkthrough packets). |
| **UI-rate** | Listed in [`securenow-ui-rate-route-registry.ts`](../../../archlucid-ui/e2e/securenow-ui-rate-route-registry.ts) for screenshot / rating sweeps only. |
| **Human** | Owner or QA session required ([GTM backlog](../../go-to-market/GTM_BACKLOG.md)); fixture evidence does not close the row. |
| **N/A** | Blocked or architecture-only in Security shell per [`product-line-catalog.ts`](../../../archlucid-ui/src/lib/product-line/product-line-catalog.ts). |
| **—** | Not yet verified at this level (no blanket “uncovered” claim). |

## Journeys (membership)

| Journey ID | Goal | Canonical entry | GTM / CW link |
| --- | --- | --- | --- |
| **J-free-link** | Useful Free public-IP assessment (+ optional diagram) from a **shared URL** | `/security/public-ip-assessment` (`?snapshotId=` optional) | CW-001, CW-002, M-311 teach-back |
| **J-free-preview** | Signed-in Free participant with grant: diagram + IP assessment; without grant: denial | Sign-in → granted snapshot scope (preview env) | **G-QA-08** |
| **J-stuck** | Self-serve recovery when blocked | Home → **When you are stuck** | **M-315** |
| **J-collect** | Establish or refresh inventory | Home setup / `/integrations/cloud-connections` | CW-003 follow-on; supports G-QA-08 |
| **J-remediate** | Ranked path → tracked fix | `/security/remediation-factory` → instances | E2E-mock partial; human TTV walks |

## Roles and editions (visibility)

| Context | Nav / routes | Evidence today |
| --- | --- | --- |
| **Mock Reader** (Free assessment harness) | `/security/public-ip-assessment` only; minimal shell | **CW-syn** (four packet types when all capture flags set) |
| **Mock signed-in operator** (cognitive mock host) | Full Security sidebar per [`securenow-nav-reshape.ts`](../../../archlucid-ui/src/lib/product-line/securenow-nav-reshape.ts) | **CW-syn** (`@cw-stuck`, four rows); **E2E-mock** spot checks; **UI-rate** breadth |
| **Free edition + snapshot grant** | Same routes; API grants gate diagram + assessment reads | **Human** (**G-QA-08**) |
| **Free edition, no grant** | Same URLs; API denies deliverables | **Human** (**G-QA-08**) |
| **Edition `generic` vs `uhg`** | UHG may lock product line and add edition nav overlay | **—** (deployment config; not in Free fixture) |

## Primary sidebar destinations (Security shell)

Sources: [`securenow-nav-labels.ts`](../../../archlucid-ui/src/lib/product-line/securenow-nav-labels.ts), [`securenow-nav-reshape.ts`](../../../archlucid-ui/src/lib/product-line/securenow-nav-reshape.ts), [`securenow-data-sources-home-copy.ts`](../../../archlucid-ui/src/lib/product-line/securenow-data-sources-home-copy.ts).

| Route | Nav group | Journeys | Coverage |
| --- | --- | --- | --- |
| `/` | Home | J-collect, J-stuck, J-remediate | **CW-syn** (`@cw-collect*`, `@cw-remediate*`, `@cw-stuck` via Pilot & evidence); **Human** (M-315) |
| `/security/assigned-to-me` | Your work / Findings | J-remediate | **CW-syn** (`@cw-remediate-assigned` Home, `@cw-sidebar-findings-assigned` sidebar); UI-rate |
| `/compliance/findings` | Findings | J-remediate | **CW-syn** (`@cw-remediate-findings` Home, `@cw-sidebar-findings-all` sidebar); UI-rate |
| `/infrastructure/resources` | Environment | J-collect | **CW-syn** (`@cw-collect-resources` Home, `@cw-sidebar-environment-resources` sidebar); UI-rate |
| `/infrastructure/diagrams` | Environment | J-free-preview, J-collect | **CW-syn** (`@cw-collect-diagrams` Home, `@cw-sidebar-environment-diagrams` sidebar); UI-rate; **Human** (G-QA-08 download/grant) |
| `/infrastructure/diagram-reconcile` | Environment | J-collect | **CW-syn** (`@cw-collect-reconcile` Home, `@cw-sidebar-environment-reconcile` sidebar); UI-rate |
| `/infrastructure/snapshots-drift` | Environment / Your work | J-collect | **CW-syn** (`@cw-collect-drift` Home, `@cw-sidebar-environment-drift` sidebar); UI-rate |
| `/infrastructure/ask` | Environment | J-collect | **CW-syn** (`@cw-collect-ask` Home, `@cw-sidebar-environment-ask` sidebar); UI-rate |
| `/infrastructure/terraform` | Environment | J-collect | **CW-syn** (`@cw-collect-terraform` Home, `@cw-sidebar-environment-terraform` sidebar); UI-rate |
| `/security/remediation-factory` | Remediation | J-remediate, J-stuck | **CW-syn** (`@cw-remediate-home` Home, `@cw-sidebar-remediate-factory` sidebar, `@cw-stuck`); UI-rate; E2E-mock (empty waves) |
| `/security/remediation-patterns` | Remediation | J-remediate | **CW-syn** (`@cw-remediate-patterns` Home, `@cw-sidebar-remediate-patterns` sidebar); UI-rate |
| `/security/remediation-instances` | Remediation | J-remediate, J-stuck | **CW-syn** (`@cw-remediate-instances` Home, `@cw-sidebar-remediate-instances` sidebar); UI-rate |
| `/compliance/policy-packs` | Compliance | — | **CW-syn** (`@cw-compliance-policy` Home, `@cw-sidebar-compliance-policy` sidebar); UI-rate |
| `/compliance/standards-and-rules` | Compliance | — | **CW-syn** (`@cw-compliance-standards` Home, `@cw-sidebar-compliance-standards` sidebar); UI-rate |
| `/compliance/audit-evidence` | Compliance | — | **CW-syn** (`@cw-compliance-audit` Home, `@cw-sidebar-compliance-audit` sidebar); UI-rate |
| `/integrations/cloud-connections` | Data sources | J-collect, J-stuck | **CW-syn** (`@cw-collect` Home, `@cw-sidebar-data-cloud` sidebar); UI-rate; **Human** (live connector) |
| `/infrastructure/collection-agent` | Data sources | J-collect | **CW-syn** (`@cw-collect-agent` Home, `@cw-sidebar-data-agent` sidebar); — (nav label; not in ui-rate registry slug list) |
| `/infrastructure/declared-connections` | Data sources | J-collect | **CW-syn** (`@cw-collect-declared` Home, `@cw-sidebar-data-declared` sidebar); UI-rate |
| `/administration/connection-status` | Data sources (Home row only in sidebar reshape) | J-stuck | **CW-syn** (`@cw-collect-connection-status` Home); UI-rate; **Human** (live connector) |
| `/infrastructure/manual-upload` | Data sources (label) | J-collect | **CW-syn** (`@cw-collect-manual-upload` Home, `@cw-sidebar-data-manual-upload` sidebar); UI-rate |
| `/infrastructure/extract-upload` | Via catalog / home rows | J-collect | — |
| `/integrations/jira` | Integrations | J-collect | **CW-syn** (`@cw-sidebar-jira`); UI-rate |
| `/integrations/servicenow` | Integrations | J-collect | **CW-syn** (`@cw-sidebar-servicenow`); UI-rate |
| `/integrations/teams` | Integrations | J-collect | **CW-syn** (`@cw-sidebar-teams`); UI-rate |

### Extra destinations (reachable, not primary nav)

| Route | Notes | Journeys | Coverage |
| --- | --- | --- | --- |
| `/security/public-ip-assessment` | **Not** in sidebar; shared-link entry; trial strip suppressed (D1) | J-free-link, J-free-preview | **CW-syn** |
| `/infrastructure/drift` | Legacy alias → snapshots-drift | — | — |
| `/integrations/cloud-connections/azure` | Hyperscaler detail | J-collect | UI-rate |
| `/administration/*` shared rows | notifications, users, identity, security-trust, system-health, auth-domains | — | UI-rate subset in registry |
| `/administration/securenow-*` | Internal pilot / readout operator pages | — | **N/A** buyer walk (admin rehearsal) |
| `/account/*`, `/auth/*`, `/help/*` | Always-allowed prefixes | — | Help: **UI-rate** (87 help slugs in registry); operator help hub **UI-rate** |

Architecture-only in Security shell (examples): `/administration/support`, `/administration/billing`, `/administration/branding`, `/architecture`, `/insights` — **N/A** here.

## Important states (J-free-link)

| State | Trigger (synthetic) | Captured? |
| --- | --- | --- |
| Preloaded snapshot results | `?snapshotId=` success | **CW-syn** (`first-view`, post–D2/D3) |
| Entry + manual snapshot ID | `@cw-entry` with-snapshot | **CW-syn** |
| Missing snapshot ID | `@cw-entry` without-snapshot | **CW-syn** |
| Assessment load 503 → retry | First fetch fails, second succeeds | **CW-syn** (`load-failed`, `recovered`; `SECURENOW_FREE_RETRY_WALKTHROUGH_CAPTURE=1`) |
| Revoked grant / diagram off | `securenow-free.browser.ts` assertions | Functional E2E; not all walkthrough checkpoints |

## M-315 stuck-state map

From [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md):

| Situation | Expected landing | Sidebar / route above |
| --- | --- | --- |
| Collection missing or stale | `/integrations/cloud-connections` | Data sources |
| Connector will not finish | `/administration/connection-status` | Data sources |
| No ranked path / not verified | `/security/remediation-factory`, `/security/remediation-instances` | Remediation |
| Still stuck | `mailto:support@archlucid.net?subject=SecureNow` | — |

Owner execution only — see [facilitator sheet](../facilitator/M-315-stuck-state-owner-check.md).

## Gaps (explicit, not implied passes)

- Homepage or marketing discovery of Free assessment (**—**; shared-link product decision).
- Signed-in session, grants, and preview feature flags (**Human**, **G-QA-08**).
- Live Azure collection, connectors, and ranked paths with real inventory (**Human** / pilot env).
- Full help catalog semantics (**UI-rate** volume only; CW-004 compares surfaces).
- Participant teach-back (**Human**, **M-311**).

## Maintenance

- Regenerate or diff against `SECURENOW_UI_RATE_ROUTES` when the registry changes (`scripts` / codegen owning that file).
- After each accepted CW journey, add a row or upgrade coverage codes here; link packets under `docs/cognitive-walkthrough/` decision briefs, not committed screenshots.