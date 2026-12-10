> **Scope:** Implementation plan for SecureNow AI agent exposure. Internal engineering only. A row does not authorize implementation, a release, customer Azure writes, or a second product.
> **Review:** [`SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md`](SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md)
> **Contracts:** [`../library/SECURENOW_ARCHITECT_PLANE.md`](../library/SECURENOW_ARCHITECT_PLANE.md) · [`../library/SECURENOW_ARCHITECT_HOLD.md`](../library/SECURENOW_ARCHITECT_HOLD.md) · [`../securenow/SECURENOW_REQUIREMENTS.md`](../securenow/SECURENOW_REQUIREMENTS.md)
> **Backlog:** [`../ACTIVE_TECHNICAL_BACKLOG.md`](../ACTIVE_TECHNICAL_BACKLOG.md) **FND-185**–**FND-193**
> **Status:** Proposed 2026-12-08. Not a 1.0 release blocker. Owner directs one FND per session.

# SecureNow AI agent exposure — FND plan

**Created:** 2026-12-08

SecureNow already ranks evidence-backed paths. This plan points those paths at Azure AI workloads and the identities those workloads use. It does not add a second attack-path engine, a second collector, or a runtime security gateway.

The buyer-facing name is a SecureNow capability, **AI agent exposure**. Campaign copy and any later meter stay on the GTM backlog after **FND-187** can be shown on a cited snapshot. This plan does not create a separate product.

**ENISA SOC agent roadmap (November 2026 draft):** seven-phase deployment gates in ENISA’s agentic cyber-operations report map to cited-path evidence in [`../library/ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md`](../library/ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md). That crosswalk does not implement ENISA phase approval in-product.

## Order

| Order | ID | Outcome | Depends on |
| --- | --- | --- | --- |
| 1 | **FND-185** | Azure inventory rows tagged as AI workloads | — |
| 2 | **FND-186** | Each tagged workload bound to snapshot identities, or an explicit evidence gap | **FND-185** |
| 3 | **FND-187** | Privilege, reachability, and capability-to-flow paths from those identities | **FND-186** |
| 4a | **FND-188** | Who can write a retrieval store | **FND-186** |
| 4b | **FND-189** | Where sensitive data may move from an AI workload | **FND-187** |
| 4c | **FND-190** | Declared influence from untrusted content, never inferred from Resource Graph | **FND-185** |
| 5 | **FND-191** | Posture rules that cite those paths | **FND-187** |
| Parallel | **FND-192** | Written decision on whether Foundry agents, tools, and MCP servers are visible to Reader collection | — |
| Last | **FND-193** | Independent fixtures for **FND-187**–**FND-190** | Those FNDs |

**FND-188**, **FND-189**, and **FND-190** can proceed in parallel after their dependencies. **FND-192** does not block **FND-185**–**FND-187**. A “not visible” result closes **FND-192** and leaves MCP tool security deferred.

## Shared rules

Every slice below reuses the architect plane:

- One Azure collector family. No second ZIP and no `Get-SecureNowAttackPathPackage.ps1`.
- Paths are `SecurityEvidencePath` records. Operational findings cite `PathId`. Do not add an `IFindingEngine`.
- Provenance stays `ObservedFact`, `DerivedFact`, `DeterministicInference`, `AiInference`, or `HumanAssertion`. Confidence stays an ordinal `PathConfidenceBand`. The band is the weakest hop.
- Copy says **may access** or **may reach**. It does not say data leaked, an attack occurred, or a model is safe.
- Remediation stays advisory. Verification is the next snapshot. No ARM writes, no credential revoke, no `terraform apply`.
- Missing companions and missing control-plane fields are `InsufficientEvidence`. They are not an implicit allow and not a silent pass.
- Tenant scope follows ADR 0037. Path and assertion rows carry `TenantId`.
- Each new type is its own file. Null inputs fail closed. Prefer existing snapshot joins over a new store.
- Security: reader-only collection, no secret values, AI cannot authorize a finding. Scalability: paths stay on the snapshot neighborhood already used by SA engines. Reliability: idempotent path ingest; a gap is a labeled gap. Cost: deterministic engines only; no estate-wide model calls to invent topology.

## FND-185 — AI workload classification

**Question:** Which snapshot resources are AI workloads?

**Build:** A classifier over resource types already present on the Azure inventory snapshot. Cover `Microsoft.CognitiveServices/` accounts (including Azure OpenAI and Foundry accounts), `Microsoft.MachineLearningServices/workspaces`, and `Microsoft.Search/searchServices`. Unknown types stay untagged.

**Reuse:** `AzureInventoryDataFlowStageResolver` and `AzureInventorySecurityBaselineClassifier` already recognize these families. Extend that recognition. Do not add a collector.

**Done when:** Focused tests tag the three families, leave a storage account untagged, and do not invent public-network or identity fields that the row does not contain.

## FND-186 — Workload identity binding

**Question:** Which identities can this AI workload use?

**Build:** Join each **FND-185** workload to managed identities and role assignments already on the snapshot. Emit a binding when the identity edge is present. When it is absent, emit `InsufficientEvidence` for that workload. An unbound workload is not “no access.”

**Reuse:** Snapshot identity rows and existing `USES_IDENTITY` / role edges. Do not call Entra Graph from this slice. The existing Entra companion stays fail-soft.

**Done when:** A fixture with a managed identity and a role assignment binds. A fixture with the workload and no identity records the gap and emits no privilege path.

## FND-187 — Agent blast radius

**Question:** If this workload identity is compromised, what may it reach?

**Build:** Start the existing privilege, intended-reachability, and capability-to-flow runners from **FND-186** bindings. Materialize operational findings that cite `PathId`. Rank and cut points stay on the current SA-09 / SA-10 rules. Explain only cited paths.

**Reuse:** SA-03, SA-05, SA-06, and SA-07. This is a new starting set, not a new path kind family and not a new score.

**Done when:** A synthetic snapshot where the workload identity has data-plane read on a storage account emits a cited path whose band is the weakest hop. The same snapshot without that role emits no privilege path. A public-network hop is not described as observed traffic.

**Show this before any buyer narrative.** It is the first slice a reviewer can inspect.

## FND-188 — Retrieval-store write exposure

**Question:** Who can change what the AI workload retrieves?

**Build:** A privilege path for write roles on the AI Search resource and on storage accounts that the snapshot already links as the index backing store. The finding states who can modify the store.

**Out of this FND:** Detecting poisoned embeddings, memory tampering, or a malicious document. Those are not visible as control-plane writes.

**Done when:** A write role emits a path. A read role does not. A search service with no index ACL in the snapshot is `InsufficientEvidence`, not “integrity intact.”

## FND-189 — AI egress capability-to-flow

**Question:** Where may information move from this workload?

**Build:** Capability-to-flow from the bound identity across existing network and dependency edges to inference endpoints, search, and logging resources present on the snapshot.

**Done when:** A public endpoint plus an identity path is capability-to-flow, banded by the weakest hop, and copy says may reach. A private-only workload with no egress edge does not become a leak finding. Missing flow logs stay intended reachability, not observed flow.

## FND-190 — Declared influence

**Question:** Can untrusted content steer an identity that has reach?

**Build:** An influence edge only from a `SecurityAssetAssertion`-style human assertion with a required expiry. Provenance is `HumanAssertion`. Resource Graph must not create this edge. Expired assertions do not participate. Engines must not promote the edge to `ObservedFact`.

**Done when:** A current assertion links a declared content source to a tagged workload. An expired assertion does not. A snapshot with no assertion has no influence edge and does not imply the content is trusted.

## FND-191 — Posture pack over cited paths

**Question:** Which architecture claims are supported by the paths above?

**Build:** Rules on the existing policy-pack seam, extending **AI-06** rather than a new `INV-*` catalog or a second `AI-001` numbering. Map rule ids to a pinned MITRE ATLAS technique, an OWASP generative-AI or agentic category, and a NIST AI RMF function where the mapping is real. A rule passes only when the cited path or configuration evidence is present. An enabled content-safety or prompt-filter flag alone is not a pass.

**Reuse:** [`SPEC_AI06_AGENTIC_AI.md`](../library/ai-pack-design-specs/SPEC_AI06_AGENTIC_AI.md). Keep the disclaimer that the pack is architecture posture, not a certification that an agent will behave safely.

**Done when:** Pack tests cover one supported finding, one “guard enabled but no path evidence” non-pass, and the framework-mapping disclaimer. No `Critical` severity. No rule claims runtime resistance to prompt injection.

**Engineering (complete, 2026-12-08):** AI-06 corpus **1.1.2**, path + GPI coverage proof, pre-finalize and pack-detail operator UX, FND-191 smoke ratchet. See [`../assurance/FND191_ENGINEERING_CLOSEOUT.md`](../assurance/FND191_ENGINEERING_CLOSEOUT.md). GTM buyer dogfood remains open.

## FND-192 — Foundry agent, tool, and MCP visibility

**Question:** Can Reader-role collection see Foundry agent definitions, tool connections, and MCP server registrations?

**Build:** A short decision record from read-only API inspection. No product edges.

**Done when:** The record states the API surface checked and one of two outcomes. **Visible:** name the smallest optional companion, still fail-soft, for a later FND. **Not visible:** MCP and tool-configuration posture stays deferred. Either outcome closes this FND. Guessed tool graphs do not.

**Engineering (complete, 2026-12-08):** Decision **Not visible** — SecureNow does not surface Foundry agents, tools, or MCP for operators today; MCP/tool posture stays on **AI-06** and human assertions. Microsoft ARM child types for projects/agents are documented; optional lab capture runbook remains for a future companion FND. See [`FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md`](FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md) and [`../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md`](../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md).

## FND-193 — Regression gate

**Question:** Do the new starting points preserve existing path semantics?

**Build:** Synthetic snapshots, independent of the production ranker, for:

- workload identity with read reach
- workload identity with no role
- write on a retrieval store versus read only
- may-reach egress versus no egress edge
- current influence assertion versus expired assertion
- a non-AI storage account that must not appear as an AI workload

**Done when:** The focused tests fail on a path emitted without a role, on a leak claim, and on an influence edge created without an assertion. They pass on the cited positive cases.

Live dogfood against the ArchLucid subscription that hosts Azure OpenAI, AI Search, and Content Safety is owner execution. Unit tests do not close that run. Record it on the GTM backlog when the owner schedules it. Do not treat a fixture pass as a production assessment.

## Not in this plan

| Idea | Disposition |
| --- | --- |
| Runtime suspend, credential revoke, tool kill switch | Stays under **SA-22**. Needs an ADR before any FND. |
| Single score that assumes an AI-speed attacker | Rejected. Ranking stays on independent SA-09 dimensions. |
| Active prompt-injection campaigns | Separate program. Authorization, safety, and cost are not this plan. |
| New graph types for every AI noun (`AIModel`, `AgentMemory`, `MCPServer`, …) | Rejected. Tag resources and identities. **FND-190** is the only new edge, and it is declared. |
| Shadow AI outside Azure | Out of scope. Ungoverned Azure AI resources are the only discovery claim. |
| Separate “AI Defense” product or binary | Out of scope. Same API, same UI shell, same collector. |
| Marketing site, SKU, or meter | GTM, after **FND-187** is inspectable. |

## Implementation status (engineering snapshot)

| FND | Shipped in repo | Not done yet |
| --- | --- | --- |
| **185** | **Engineering closed** — classifier, explorer/hub tags, list `aiWorkloadKind`, ML data-flow Transform, optional SQL `AiWorkloadKind` on identities (migration **458**, [#10328](https://github.com/joefrancisGA/ArchLucid/pull/10328)) ([`FND185_FND186_ENGINEERING_CLOSEOUT.md`](../assurance/FND185_FND186_ENGINEERING_CLOSEOUT.md)) | GTM live demo SQL only |
| **186** | **Engineering closed** — binder, hub exposure, bindings list API + hub panel, materialized bindings + Entra companion (migrations **459**–**460**, [#10344](https://github.com/joefrancisGA/ArchLucid/pull/10344)) ([`FND185_FND186_ENGINEERING_CLOSEOUT.md`](../assurance/FND185_FND186_ENGINEERING_CLOSEOUT.md)) | GTM live demo SQL only |
| **187** | **Engineering closed** — matchers, seeds, factory/UI, neighborhood C2F `runScope`, FND-193 pinned oracle ([`FND187_ENGINEERING_CLOSEOUT.md`](../assurance/FND187_ENGINEERING_CLOSEOUT.md)) | Live SQL demo inventory rows (GTM) |
| **193** | **Engineering closed** — JSON oracle + harness + CI + Python mirror ([`FND193_ENGINEERING_CLOSEOUT.md`](../assurance/FND193_ENGINEERING_CLOSEOUT.md)) | Live dogfood (GTM); oracle extension only when new exposure kinds ship |
| **188** | **Engineering closed** — backing-store catalog, ACL insufficient evidence, factory/path flags + view chips, FND-193 oracle extension ([`FND188_ENGINEERING_CLOSEOUT.md`](../assurance/FND188_ENGINEERING_CLOSEOUT.md)) | Tag non–AI-originating write principals if product expands scope; live demo SQL rows (GTM) |
| **189** | **Engineering closed** — AI egress destinations in C2F enumerator, `aiEgressExposure` metadata/narratives, factory views ([`FND189_ENGINEERING_CLOSEOUT.md`](../assurance/FND189_ENGINEERING_CLOSEOUT.md)) | Public-endpoint correlation beyond NSG egress; dependency-only logging edges without privilege hops |
| **190** | **Engineering closed** — `INFLUENCED_BY` edges + persisted privilege-path hops, factory/path UX, resource-hub assertion panel (create/renew/revoke), create validation, FND-193 oracle ([`FND190_ENGINEERING_CLOSEOUT.md`](../assurance/FND190_ENGINEERING_CLOSEOUT.md)) | Live demo SQL (GTM) only |
| **191** | **Engineering closed** — AI-06 v1.1.2 (33 rules), path + GPI proof, pre-finalize/pack-detail UX ([#10277](https://github.com/joefrancisGA/ArchLucid/pull/10277)–[#10284](https://github.com/joefrancisGA/ArchLucid/pull/10284); [`FND191_ENGINEERING_CLOSEOUT.md`](../assurance/FND191_ENGINEERING_CLOSEOUT.md)) | GTM buyer dogfood; optional corpus/GPI tweaks on product request |
| **192** | **Engineering closed** — **Not visible** decision + lab runbook ([#10288](https://github.com/joefrancisGA/ArchLucid/pull/10288)) | Optional owner lab capture for future companion FND |

## Session rule

Implement one FND. Cite its id in the commit. Do not start the next FND in the same session unless the owner names it. Do not reopen SA-01–SA-21 as greenfield.
