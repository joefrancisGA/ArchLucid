> **Scope:** Architecture Decision Records (ADR) - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).


# Architecture Decision Records (ADR)

**Last reviewed:** 2026-09-13

Short, durable decisions for ArchLucid. Each file is **immutable** once accepted; supersede with a new ADR rather than rewriting history. Historical ADRs removed 2026-08-02 are listed in [`redirects.md`](../../redirects.md#historical-adrs-removed-2026-08-02). **Completed decisions roll-up:** [`completed_adrs.md`](completed_adrs.md).

| ADR | Title |
|-----|--------|
| [0001](0001-hosting-roles-api-worker-combined.md) | Hosting roles: Api, Worker, Combined |
| [0004](0004-transactional-outbox-retrieval-indexing.md) | Transactional outbox for retrieval indexing |
| [0005](0005-llm-completion-pipeline.md) | LLM completion pipeline, cache, quota, metrics |
| [0006](0006-url-path-api-versioning.md) | URL-path API versioning (`/v1`) |
| [0007](0007-effective-governance-merge.md) | Effective governance merge (policy pack resolution) |
| [0008](0008-alert-dedupe-scopes.md) | Alert deduplication scopes |
| [0009](0009-digest-delivery-failure-semantics.md) | Digest delivery failure semantics |
| [0011](0011-inmemory-vs-sql-storage-provider.md) | `ArchLucid:StorageProvider` — InMemory vs Sql |
| [0013](0013-api-versioning-and-json-schema-versioning.md) | API versioning (Asp.Versioning) + JSON **`schemaVersion`** on aggregates |
| [0014](0014-trial-enforcement-boundary.md) | Trial enforcement — server-side gate, run UoW increment, idempotent seats |
| [0015](0015-trial-tier-authentication-model.md) | Trial-tier authentication — External ID (MSA/Google) + optional local email/password |
| [0016](0016-billing-provider-abstraction.md) | Billing provider abstraction — Stripe + Azure Marketplace + SQL idempotency |
| [0017](0017-azure-app-configuration-deferred.md) | Azure App Configuration — **deferred** for v1 on cost grounds (companion: [`AZURE_APP_CONFIGURATION_FUTURE_ADOPTION.md`](../../library/AZURE_APP_CONFIGURATION_FUTURE_ADOPTION.md)) |
| [0018](0018-background-workloads-container-apps-jobs.md) | Background workloads — **Container Apps Jobs** + `ArchLucid.Jobs.Cli` (not Functions); offload manifest + first job `advisory-scan` |
| [0019](0019-logic-apps-standard-edge-orchestration.md) | Azure Logic Apps (Standard) — narrow edge orchestration + human-in-the-loop; complements ADR 0016 / 0018 |
| [0020](0020-azure-primary-platform-permanent.md) | **Azure** as primary and permanent platform — narrative + ops alignment (not multi-cloud hedge) |
| [0024](0024-azure-devops-pipeline-task-parity-with-github-action.md) | Azure DevOps pipeline YAML parity with GitHub Actions — manifest delta job summary + sticky PR thread + PR status (**Status: Accepted**) |
| [0027](0027-demo-preview-cached-anonymous-commit-page.md) | Cached anonymous marketing **`GET /v1/demo/preview`** + **`/demo/preview`** page (**Status: Accepted**) |
| [0030](0030-coordinator-authority-pipeline-unification.md) | Coordinator → Authority pipeline unification (golden manifest / PR sequencing; supersedes removed ADRs 0010, 0021–0022, 0028–0029) |
| [0031](0031-cross-tenant-pattern-library.md) | Cross-tenant pattern library — anonymised vertical guidance (**Status: Accepted** 2026-05-03); see proposed reconciliation [0105](0105-privacy-preserving-cross-tenant-intelligence.md); production isolation remains governed by 0037 |
| [0032](0032-scim-v2-service-provider.md) | SCIM 2.0 inbound provisioning (Enterprise automation) |
| [0033](0033-first-real-value-single-env-var-flip.md) | First real value — `archlucid try --real` + **`ARCHLUCID_REAL_AOAI`** gate |
| [0034](0034-segregation-of-duties-entra-oid-actor-keys.md) | Segregation of duties — Entra JWT `tid`/`oid` canonical actor keys + additive DB columns (**Status: Accepted**) |
| [0035](0035-architecture-invariant-catalog.md) | Architecture invariant catalog — `INV-*` registry + enforcement waves via `TECH_BACKLOG` (**Status: Proposed**) |
| [0037](0037-tenant-isolation-without-rls-defense-in-depth.md) | Tenant isolation without SQL RLS — catalog boundary + layered controls (**Status: Accepted**; supersedes removed ADR 0003) |
| [0038](0038-run-durability-multi-store-outbox-production-secrets.md) | Run durability — async SQL default, transactional authority outbox, unified create UoW, Cosmos graph outbox, production-like Key Vault + SQL MI (**Status: Accepted**) |
| [0039](0039-commit-sealed-evidence-immutability.md) | Commit-sealed evidence immutability — DENY on sealed tables, agent-result enrichments overlay, startup probe (**Status: Accepted**) |
| [0040](0040-tamper-evident-lineage-without-worm-storage.md) | Tamper-evident proof lineage in application layer; **WORM storage tier out of scope** (**Status: Accepted**) |
| [0041](0041-fail-closed-scope-derivation.md) | Fail-closed tenant/workspace/project scope derivation on production-like hosts (**Status: Accepted**) |
| [0042](0042-canonical-run-write-surface.md) | Canonical run-lifecycle write surface — `v1/architecture/*` canonical, `/result` append-only; `v1/runs/*` + `v1/requests` aliases deprecated then **deleted** (TB-919, 2026-07-20) (**Status: Accepted**) |
| [0043](0043-durable-run-export-blob-push-outbox.md) | Durable run-export blob push outbox — replaces fire-and-forget `Task.Run` with `dbo.RunExportBlobPushOutbox` (**Status: Accepted**) |
| [0044](0044-durable-post-commit-projection-outbox.md) | Durable post-commit projection outbox — replaces five commit-path `Task.Run` side effects with `dbo.PostCommitProjectionOutbox` (**Status: Accepted**) |
| [0045](0045-committed-run-header-immutability.md) | Committed run header evidence-anchor immutability — `TR_Runs_SealCommittedHeader` on anchor columns when `GoldenManifestId` is set (**Status: Accepted**) |
| [0046](0046-committed-run-header-fk-repoint-detection.md) | Committed run header FK repoint detection — dangling/cross-run child links on evidence pointers (**Status: Accepted**) |
| [0047](0047-tenant-scoped-query-roslyn-guard.md) | Tenant-scoped persistence SQL Roslyn guard (ARCH006) — compile-time scope binding without RLS (**Status: Accepted**) |
| [0048](0048-socratic-intake-mutable-draft-lifecycle.md) | Socratic intake — mutable **draft-request lifecycle** in front of the single-shot run create (**Status: Accepted**; debate R3/R7/R11, SAQ-013) |
| [0049](0049-actor-descriptor-model.md) | Actor descriptor model — inferred-then-confirmed **set** of `(kind × trust-origin × contract)` triples (**Status: Accepted**; debate R1/R11) |
| [0050](0050-feasibility-classification-transparency-trail.md) | Feasibility classification (hard vs soft; hard is citation-gated) + **mandatory transparency trail** (**Status: Accepted**; debate R4/R5/R6) |
| [0051](0051-question-selection-engine.md) | Question selection engine — deterministic-first, LLM as **bounded selector**, packs own questions, k-anon learning (**Status: Accepted**; L0/L1 shipped, L2/VoI OPEN per O1-remainder; debate R7–R10) |
| [0052](0052-monetization-posture-decision-as-product.md) | Monetization posture — **decision-as-product**, seat license for the expert operator (**Status: Accepted**; debate R6/R13) |
| [0053](0053-enterprise-diagnostic-logging-observability-posture.md) | Enterprise diagnostic logging and observability posture — near-perfect structured, correlated, privacy-safe telemetry for V1 supportability (**Status: Accepted**; enforcement **TB-329–TB-336**) |
| [0054](0054-warm-standby-pool-sizing-sufficient.md) | Warm standby catalog pool sizing sufficient for V1 (**Status: Accepted**) |
| [0055](0055-pre-run-socratic-intake-loop.md) | Pre-run Socratic intake loop — absolute V1 requirement (**Status: Accepted**) |
| [0056](0056-manifest-online-fine-tuning-governance.md) | Manifest online fine-tuning governance (RAG-V2-003 / TB-594) (**Status: Accepted**) |
| [0057](0057-graph-rag-community-summarization-scope-decision.md) | Graph-RAG community summarization (RAG-V2-001 remainder) scope decision — options record; recommends keeping deferred pending G-REAL-06 pilot signal (**Status: Accepted** — decision-only, no feature code authorized) |
| [0058](0058-bounded-generative-question-tier.md) | Bounded generative question tier (L2g) + retrospective question mining (**Status: Proposed**) |
| [0059](0059-spa-bff-http-only-session-plan.md) | SPA BFF / HttpOnly session plan for GA (XSS residual H-10) (**Status: Accepted** 2026-09-06; LK-05–07) |
| [0060](0060-ai-model-chooser-provider-scope.md) | AI model chooser — provider scope, BYO Azure OpenAI, activation gates (**Status: Accepted** 2026-07-18) |
| [0061](0061-ddos-protection-posture-v1.md) | DDoS protection posture for V1 — Front Door platform DDoS; defer Network Protection (~$2,944/mo) until revisit triggers (**Status: Accepted** 2026-07-21; TB-908) |
| [0064](0064-buyer-vocabulary-api-and-schema-alignment.md) | Buyer-vocabulary API + spine SQL rename on **v1** (no v2) — review/finalize/signed-review-record (**Status: Accepted** 2026-08-05) |
| [0065](0065-curated-multi-engine-model-catalog.md) | Multi-engine model catalog — informed user choice with evaluation evidence **attached not gating**, fail-closed capability ladder + data boundary, two-tier selection authority; **supersedes ADR 0060 D1** (**Status: Accepted** 2026-08-07; TB-2103–TB-2110) |
| [0067](0067-create-architecture-and-review-co-equal-entry-points.md) | **Create architecture** and **Review** as co-equal entry points — no ordinal/funnel framing on the pair, symmetric CTA-inventory guard coverage; parity of entry points **not** of artifacts (**Status: Accepted** 2026-08-12) |
| [0068](0068-architecture-synthesis-and-review-evaluation-kernels.md) | Architecture synthesis and review evaluation are **two kernels** (Option K) — synthesis is not `IAgentExecutor` execute; review remains `AuthorityPipelineStagesExecutor`; amends ADR 0067 implementation standing only (**Status: Accepted** 2026-08-17) |
| [0069](0069-working-desk-one-work-object.md) | Working desk is **one resumable work object** — supersedes ADR 0067 peer start CTAs for Working only; Guided keeps co-equal Create + Review (**Status: Accepted** 2026-09-05) |
| [0070](0070-insight-density-controls-typed-engines.md) | Insight-density score **controls** typed-engine `FindingClassification` — demotion to checklist when predicate fails; R5 category-protect unchanged (**Status: Accepted** 2026-09-05) |
| [0071](0071-working-document-undo-vs-sealed-amend.md) | Working-document undo vs sealed amend — bounded draft undo stack; 300s toast unchanged (**Status: Accepted** 2026-09-05) |
| [0072](0072-working-canonical-work-identity.md) | Working canonical work URL after spawn — handoff not second desk; ADR 0068 tables unchanged (**Status: Accepted** 2026-09-05) |
| [0073](0073-transparency-trail-finalize-export-gate.md) | Transparency trail is a finalize and export gate — null trail blocks seal (**Status: Accepted** 2026-09-05) |
| [0074](0074-customer-visible-architecture-identity.md) | Customer-visible durable architecture identity — `dbo.Architectures` as named parent; drafts and reviews as children; supersedes stale “no Architectures nav” assessment for Working (**Status: Accepted** 2026-09-05) |
| [0075](0075-coordinator-audit-echo-fail-closed.md) | Coordinator audit echo fail-closed on governed mutations — finalize `Run.CommitCompleted` echo must not swallow durable write failures (**Status: Accepted** 2026-09-06) |
| [0076](0076-finding-disposition-conflict-409.md) | Finding disposition current-pointer conflict (409) — ADR 0076 / DR-08 (**Status: Accepted** 2026-09-06) |
| [0077](0077-working-architecture-is-the-locator.md) | Working architecture is the locator — review nests under identity; supersedes 0069/0072 Working URL clauses (**Status: Accepted** 2026-09-07; SY-01) |
| [0078](0078-career-artifact-honesty-contract.md) | Career artifact honesty contract — single fail-closed rules for stamp, finalize, and exports (**Status: Accepted** 2026-09-07; FC-02/03) |
| [0079](0079-working-desk-is-the-work-surface.md) | Working architecture desk is the work surface — Ask/Compare/Graph/Search/Findings nest on the identity; inbox is secondary (**Status: Accepted** 2026-09-07; SY-80/100) |
| [0080](0080-working-seat-never-buyer-polished.md) | Working seat is **never buyer-polished** — dense architect chrome is the product default; Guided/demo/trial keep eval skin (**Status: Accepted** 2026-09-07; WS-01) |
| [0081](0081-sidebar-nav-rows-label-only.md) | Sidebar nav rows are **label-only** — no visible helper copy under links; disabled reasons are screen-reader hints only (**Status: Accepted** 2026-09-08) |
| [0082](0082-decision-grade-provenance-fail-closed.md) | Decision-grade finding **provenance fail-closed** at emission and commit — ProvenanceKind A/B required; checklist/advisory exempt (**Status: Proposed** 2026-09-08; LP-01 / TB-1221 gates) |
| [0083](0083-promote-activate-submit-same-tx-audit.md) | Promote / activate / submit Required durable audit **co-commits** with domain writes — same SQL UoW pattern as TB-956 approve/reject (**Status: Proposed** 2026-09-08; LP-08 contract, LP-09 wiring) |
| [0084](0084-architecture-review-inputs-include-diagrams-and-bound-inventory.md) | Architecture review **decide inputs** include structured diagrams and bound inventory snapshots — ESI inspect stays separate; pixel-only is **NotVerifiable**, not silent drop (**Status: Proposed** 2026-09-09; AS-001 / wave 22 kernel) |
| [0085](0085-semantic-support-band-working-career-not-commit-gate.md) | Semantic **support band** on Working career surfaces — Supported / Unchecked / Unsupported / NotScored; structural provenance (0082) stays persist gate; default finalize **warns** on Unchecked, does not block on LLM faithfulness (**Status: Proposed** 2026-09-09; AS-056 / TB-1228) |
| [0086](0086-working-career-vs-rehearsal-doors.md) | Working **Career vs Rehearsal** doors — explicit chrome; host `AgentExecution:Mode` default may stay Simulator; Working must not present Simulator as unlabeled career work (**Status: Accepted** 2026-09-12; AS-076; **not** G-REAL-06) |
| [0087](0087-architecture-scoped-sharing-restrict-to-shares.md) | Optional **RestrictToShares** per architecture inside the tenant — View / Decide / Admin user grants; default workspace-visible; **no SQL RLS**; not chat or presence (**Status: Proposed** 2026-09-10; AS-086; amends 0074 §6 only) |
| [0088](0088-draft-patch-cas-mandatory.md) | Draft PATCH **CAS is mandatory** unless audited `forceOverwrite` — omit `expectedUpdatedUtc` is 409, not last-write-wins (**Status: Proposed** 2026-09-10; LW-001) |
| [0089](0089-livelihood-mutation-401-resume.md) | Livelihood **mutating** writes resume after 401 from `localStorage` with the same idempotency key — not GET, not auth bootstrap (**Status: Proposed** 2026-09-10; LW-007) |
| [0090](0090-architecture-work-lease-without-presence.md) | Soft exclusive **work-lease** on a draft (acquire / heartbeat / release / steal-with-confirm) — not live presence; ADR 0088 CAS still required (**Status: Proposed** 2026-09-10; LW-008) |
| [0091](0091-career-is-working-default-day.md) | Working production **Career is the default execute gravity** — Rehearsal is explicit; unlabeled Simulator is not the day’s work; host `AgentExecution:Mode` default stays Simulator (**Status: Accepted** 2026-09-12; CG-001; **not** G-REAL-06; does not rewrite 0086) |
| [0092](0092-working-cheap-what-if-envelope.md) | Working **labeled what-if envelope** without Career seal — cheap Rehearsal-stamped sketch; Career what-if stays R12 full run; **no** draft-diff Compare; kernels unmerged (**Status: Accepted** 2026-09-12; SN-001 / CE; **not** G-REAL-06; does not rewrite 0068/R12) |
| [0093](0093-false-hard-citation-working-career.md) | Working Career **hard infeasible** requires citation — uncited hard demoted or withheld on export; extends ADR 0050/R5; does not replace 0082; no 40th engine (**Status: Accepted** 2026-09-12; LN-001; **not** G-REAL-06) |
| [0094](0094-working-one-execute-gravity.md) | Working production **one execute gravity** — Career default per 0091; operator-experience is density not Mode; Guided/demo/trial remain eval; host `AgentExecution:Mode` stays Simulator (**Status: Accepted** 2026-09-12; MG-001; **not** G-REAL-06; does not delete Guided) |
| [0095](0095-sealed-record-governance-home.md) | Sealed review records **Governance inventory home** — list at `/governance/sealed-records`; desk remains Monday-morning; no tab collapse; legacy redirects (**Status: Accepted** 2026-09-12; DI-001; does not merge kernels) |
| [0096](0096-career-real-never-owns-the-tab.md) | Career **Real** execute never owns the tab — async operations (202 + poll); no `GET /v1/runs/{runId}/progress`; no fake percentComplete; Working not stay-on-this-page (**Status: Accepted** 2026-09-12; DW-001; **not** G-REAL-06) |
| [0097](0097-record-and-practice-user-facing-labels.md) | Working operator chrome uses **Record / Practice** user labels — stored tokens stay `career` / `rehearsal`; parse aliases `record` / `practice`; help slug `career-rehearsal-doors` unchanged (**Status: Accepted** 2026-09-12; RP wave) |
| [0098](0098-working-instrument-after-spawn-is-desk.md) | Working instrument after spawn is the architecture desk — nested review-detail is a job inspector (**Status: Proposed**; SG wave; **not** G-REAL-06) |
| [0099](0099-semantic-support-llm-judge-default-on-finalize.md) | Semantic support Premium LLM judge **default-on for Real finalize** — emit stays heuristic; warn-not-block; Simulator skip (**Status: Accepted** 2026-09-13; LY wave; supersedes LN-025 skip for finalize only; **not** G-REAL-06) |
| [0100](0100-working-inhabit-architecture-findings-document.md) | Working **inhabits** the architecture — pre-seal afternoon is document-grade findings work on that identity; nested review-detail stays a job inspector (**Status: Proposed**; IH wave; **not** G-REAL-06; does not rewrite 0068/0098) |
| [0101](0101-ai-diagram-assist-compiles-to-existing-controls.md) | AI diagram assist **compiles into existing controls** — view plans, model patches, narration, camera/path over compiled AST; not LLM Mermaid SoT (**Status: Proposed** 2026-09-13; DAU wave) |
| [0102](0102-first-login-live-workspace-explicit-training.md) | First login lands on **live tenant workspace**; **Training** is an explicit once-per-user choice; silent Customer Intake Demo scope is not the signed-in default (**Status: Proposed** 2026-09-20; live-seat wave) |
| [0103](0103-securenow-in-tenant-collection-agent.md) | SecureNow in-tenant collection agent and customer-owned blob handoff (**Status: Accepted** 2026-10-11; SN-COL-01) |
| [0104](0104-securenow-in-tenant-deployment.md) | SecureNow in-tenant deployment beside ArchLucid PaaS (**Status: Accepted** 2026-10-12; SN-DEP-01) |
| [0105](0105-privacy-preserving-cross-tenant-intelligence.md) | Privacy-preserving cross-tenant intelligence and tenant-originated contributions (**Status: Proposed** 2026-12-03; reconciles ADR 0031 with 0037; narrowly amends 0056 on acceptance for consented shared metadata training; preserves 0103/0104; FND-181–184) |
| [0106](0106-securenow-reachability-verdicts-from-evidence.md) | SecureNow reachability verdicts come from scoped evidence, not model prose (**Status: Proposed** 2026-12-07) |
| [0107](0107-fnd-001-capability-ownership-bounded-contexts.md) | FND-001 capability ownership and bounded contexts crosswalk onto OP-01 capabilities (**Status: Accepted** 2026-12-10; closes FND-001 engineering row) |
| [0108](0108-fnd-002-versioned-cross-product-contracts.md) | FND-002 semver cross-product JSON Schema catalog (**Status: Accepted** 2026-12-10; closes FND-002 engineering row) |
| [0109](0109-fnd-003-extension-plugin-sdk-manifest.md) | FND-003 disabled-only extension manifest schema (**Status: Accepted** 2026-12-10) |
| [0110](0110-fnd-004-experimental-capability-isolation.md) | FND-004 inert ExperimentalCapabilityGate + static guards (**Status: Accepted** 2026-12-10) |
| [0111](0111-fnd-005-canonical-security-evidence.md) | FND-005 canonical evidence schema + reference verifier modules (**Status: Accepted** 2026-12-10) |
| [0112](0112-fnd-006-finding-identity-correlation.md) | FND-006 additive finding correlation record (**Status: Accepted** 2026-12-10) |
| [0113](0113-fnd-007-remediation-proposal.md) | FND-007 typed remediation proposal schema (**Status: Accepted** 2026-12-10) |
| [0114](0114-fnd-008-verification-outcome.md) | FND-008 verification outcome schema (**Status: Accepted** 2026-12-10) |
| [0115](0115-fnd-009-audit-trace-correlation.md) | FND-009 defense-trace correlation schema (**Status: Accepted** 2026-12-10) |
| [0116](0116-fnd-010-authorization-decision-envelope.md) | FND-010 authorization decision envelope (**Status: Accepted** 2026-12-10) |
| [0117](0117-fnd-011-readonly-architecture-snapshot.md) | FND-011 read-only snapshot exchange (**Status: Accepted** 2026-12-10) |
| [0118](0118-fnd-012-risk-exposure-semantics.md) | FND-012 risk and exposure description (**Status: Accepted** 2026-12-10) |
| [0119](0119-fnd-013-aspects-measurement-ledger.md) | FND-013 Aspects measurement ledger envelope (**Status: Accepted** 2026-12-10) |
| [0120](0120-fnd-014-safe-dry-run.md) | FND-014 safe dry-run exchange (**Status: Accepted** 2026-12-10) |
| [0121](0121-fnd-015-rollout-rollback.md) | FND-015 rollout and rollback exchange (**Status: Accepted** 2026-12-10) |
| [0122](0122-fnd-016-enterprise-topology-graph-ontology.md) | FND-016 enterprise topology graph ontology exchange (**Status: Accepted** 2026-12-10) |
| [0123](0123-fnd-018-topology-reconciliation.md) | FND-018 declared vs observed topology reconciliation exchange (**Status: Accepted** 2026-12-11) |
| [0124](0124-fnd-019-topology-temporal-history.md) | FND-019 temporal topology change history exchange (**Status: Accepted** 2026-12-11) |
| [0125](0125-fnd-020-attack-path-representation.md) | FND-020 attack path representation exchange (**Status: Accepted** 2026-12-11) |
| [0126](0126-fnd-021-control-policy-knowledge-graph.md) | FND-021 control and policy knowledge graph exchange (**Status: Accepted** 2026-12-11) |
| [0127](0127-fnd-022-data-sensitivity-blast-radius.md) | FND-022 data sensitivity and blast-radius exchange (**Status: Accepted** 2026-12-11) |
| [0128](0128-fnd-023-identity-privilege-trust-graph.md) | FND-023 identity privilege and trust graph exchange (**Status: Accepted** 2026-12-11) |
| [0129](0129-fnd-024-continuous-asset-discovery-schedule.md) | FND-024 continuous asset discovery schedule exchange (**Status: Accepted** 2026-12-11) |
| [0130](0130-fnd-025-threat-intelligence-adapter-contract.md) | FND-025 threat intelligence adapter contract exchange (**Status: Accepted** 2026-12-11) |
| [0131](0131-fnd-026-defensive-hypothesis-falsification.md) | FND-026 defensive hypothesis falsification exchange (**Status: Accepted** 2026-12-11) |
| [0132](0132-fnd-027-remediation-dependency-plan.md) | FND-027 remediation dependency plan exchange (**Status: Accepted** 2026-12-11) |
| [0133](0133-fnd-028-remediation-template-policy-pack.md) | FND-028 remediation template policy pack exchange (**Status: Accepted** 2026-12-11) |
| [0134](0134-fnd-029-sandboxed-remediation-executor.md) | FND-029 sandboxed remediation executor exchange (**Status: Accepted** 2026-12-11) |
| [0135](0135-fnd-030-autonomous-controller-state-machine.md) | FND-030 autonomous controller state machine exchange (**Status: Accepted** 2026-12-11) |
| [0136](0136-fnd-031-human-in-the-loop-approval-console.md) | FND-031 human-in-the-loop approval console exchange (**Status: Accepted** 2026-12-11) |
| [0137](0137-fnd-032-policy-as-code-autonomy-tiers.md) | FND-032 policy-as-code autonomy tiers exchange (**Status: Accepted** 2026-12-11) |
| [0138](0138-fnd-033-change-conflict-concurrency-manager.md) | FND-033 change conflict and concurrency manager exchange (**Status: Accepted** 2026-12-11) |
| [0139](0139-fnd-034-verification-harness-security-corrections.md) | FND-034 verification harness security corrections exchange (**Status: Accepted** 2026-12-11) |
| [0140](0140-fnd-035-adversarial-evaluation-harness.md) | FND-035 adversarial evaluation harness exchange (**Status: Accepted** 2026-12-11) |
| [0141](0141-fnd-036-defensive-advantage-measurement.md) | FND-036 defensive advantage measurement exchange (**Status: Accepted** 2026-12-11) |
| [0142](0142-fnd-037-risk-reduction-impact-estimator.md) | FND-037 risk reduction impact estimator exchange (**Status: Accepted** 2026-12-11) |
| [0143](0143-fnd-038-false-positive-negative-evaluation.md) | FND-038 false-positive negative evaluation exchange (**Status: Accepted** 2026-12-11) |
| [0144](0144-fnd-039-model-governance-prompt-injection-defenses.md) | FND-039 model governance prompt-injection defenses exchange (**Status: Accepted** 2026-12-11) |
| [0145](0145-fnd-040-multi-model-routing-fallbacks.md) | FND-040 multi-model routing fallbacks exchange (**Status: Accepted** 2026-12-11) |
| [0146](0146-fnd-041-agent-memory-learning-safeguards.md) | FND-041 agent memory learning safeguards exchange (**Status: Accepted** 2026-12-11) |
| [0147](0147-fnd-042-decision-explanation-evidence-citations.md) | FND-042 decision explanation evidence citations exchange (**Status: Accepted** 2026-12-11) |
| [0148](0148-fnd-043-cost-aware-adaptive-analysis.md) | FND-043 cost-aware adaptive analysis exchange (**Status: Accepted** 2026-12-11) |
| [0149](0149-fnd-044-what-if-architecture-simulation.md) | FND-044 what-if architecture simulation exchange (**Status: Accepted** 2026-12-11) |
| [0150](0150-fnd-045-resilience-contingency-analysis.md) | FND-045 resilience and contingency analysis exchange (**Status: Accepted** 2026-12-11) |
| [0151](0151-fnd-046-architecture-alternatives-optimizer.md) | FND-046 architecture alternatives optimizer exchange (**Status: Accepted** 2026-12-11) |
| [0152](0152-fnd-047-multi-tenant-isolation-verification.md) | FND-047 multi-tenant isolation verification exchange (**Status: Accepted** 2026-12-11) |
| [0153](0153-fnd-048-secure-secrets-connector-credentials.md) | FND-048 secure secrets and connector credentials exchange (**Status: Accepted** 2026-12-11) |
| [0154](0154-fnd-049-event-bus-workflow-durability.md) | FND-049 event bus and workflow durability exchange (**Status: Accepted** 2026-12-11) |
| [0155](0155-fnd-050-observability-slo-framework.md) | FND-050 observability and SLO framework exchange (**Status: Accepted** 2026-12-11) |
| [0156](0156-fnd-051-disaster-recovery-kill-switch.md) | FND-051 disaster recovery and kill switch exchange (**Status: Accepted** 2026-12-11) |
| [0157](0157-fnd-052-data-residency-privacy-governance.md) | FND-052 data residency and privacy governance exchange (**Status: Accepted** 2026-12-11) |
| [0158](0158-fnd-053-customer-onboarding-connector-permissions.md) | FND-053 customer onboarding and connector permissions exchange (**Status: Accepted** 2026-12-11) |
| [0159](0159-fnd-054-free-tier-assessment-isolation-quotas.md) | FND-054 free-tier assessment isolation and quotas exchange (**Status: Accepted** 2026-12-11) |
| [0160](0160-fnd-055-subscription-entitlements-packaging.md) | FND-055 subscription entitlements and packaging exchange (**Status: Accepted** 2026-12-11) |
| [0161](0161-fnd-056-customer-roi-operational-savings-metrics.md) | FND-056 customer ROI and operational savings metrics exchange (**Status: Accepted** 2026-12-11) |
| [0162](0162-fnd-057-open-core-licensing-decision.md) | FND-057 open-core versus proprietary licensing decision exchange (**Status: Accepted** 2026-12-11) |
| [0163](0163-fnd-058-supply-chain-signed-artifacts.md) | FND-058 supply-chain security and signed artifacts exchange (**Status: Accepted** 2026-12-11) |
| [0164](0164-fnd-059-independent-benchmark-reproducibility-kit.md) | FND-059 independent benchmark and reproducibility kit exchange (**Status: Accepted** 2026-12-11) |
| [0165](0165-fnd-060-architectural-decision-records-succession.md) | FND-060 architectural decision records and succession exchange (**Status: Accepted** 2026-12-11) |
| [0113 TB-2401](0113-tb2401-physical-catalog-split-authorized.md) | TB-2401 phase 2 — physical catalog split owner authorization (**Status: Accepted** 2026-12-10) |
| [**Template (strict sections)**](template.md) | **MUST** include Trade-offs, Constraints, and Expected |
| [**Template (full skeleton)**](adr-template-full.md) | Longer skeleton for new numbered ADRs *(not an ADR)* |

**When to add an ADR:** Cross-cutting choice affecting security, data, or ops; multiple valid alternatives; cost of reversal is high.

**Numbering rule:** Next ADR gets the next sequential number. Never reuse a number; never share a number between two files.
