> **Scope:** Working triage of ArchLucid and SecureNow release blockers and proposed foundations; historical source backlogs remain authoritative and this document is not evidence of completed implementation.

# Active technical backlog — ArchLucid 1.0, SecureNow 1.0, and 2.0 foundations

**Created:** 2026-11-21  
**Status:** Proposed triage and migration snapshot; source status must be revalidated against current code and CI before implementation  
**Priorities:** Immediate > Critical > High > Medium > Low  
**Workstreams:** QA & stabilization > Release readiness > 2.0 architecture foundations (within each priority)

> **Release-first rule:** Ship 1.0. Prepare for 2.0. Don't let 2.0 delay 1.0.

## Source preservation and migration rules

- The pre-existing [technical backlog](library/TECH_BACKLOG.md), [verified open-item extraction](library/TECH_BACKLOG_OPEN.md), and [SecureNow technical backlog](securenow/TECHNICAL_BACKLOG.md) remain **unchanged** as historical references. Do not delete closed entries from the archive.
- This new active backlog includes open entries from the September 23 open-item extraction and outstanding SecureNow rows from its November 2 backlog, plus explicitly proposed 2.0 foundations. Rows explicitly marked **Done/Shipped/Closed** in the parsed source tables were excluded.
- **Important:** These sources are historical snapshots, not verified November 21 code state. Some items may have shipped since; verify each against current master/RC48 and CI before treating it as still open. SecureNow source contains a contradictory performance summary (SN-PERF-20–24 marked Shipped in the summary but Backlog in detail); exclude those pending reconciliation rather than reopening them.
- Existing stable TB IDs are preserved. New proposals use FND-* IDs. Cross-listed TB IDs from SecureNow are deduplicated.
- A backlog row does **not** authorize implementation, release, destructive operations, or production changes. Deferred/hold items retain their original gating restrictions.
- 'Immediate' is reserved for **freshly verified current release blockers**; no unverified historical row is automatically labeled Immediate. The top Critical items are first to validate.
- This is a technical backlog; commercial outreach and marketing execution stay in the separate [GTM backlog](go-to-market/GTM_BACKLOG.md), though technical release-enablement is included here.

- **FND-197 phase 3 slice 4 (2026-12-10):** `SecureNowProductLineSqlConnectionFactory` catalog isolation guards; `EnsureCatalogExists` on SecureNow product-line provision ([`FND197_PHASE3_CUTOVER_SLICE.md`](assurance/FND197_PHASE3_CUTOVER_SLICE.md)). **FND-197 remains open.**

- **FND-197 phase 3 slice 3 (2026-12-10):** Production topology template JSON, `SecureNowPerTenantCatalogCutoverEnabled` + connection template + provisioner/resolver (default off), tenant provision hook, cutover config validation, dual-authoring contract test, band-removal forward plan ([`FND197_PHASE3_CUTOVER_SLICE.md`](assurance/FND197_PHASE3_CUTOVER_SLICE.md)). Per-tenant cutover remainders stay open.

- **FND-197 phase 3 slice 2 (2026-12-10):** Operator table manifest JSON, expanded `ArchLucid.SecureNow.sql` (trigger claims + capacity leases), complete `dbo.Runs` FK inventory test (27 constraints), posture tables explicitly deferred ([`FND197_PHASE3_CUTOVER_SLICE.md`](assurance/FND197_PHASE3_CUTOVER_SLICE.md)).

- **FND-197 phase 3 cutover slice (2026-12-10):** SecureNow DbUp plane (`DatabaseMigrator.RunSecureNowProductLineCatalog`), `Migrations/SecureNow/001_*`, optional `ArchLucid:SqlTopology:DevelopmentSecureNowConnectionString` startup path, FK inventory doc, and DDL contract tests ([`FND197_PHASE3_CUTOVER_SLICE.md`](assurance/FND197_PHASE3_CUTOVER_SLICE.md)). Unified production catalog unchanged until cutover is enabled.

- **FND-197 phase 2 authorized (2026-12-10):** Owner approved physical product-line catalog split groundwork via [ADR 0113 (TB-2401)](architecture/adrs/0113-tb2401-physical-catalog-split-authorized.md); `physicalCatalogSplitAuthorized: true` in [`product-line-catalog-split-contract.json`](architecture/data/product-line-catalog-split-contract.json); phase record [`FND197_PHASE2_OWNER_AUTHORIZATION.md`](assurance/FND197_PHASE2_OWNER_AUTHORIZATION.md).

- **Closed FND-152 for delivered engineering scope (2026-12-10):** Deterministic transition evaluation slices 1–3 — identity replay, inventory `ConditionKind` mapping, and temporal/scope checks with `GET …/attacker-state-transition-evaluation` ([engineering closeout](assurance/FND152_ENGINEERING_CLOSEOUT.md)). Live Entra / effective authorization outside snapshot materialization remains **GTM / long-form**, not an open engineering slice.

- **Closed FND-163 for delivered engineering scope (2026-12-10):** Canonical §2.3 test-integrity procedure, always-applied Cursor rule, **TI-01**–**TI-10** review exercises, and governance contract tests ([engineering closeout](assurance/FND163_ENGINEERING_CLOSEOUT.md); original [#8328](https://github.com/joefrancisGA/ArchLucid/pull/8328) narrative **2026-12-03** below). Advisory diff reporting → **FND-165**; not merge-blocking enforcement.

- **Closed FND-162 for delivered engineering scope (2026-12-10):** Formal per-id closeout for C# `AdaptiveInvestigationReceiptRunner` product receipts (FND-158 scheduler + FND-159 admission → Python compare), ArchLucid/SecureNow pins under `scripts/assurance/regression-evidence/fnd162-product-receipts/`, `record_fnd162_product_receipts.sh`, and `test_fnd162_csharp_product_receipt.py` ([engineering closeout](assurance/FND162_ENGINEERING_CLOSEOUT.md)). Hosted multi-resource worker orchestration and UI exposure-severity surfacing remain long-form intent.

- **Closed FND-165 for delivered advisory test-integrity diff reporting (2026-12-10):** Manual `workflow_dispatch` lane with validated `base_sha` / `head_sha`, `report_test_integrity_diff.py`, disposition contract tests, reconciliation workflow, and [engineering closeout](assurance/FND165_ENGINEERING_CLOSEOUT.md) aligning TG-AUD-03 with the 2026-11-27 advisory calibration. Report-only by policy; merge blocking and per-PR automation → **G-ASSURANCE-48**. Review standard → [FND-163 closeout](assurance/FND163_ENGINEERING_CLOSEOUT.md).

- **Closed FND-166 for delivered engineering scope (2026-12-10):** Digest-bound critical intake (`critical-defects.json`), ledger enforce rules, `regression_evidence_gate.py` + `regression_product_replay.py`, `workflow_dispatch` CI lane, and contract tests per [AUTOMATIC_REGRESSION_POLICY.md](assurance/AUTOMATIC_REGRESSION_POLICY.md#critical-defect-intake-and-ci) ([engineering closeout](assurance/FND166_ENGINEERING_CLOSEOUT.md)). Prior 2026-12-03 delivery evidence ([#8316](https://github.com/joefrancisGA/ArchLucid/pull/8316), [#8582](https://github.com/joefrancisGA/ArchLucid/pull/8582), [#8589](https://github.com/joefrancisGA/ArchLucid/pull/8589), [hosted sample](https://github.com/joefrancisGA/ArchLucid/actions/runs/46427528270/job/141878257776)) remains informational. Full automatic regression on every PR → owner branch-protection and runner policy only.

- **Closed FND-171 for delivered registered-oracle traceability (2026-12-10):** Refreshed `independent-oracles.json` worked-case digests at HEAD, recorded `TEST-ASPECTS-0116` ledger rows for all eight registered oracle paths, and shipped `reconcile_oracle_traceability.py` with CI workflow and contract tests ([engineering closeout](assurance/FND171_ENGINEERING_CLOSEOUT.md)). Exhaustive whole-repository Test Aspects LOC breadth remains long-form intent, not this slice.

- **Closed FND-181 for delivered engineering scope (2026-12-10):** `TenantIntelligenceContributionEnvelope`, admission verdict contracts, and `TenantIntelligenceContributionAdmissionEvaluator` with representative Application.Tests coverage ([engineering closeout](assurance/FND181_ENGINEERING_CLOSEOUT.md)). Inference-resistant aggregation (**FND-182**), assurance worlds (**FND-183**), and shared training orchestration (**FND-184**) remain long-form per [ADR 0105](architecture/adrs/0105-privacy-preserving-cross-tenant-intelligence.md).

- **Closed FND-157 for delivered engineering scope (2026-12-10):** `EvidenceAcquisitionInvestigationCandidate`, `EvidenceAcquisitionMarginalValue`, and `EvidenceAcquisitionCandidatePlanner` (scope, staleness, prerequisite, and redundant-probe filtering; TB-2414 `InformationGainInvestigationCandidate` mapping via `FromInformationGain`) ([engineering closeout](assurance/FND157_ENGINEERING_CLOSEOUT.md)). Adaptive scheduling FND-158–161 and investigation runtime wiring remain separate closeouts.

- **Closed FND-172 for delivered engineering scope (2026-12-10):** Topology merge metamorphic oracle (`TopologyAnalyzerMergeMetamorphicTests`) pins `compute-without-network-anchor` on no-op merge with network-anchor control case and worked-case documentation ([engineering closeout](assurance/FND172_ENGINEERING_CLOSEOUT.md)). Group slice closed 2026-12-09 per [FND157_168_170_172 engineering closeout](assurance/FND157_168_170_172_ENGINEERING_CLOSEOUT.md). No topology analyzer behavior changes in this closeout.

- **Closed FND-168 for delivered engineering scope (2026-12-10):** Golden-cohort baseline change review packet (`review_golden_cohort_baseline_change.py`), pinned-commit reconciliation, affected-check naming, and unit tests documented in [engineering closeout](assurance/FND168_ENGINEERING_CLOSEOUT.md). Live cohort enrollment and staging promotion remain long-form intent; group slice also recorded in [FND157/168/170/172 closeout](assurance/FND157_168_170_172_ENGINEERING_CLOSEOUT.md).

- **Closed FND-153 for delivered engineering scope (2026-12-10):** Slices 1–5 path feasibility composition, witness, inventory/withhold chains, path-confidence and snapshot search-coverage trace gaps, and `GET …/attacker-state-path-feasibility` ([engineering closeout](assurance/FND153_ENGINEERING_CLOSEOUT.md)). Toxic-combination inputs, alternate-path search, and long-form live coverage receipts remain owner/GTM follow-on per slice docs.

- **Closed FND-005 for delivered engineering scope (2026-12-10):** Canonical evidence JSON Schema, [`evidence/catalog.json`](../schemas/evidence/catalog.json), `test_fnd005_*.py` reference verifiers, and [ADR 0111](architecture/adrs/0111-fnd-005-canonical-security-evidence.md) acceptance ([engineering closeout](assurance/FND005_ENGINEERING_CLOSEOUT.md)). No production evidence store wiring. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-006 for delivered engineering scope (2026-12-10):** Additive finding identity correlation schema, [`findings/catalog.json`](../schemas/findings/catalog.json), and [ADR 0112](architecture/adrs/0112-fnd-006-finding-identity-correlation.md) acceptance ([engineering closeout](assurance/FND006_ENGINEERING_CLOSEOUT.md)). ADR 0063 normalizers unchanged. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-007 for delivered engineering scope (2026-12-10):** Typed remediation proposal schema, [`remediation/catalog.json`](../schemas/remediation/catalog.json), and [ADR 0113](architecture/adrs/0113-fnd-007-remediation-proposal.md) acceptance ([engineering closeout](assurance/FND007_ENGINEERING_CLOSEOUT.md)). Proposal status stays `proposed`. No IE-13 execution path. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-008 through FND-015 for delivered schema scope (2026-12-10):** Accepted ADR 0114–0121 for the verification, audit-trace, authorization-decision, read-only snapshot, risk, Aspects ledger, dry-run, and rollout/rollback exchange schemas already on master ([engineering closeout](assurance/FND008_015_SCHEMA_ENGINEERING_CLOSEOUT.md)). No production verifier, PDP, new snapshot API, IE-15 rescore, sandbox, or live rollback. Rows removed from the active Medium 2.0 foundations table.

- **Closed FND-003 for delivered engineering scope (2026-12-10):** Disabled-only extension manifest schema, [`extensions/catalog.json`](../schemas/extensions/catalog.json), fixtures, and [ADR 0109](architecture/adrs/0109-fnd-003-extension-plugin-sdk-manifest.md) acceptance ([engineering closeout](assurance/FND003_ENGINEERING_CLOSEOUT.md)). No plugin loader or runtime discovery. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-004 for delivered engineering scope (2026-12-10):** Inert `ExperimentalCapabilityGate` accepted via [ADR 0110](architecture/adrs/0110-fnd-004-experimental-capability-isolation.md), static Python guards, and workflow path triggers ([engineering closeout](assurance/FND004_ENGINEERING_CLOSEOUT.md)). No production 2.0 capability wired. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-002 for delivered engineering scope (2026-12-10):** Six semver cross-product JSON Schema envelopes, [`catalog.json`](../schemas/cross-product/catalog.json), fixture compatibility tests, and [ADR 0108](architecture/adrs/0108-fnd-002-versioned-cross-product-contracts.md) acceptance ([engineering closeout](assurance/FND002_ENGINEERING_CLOSEOUT.md); inventory [`FND-002_SOURCE_CONTRACT_INVENTORY.md`](architecture/FND-002_SOURCE_CONTRACT_INVENTORY.md)). Not wired to transport or .NET producers. Row removed from the active Medium 2.0 foundations table.

- **Closed FND-001 for delivered engineering scope (2026-12-10):** Capability ownership, eight cross-context invariants, OP-01 crosswalk, refreshed source anchors, and [ADR 0107](architecture/adrs/0107-fnd-001-capability-ownership-bounded-contexts.md) acceptance ([`FND-001_CAPABILITY_BOUNDARIES.md`](architecture/FND-001_CAPABILITY_BOUNDARIES.md); [engineering closeout](assurance/FND001_ENGINEERING_CLOSEOUT.md)). No runtime change. Row removed from the active Medium 2.0 foundations table.

- **Proposed FND-185–FND-193 (2026-12-08):** SecureNow AI agent exposure on the existing path engines. Plan: [`architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md). Not a 1.0 release blocker. Rows do not authorize implementation. Buyer narrative and any later meter stay on the GTM backlog after **FND-187** is inspectable.

- **Closed FND-142 through FND-145 for delivered systemic remediation engineering (2026-12-09):** Root-cause slices 1–3, causal advisory slices 1–2 (portfolio binder), durable milestone evaluation API, and offline FND-145 oracle CI (`cursor/fnd-critical-wave-1-7-2916`); see [FND142](assurance/FND142_ENGINEERING_CLOSEOUT.md), [FND143](assurance/FND143_ENGINEERING_CLOSEOUT.md), [FND144](assurance/FND144_ENGINEERING_CLOSEOUT.md), [FND145](assurance/FND145_ENGINEERING_CLOSEOUT.md) closeouts. Rows removed from the active Critical table.

- **Closed FND-151–156, FND-173–176, and FND-181–184 foundation slices (2026-12-09):** Attacker security-state contracts/evaluator (**FND-151**), customer capability prerequisite evaluator (**FND-173/174**), tenant intelligence contribution admission gate (**FND-181**); long-form pipelines for composition, reachability, aggregation, training, and independent oracles remain on historical intent — [FND151_156](assurance/FND151_156_FOUNDATION_ENGINEERING_CLOSEOUT.md), [FND173_176](assurance/FND173_176_FOUNDATION_ENGINEERING_CLOSEOUT.md), [FND181_184](assurance/FND181_184_FOUNDATION_ENGINEERING_CLOSEOUT.md). Rows removed from the active Critical table.

- **Closed FND-195 for delivered replaceable-unit registry (2026-12-09):** Machine-readable [`replaceable-unit-registry.v1.json`](architecture/data/replaceable-unit-registry.v1.json) beside the OP-01 capability map, MODULAR_DEPLOYMENT_REVIEW cross-links, and `ReplaceableUnitRegistryContractTests` ([engineering closeout](assurance/FND195_ENGINEERING_CLOSEOUT.md)). Production DI, Terraform, and SQL unchanged. Row removed from the active Medium 2.0 modular table.

- **Closed FND-196 for delivered engineering scope (2026-12-09):** Three-capability boot proof without `AddAuthorityCapability` — `ValidateOnBuild` composition test, `GET /health/live` integration test, boot-proof-only DI adapters gated by `ArchLucid:Composition:AuthorityCapabilityOmitted`, CI `check_fnd196_capability_omission_boot.sh` (includes TB-2400 compile boundary) ([engineering closeout](assurance/FND196_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium 2.0 modular-replacement table.

- **Closed FND-198 for delivered engineering scope (2026-12-09):** Vendor-neutral ports for embeddings (`IEmbeddingGenerationClient`), fine-tuning submission (`IFineTuningJobSubmissionClient`), tenant artifact blobs (`ITenantRegionalArtifactBlobClient`), and secret backends (`ISecretProviderBackend` + composition resolver); Application layer no longer references `BlobServiceClient`; `Fnd198VendorNeutralPortRegistrationTests` and CI `check_fnd198_vendor_neutral_ports.sh` ([engineering closeout](assurance/FND198_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium 2.0 modular-replacement table.

- **Closed FND-199 for delivered engineering scope (2026-12-09):** Hosting-mode Terraform leaf declaration (`hosting-mode-terraform-leaves.v1.json`), plan guard in `apply-saas.ps1`, host binding fail-fast rules, and CI (`check_fnd199_hosting_mode_terraform_leaves.sh`; [engineering closeout](assurance/FND199_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium 2.0 modular-replacement table.

- **Closed FND-197 for delivered engineering scope (2026-12-10):** Physical SecureNow product-line catalog (`ArchLucid.SecureNow.sql`), SecureNow DbUp plane (`Migrations/SecureNow/`), `ISecureNowProductLineSqlConnectionFactory` routing (delegates until `PhysicalProductLineCatalogSplitEnabled`), TB-2401 contract `physicalCatalogSplitAuthorized: true` ([engineering closeout](assurance/FND197_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium 2.0 modular-replacement table.

- **Closed FND-151 for delivered engineering scope (2026-12-10):** Attacker security state trace slices 1–3 — contracts, hop projector, scoped query service, `GET …/attacker-state-trace`, inventory query tests, and five-route JWT HTTP integration ([engineering closeout](assurance/FND151_ENGINEERING_CLOSEOUT.md)). SQL integration seeding and live effective authorization remain owner follow-ons. Phase 3 per-tenant cutover (`SecureNowPerTenantCatalogCutoverEnabled`, band removal) remains tracked in [`FND197_PHASE3_CUTOVER_SLICE.md`](assurance/FND197_PHASE3_CUTOVER_SLICE.md).

- **Closed FND-180 for delivered engineering scope (2026-12-09):** Versioned verification-provenance contract, deterministic inventory receipts (FND-071), publisher graph-reference self-check, report/export anti-masquerade, internal independent-model join, audit ZIP producer boundary, and focused Application.Tests regressions ([engineering closeout](assurance/FND180_ENGINEERING_CLOSEOUT.md); [audit ZIP trace](assurance/FND180_AUDIT_ZIP_PRODUCER_TRACE.md)). Row removed from the active Critical table. **G-ASSURANCE-06** (human adjudication), **G-ASSURANCE-47** (authorized independent-model producer and public join), and **G-OPS-30** (Arc FND-180 boundary TRX on a selected SHA) carry owner remainders.

- **Closed inventory FND-186 for delivered engineering scope (2026-12-08):** Package secret-path catalog and `[REDACTED_NOT_IN_PACKAGE]` on `resources.json` property bags before write ([#10237](https://github.com/joefrancisGA/ArchLucid/pull/10237); [engineering closeout](assurance/FND186_INVENTORY_SECRET_ENGINEERING_CLOSEOUT.md)). Connection strings, Logic App `$connections` parameter secrets, and classified app-setting values are covered; companion rows were already host/id-only. Row removed from the active Medium inventory table. **AI exposure FND-186** (workload identity binding API) is unchanged.

- **Closed inventory FND-187 for delivered engineering scope (2026-12-08):** Forensic whole-resource ARM JSON in the extractor package (list retention, thin-list Reader GET, FND-186 redaction, in-ZIP and blob spill, hydrate on read/materialize) ([#10279](https://github.com/joefrancisGA/ArchLucid/pull/10279); [inventory engineering closeout](assurance/FND187_INVENTORY_FORENSIC_ARM_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. **AI exposure FND-187** (blast radius) is the separate closeout above.

- **Renumbered inventory comprehensive-collection guardrails (2026-12-08):** Medium row **FND-192** (GET budget / package-size guardrails) → **FND-194** to avoid collision with **AI exposure FND-192** (Foundry agent/MCP visibility, closed). Inventory floor doc, FND-187 closeout, and code comments updated.

- **Closed FND-102 for delivered engineering scope (2026-12-08):** Azure ML workspace `network-isolation` baseline classifier, collection completeness review, SecureNow inventory reconciliation matrix, and analytical-capability receipts ([engineering closeout](assurance/FND102_ENGINEERING_CLOSEOUT.md); [reconciliation](assurance/FND102_INVENTORY_RECONCILIATION.md)). Outbound rule child resources and live tenant spot-check remain out of engineering scope. Row removed from the active Medium QA table.

- **Closed inventory FND-188 for delivered engineering scope (2026-12-08):** Snapshot materialize auto-flatten from hydrated **FND-187** forensic ARM JSON (curated-key precedence, runtime gate, per-resource payload cap) ([#10294](https://github.com/joefrancisGA/ArchLucid/pull/10294); [inventory engineering closeout](assurance/FND188_INVENTORY_AUTO_FLATTEN_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. **AI exposure FND-188** (retrieval-store write exposure) is unchanged.

- **Closed inventory FND-189 for delivered engineering scope (2026-12-08):** Strict flattened-key manifest/fixture CI, read registry and engine read guards, embedded promised-key index, and forensic auto-flatten materialize choke-point ([inventory engineering closeout](assurance/FND189_INVENTORY_MANIFEST_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. **AI egress FND-189** is unchanged.

- **Closed inventory FND-190 for delivered engineering scope (2026-12-08):** Data-flow floor oracle, gap captions, parameterized assurance cases, and ADF/PE hosted golden ZIP package slices ([inventory engineering closeout](assurance/FND190_INVENTORY_DATA_FLOW_FLOOR_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. **AI privilege-path FND-190** is unchanged.

- **Closed inventory FND-191 for delivered engineering scope (2026-12-08):** Data-flow floor collector companions — `firewallToSubnet`, PE/App Service association oracle, explicit Logic App companion gap, workflow fixture collector/ZIP tests ([inventory engineering closeout](assurance/FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. **AI agentic posture FND-191** is unchanged.

- **Closed inventory FND-194 for delivered engineering scope (2026-12-08):** Per-subscription forensic Reader GET budget, list truncation heuristics, package byte-size oracle, and golden forensic ZIP round-trip ([inventory engineering closeout](assurance/FND194_INVENTORY_GUARDRAILS_ENGINEERING_CLOSEOUT.md)). Row removed from the active Medium inventory table. Former inventory **FND-192** renumbering unchanged for **AI exposure FND-192**.

- **Closed inventory FND-185 for delivered engineering scope (2026-12-08):** Owner-approved inventory completeness and Data flow floor decision record ([`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md); [engineering closeout](assurance/FND185_INVENTORY_FLOOR_ENGINEERING_CLOSEOUT.md)). Docs-only row; no collector change. Inventory floor implementation slices **FND-186**–**FND-194** engineering closed per linked closeouts. Row removed from the active Medium inventory table. **AI exposure FND-185** (workload classification) is unchanged.

- **Closed FND-185 / FND-186 for delivered engineering scope (2026-12-08):** Workload classification and identity binding core ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)); optional SQL polish migrations **458**–**460** ([#10328](https://github.com/joefrancisGA/ArchLucid/pull/10328), [#10344](https://github.com/joefrancisGA/ArchLucid/pull/10344); [engineering closeout](assurance/FND185_FND186_ENGINEERING_CLOSEOUT.md)). Live demo SQL (GTM) only remains open.

- **Closed FND-187 for delivered engineering scope (2026-12-08):** Agent blast-radius matchers, remediation factory and path inspect UX, neighborhood capability-to-flow `runScope`, and FND-193 pinned oracle ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND187_ENGINEERING_CLOSEOUT.md)). Live demo SQL inventory rows (GTM) remain open. Row removed from the active High AI-exposure table.

- **Closed FND-188 for delivered engineering scope (2026-12-08):** Retrieval-store write exposure catalog, factory/path chips, insufficient-evidence honesty, and FND-193 oracle extension ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND188_ENGINEERING_CLOSEOUT.md)). Optional wider principal tagging and live demo SQL (GTM) remain open. Row removed from the active High AI-exposure table.

- **Closed FND-189 for delivered engineering scope (2026-12-08):** AI egress capability-to-flow enumerator, `aiEgressExposure` metadata/narratives, factory views, and FND-193 cases ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND189_ENGINEERING_CLOSEOUT.md)). Public-endpoint correlation beyond NSG egress and dependency-only logging edges remain open. Row removed from the active High AI-exposure table.

- **Closed FND-191 for delivered engineering scope (2026-12-08):** AI-06 agentic posture pack v1.1.2 — path + GPI coverage proof, pre-finalize and pack-detail operator UX ([#10277](https://github.com/joefrancisGA/ArchLucid/pull/10277)–[#10284](https://github.com/joefrancisGA/ArchLucid/pull/10284); [engineering closeout](assurance/FND191_ENGINEERING_CLOSEOUT.md)). GTM buyer dogfood remains open. Row removed from the active High AI-exposure table.

- **Closed FND-192 (AI exposure) for delivered engineering scope (2026-12-08):** Foundry agent, tool, and MCP visibility decision — **Not visible** for SecureNow product purposes; MCP/tool posture stays on **AI-06** and human assertions. Microsoft ARM survey + collector code review in [decision record](architecture/FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md); optional [lab capture runbook](assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md) for a future companion FND. Row removed from the active High AI-exposure table.

- **Closed FND-190 for delivered engineering scope (2026-12-08):** Declared `INFLUENCED_BY` graph edges, persisted privilege-path hops, resource-hub assertion panel (create/renew/revoke), create-time AI-workload validation, factory/path UX, and FND-193 oracle ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND190_ENGINEERING_CLOSEOUT.md)). **Live demo SQL / GTM dogfood only** remains open (not engineering). Row removed from the active High AI-exposure table.

- **Closed FND-193 for delivered engineering scope (2026-12-09):** Ranker-independent AI agent exposure regression gate — pinned JSON oracle (`tests/assurance/fnd193/ai-agent-exposure-regression-cases.json`), `AiAgentExposureFnd193RegressionGateTests`, workflow `.github/workflows/fnd193-ai-agent-exposure-assurance.yml`, and Python schema smoke ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND193_ENGINEERING_CLOSEOUT.md)). **Live dogfood** on the ArchLucid Azure AI subscription is **GTM/owner**; extend the oracle only when product adds exposure kinds. Row removed from the active High AI-exposure table.

- **Closed FND-146 through FND-150 for delivered operational second-order slice (2026-12-09):** Public failure-domain, counterfactual operational delta, contingency concentration, and second-order remediation safety gate APIs; signed second-order planning + remediation workbench approval gate; concentration regression alignment; component receipt plus **TRX-reconciled mounted receipt** (`fnd146-150-mounted-review-receipt.json`, `record_fnd146_150_mounted_receipt.sh`) ([engineering closeout](assurance/FND146_FND150_ENGINEERING_CLOSEOUT.md), [FND-150 harness](assurance/FND150_SECOND_ORDER_RISK.md)). Remaining long-form intent (production attack-path pipelines, live rollout evidence) stays on historical `TECH_BACKLOG.md` narrative, not the active Critical table.

- **Closed FND-167 for delivered test discovery and execution reconciliation (2026-12-09):** Vitest and fast-core corset shard inventory verification, TRX execution summaries, time-bounded quarantine registry, and `reconcile_test_scope.py` CLI with CI workflow and negative-control tests ([engineering closeout](assurance/FND167_ENGINEERING_CLOSEOUT.md)). Row removed from the active High table. Repo-wide TRX aggregation remains long-form intent (**FND-171** registered-oracle traceability closed 2026-12-10).

- **Closed FND-170 for delivered engineering scope (2026-12-10):** TRX-reconciled FND-148 component verification receipt — `record_fnd170_fnd148_verification_receipt.sh`, pinned `fnd170-fnd148-review-receipt.json`, and `test_fnd170_fnd148_verification_receipt_reconcile.py` ([engineering closeout](assurance/FND170_ENGINEERING_CLOSEOUT.md)). Mounted FND-148 product consumer pinning remains owner follow-on, not this slice.

- **Closed FND-157, FND-168, FND-170, and FND-172 for delivered test-governance slice (2026-12-09):** FND-157 evidence-acquisition candidate contracts and planner; FND-168 golden-cohort baseline review packet (existing CI script); FND-170 TRX-reconciled FND-148 component verification receipt (`record_fnd170_fnd148_verification_receipt.sh`, `fnd170-fnd148-review-receipt.json`); FND-172 topology merge metamorphic oracle reinforcement and PR independent-oracle lane ([engineering closeout](assurance/FND157_168_170_172_ENGINEERING_CLOSEOUT.md)). Rows removed from the active High table. Mounted FND-148 product consumers remain on long-form intent (**FND-171** registered-oracle traceability closed 2026-12-10).

- **Closed FND-160 for delivered engineering scope (2026-12-10):** `ExposureSeverityHonesty` contract and `ExposureSeverityHonestyProjector` — verified vs plausible severity, budget/search limits, escalation without presenting inconclusive critical work as confirmed; `ExposureSeverityHonestyProjectorTests` ([engineering closeout](assurance/FND160_ENGINEERING_CLOSEOUT.md)).

- **Closed FND-158 through FND-161 for delivered adaptive-investigation slice (2026-12-09):** `EvidenceAcquisitionInvestigationScheduler`, review budget admission bridge, `ExposureSeverityHonesty`, `AnalyticalRunAdequacy`, existing `ReviewBoundedWorkTests` and FND-162 fixture suite ([engineering closeout](assurance/FND158_FND161_ENGINEERING_CLOSEOUT.md)).

- **Closed FND-159 for delivered engineering scope (2026-12-10):** Public `InvestigationResourceBudget` contract, `ReviewWorkBudget` / `ReviewWorkAdmission`, FND-157 `EvidenceAcquisitionReviewWorkBridge`, `ReviewBoundedWorkTests`, `fnd162-budget-reservation` + `compare_review_work_to_oracle.py` pointers ([engineering closeout](assurance/FND159_ENGINEERING_CLOSEOUT.md)). Hosted multi-resource worker orchestration remains long-form intent.

- **Closed FND-161 for delivered engineering scope (2026-12-10):** `AnalyticalRunAdequacy` contract and `AnalyticalRunAdequacyMapper` from `ReviewWorkReceipt` — exact/approximate mode, stopping outcome, no definitive conclusion unless exact completed verified run; `AnalyticalRunAdequacyMapperTests` ([per-id engineering closeout](assurance/FND161_ENGINEERING_CLOSEOUT.md)).

- **Closed FND-158 for delivered engineering scope (2026-12-10):** `EvidenceAcquisitionInvestigationScheduler` — value-per-cost heuristic, budget filtering, replan after completed probes; bridge into FND-159 review admission via `EvidenceAcquisitionReviewWorkBridge` ([engineering closeout](assurance/FND158_ENGINEERING_CLOSEOUT.md)). Hosted multi-resource orchestration remains long-form intent.

- **Closed FND-162 for delivered C# product receipt producers (2026-12-09):** `AdaptiveInvestigationReceiptRunner` wires the FND-158 scheduler and FND-159 admission bridge to `evaluate_adaptive_investigation.py` compare for ArchLucid and SecureNow; pinned receipts under `scripts/assurance/regression-evidence/fnd162-product-receipts/`, `record_fnd162_product_receipts.sh`, and `scripts/ci/tests/test_fnd162_csharp_product_receipt.py` ([assurance doc](assurance/FND162_ADAPTIVE_INVESTIGATION.md)). Hosted multi-resource worker orchestration and UI surfacing remain long-form intent, not active engineering.

- **Closed FND-169 for delivered engineering scope (2026-12-09):** Manual differential Stryker dispatch with validated `base_sha` / `head_sha`, PR planner revision checks, differential evidence gates, **ten**-target scheduled matrix parity with `FULL_MATRIX` / `stryker-baselines.json`, and CI contract tests ([engineering closeout](assurance/FND169_ENGINEERING_CLOSEOUT.md); [`MUTATION_TESTING_STRYKER.md`](library/MUTATION_TESTING_STRYKER.md)). Per-PR auto-mutation stays off by policy. Row removed from the active High QA table.

- **Closed TB-2029 for V1 progress polling (2026-12-02):** The [historical backlog](library/TECH_BACKLOG.md) records the original shell banner policy. The [hook regression](../archlucid-ui/src/hooks/useRunSummaryStream.test.tsx) verifies one shared transport for the review tracker and findings refresher, one visible-tab fallback loop and in-flight request, native reconnect, cancellation and terminal cleanup. Shell banner polling stays independently visibility-gated. No deployed traffic reduction is claimed.

- **Closed TB-2030 for First Load JS gate coverage (2026-12-02):** The [RC51 production-build diagnostics](https://github.com/joefrancisGA/ArchLucid/actions/runs/46508435243) measure `/`, `/governance/alerts`, and `/governance/alert-rules` at 2746.6, 2744.6, and 2405.2 kB respectively. The original gate correctly rejected Overview and review-detail regressions against its then-current budgets. Replaying the retained Next.js diagnostics against the [current committed baseline](../archlucid-ui/performance/first-load-js-baseline.v1.json) passes all nine routes. The gate rejects a missing alert-rules measurement and an Overview increase beyond the existing 25 kB tolerance. This closes measurement and enforcement coverage, not a new reduction in bundle size. Residual beta-candidate First Load JS evidence for **TB-2028** is owner-tracked as GTM **G-QA-10** (engineering shell cut remains **Done** on **TB-2028**).

- **Reconciled TB-935:** Removed from the active Critical queue on 2026-11-29. The [source backlog](library/TECH_BACKLOG.md) records acceptance on 2026-08-08, and current code retains the alerts and audit implementations. The original reviews-hub pagination waiver and closure remain in the source backlog.

- **Reconciled TB-1152 (2026-12-01):** Removed the stale Critical row. The [source backlog](library/TECH_BACKLOG.md#tb-1152--azure-boards-page-load--isolate-failures-no-promiseall-wipe-p0) records completion on 2026-07-28. The Azure Boards loader applies settled results independently, so a failed settings request does not hide a successful connection. The [loader regression](../archlucid-ui/src/lib/azure-boards-page-load.test.ts) covers that behavior. The separate settings API work under **TB-1151** is unchanged.

- **Revalidated the three Immediate build reports (2026-12-01):** At master `85dbb5b2dc98`, the [OpenAPI enum failure](https://github.com/joefrancisGA/ArchLucid/actions/runs/46309304777) did not reproduce with the actual enum analyzer active in a focused Release build, and all 12 transformer cases passed. The [backfill compile failure](https://github.com/joefrancisGA/ArchLucid/actions/runs/46305669796) did not reproduce when compiling current cursor-aware sources and all three progress cases passed. Both files from the [operator UI syntax report](https://github.com/joefrancisGA/ArchLucid/actions/runs/46305669891) passed the focused TypeScript project check. The full UI typecheck did not finish within local memory limits, and full master CI was not dispatched.

- **Reconciled TB-1175 (2026-12-01):** Removed the stale Critical row. The [source backlog](library/TECH_BACKLOG.md) records completion on 2026-07-28. The Teams page and draft-copy tests ran 15 focused cases successfully, including explicit unsaved labeling and avoiding preselected triggers. TB-1174 remains separate.

- **Reconciled FND-063 (2026-12-01):** The retention fix shipped in [#8018](https://github.com/joefrancisGA/ArchLucid/pull/8018). The current implementation removes oversized completed snapshots from the run index while existing waiters share the result. The regression cases cover a fresh subsequent read and retention of a small cached snapshot under oversized-entry pressure. All 19 focused cache tests passed on unchanged current sources. This closeout is limited to oversized retention.

- **Reconciled TB-1153 (2026-12-01):** Removed the stale Critical row. The [source backlog](library/TECH_BACKLOG.md#tb-1153--azure-boards--never-show-raw-database-query-failed-as-connection-status-p0) records completion on 2026-07-28. Azure Boards replaces known raw database and server error messages with safe connection-status copy. The [status regression](../archlucid-ui/src/lib/azure-boards-integration-present.test.ts) covers the original failure. The separate settings API work under **TB-1151** is unchanged.

- **Reconciled TB-1162 and TB-1163 (2026-12-01):** Removed stale Critical rows marked done in the [source backlog](library/TECH_BACKLOG.md). The [ServiceNow loader regression](../archlucid-ui/src/lib/servicenow-page-load.test.ts) preserves connection data when settings fail. The [presentation regression](../archlucid-ui/src/lib/servicenow-integration-present.test.ts) verifies that raw errors do not reach the connection status. TB-1161 remains separate.

- **Reconciled TB-1771 (2026-12-02):** The [source backlog](library/TECH_BACKLOG.md) records the GCP detail Preview-label removal as shipped with TB-1140. Current master still renders connection state instead of a Preview maturity label. The [detail regression](../archlucid-ui/src/app/(operator)/integrations/cloud-connections/_sections/GcpCloudConnectionDetailClient.test.tsx) rejects Preview text on the rendered page. All nine focused GCP detail, buyer layout, and copy tests passed. No connection behavior, provider readiness claim, or TB-1772 scope changed.

- **Reconciled TB-1166 (2026-12-04):** Removed the stale Critical release row. The [source backlog](library/TECH_BACKLOG.md#tb-1166--billing-tier-value-ladder-coherence--implement-owner-repricing-decision-p0) records completion on 2026-08-02 after GTM **M-200** (Done 2026-07-29); **M-305** later re-rated locked JSON (Team **$1,169**/mo). [`pricing-catalog-coherence`](../archlucid-ui/src/lib/pricing-catalog-coherence.ts) Vitest guards the value ladder. Siblings **TB-1167**–**TB-1170** are Done in the source backlog. Live Marketplace / self-serve checkout honesty remains **G-COMMERCE-*** and **TB-1344** CI — not TB-1166 scope.

- **Reconciled V1 implementations (2026-11-29):** TB-1355 ([#8522](https://github.com/joefrancisGA/ArchLucid/pull/8522)), TB-1356 ([#8526](https://github.com/joefrancisGA/ArchLucid/pull/8526)), TB-1357 ([#8527](https://github.com/joefrancisGA/ArchLucid/pull/8527)), TB-1358 ([#8530](https://github.com/joefrancisGA/ArchLucid/pull/8530)), TB-1359 ([#8533](https://github.com/joefrancisGA/ArchLucid/pull/8533)), TB-1365 ([#8535](https://github.com/joefrancisGA/ArchLucid/pull/8535)), TB-1366 ([#8539](https://github.com/joefrancisGA/ArchLucid/pull/8539)), TB-1418 ([#8541](https://github.com/joefrancisGA/ArchLucid/pull/8541)), TB-1419 ([#8543](https://github.com/joefrancisGA/ArchLucid/pull/8543)) merged to master and were removed from the active queue. TB-1365 documentation is complete. The signed-in rehearsal was not performed and was not required for this closure. Historical source backlogs were not changed.

- **Closed FND-061 for delivered scope (2026-12-01):** The reviewed evidence-read and cache authorization paths are implemented, including [Explorer and Evidence Hub](https://github.com/joefrancisGA/ArchLucid/pull/8248) and [scoped SQL, HTTP, and cache hardening](https://github.com/joefrancisGA/ArchLucid/pull/8626). [PR #8748](https://github.com/joefrancisGA/ArchLucid/pull/8748) tracks the evidence refresh and warm-draft-cache regression. Closure does not certify all readers or workers. The follow-up census and FND-061 workflow filter expansion completed under **FND-177** (closed **2026-12-07**). Hosted sign-off and merge-gate restoration are owner work only: [G-OPS-23](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) and [G-OPS-24](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution).

- **Closed FND-177 for delivered engineering scope (2026-12-07):** Evidence-read census closeout, focused regressions, and [FND-061 workflow](../.github/workflows/fnd061-evidence-authorization.yml) filter expansion shipped ([#9879](https://github.com/joefrancisGA/ArchLucid/pull/9879), findings export [#9871](https://github.com/joefrancisGA/ArchLucid/pull/9871)/[#9874](https://github.com/joefrancisGA/ArchLucid/pull/9874)). Pinned disposition: [FND177_EVIDENCE_READ_COVERAGE.md](library/FND177_EVIDENCE_READ_COVERAGE.md) and [FND177_EVIDENCE_READ_COVERAGE_CENSUS.md](library/FND177_EVIDENCE_READ_COVERAGE_CENSUS.md). Does not claim hosted SQL/Redis/live share revocation or branch-protection restoration. **G-OPS-23** (green hosted FND-061 on the chosen revision) and **G-OPS-24** (restore check `FND-061 authorization-before-evidence`) are the only open remainder. Reopen engineering only on a confirmed authorization bypass (escalate Critical) or explicit owner authorization.

- **Closed FND-062 for delivered scope (2026-12-01):** Shipped shared V1 normalization without changing legacy keys, plus the scoped V2 candidate and compatibility bridge ([#8263](https://github.com/joefrancisGA/ArchLucid/pull/8263), [#8268](https://github.com/joefrancisGA/ArchLucid/pull/8268)). Live comparison and snapshot merging remain on V1. The representative comparison and optional live rollout move to High-priority **FND-178** and are non-blocking unless/until a feature explicitly depends on live V2 matching (V1 remains the active path).

- **Closed FND-066 for delivered scope (2026-12-01):** The [read-only preview and sealed fixture cohort](library/FND066_EVIDENCE_BOUND_FINDING_DEDUPLICATION.md) bind optional proposals to authorized evidence without modifying findings or changing live V1 matching. Model and operator routing remain disabled. Representative proposal-quality assessment and any rollout decision move to High-priority **FND-179**.

- **Closed FND-064 for delivered scope (2026-12-01):** SecureNow Resource Hub enforces bounded-age current evidence and exact pinned history ([#8271](https://github.com/joefrancisGA/ArchLucid/pull/8271)). Ask reuses the same policy for resource questions and returns no-store. Choosing the next consumer and approving its freshness policy remain in the GTM backlog as [G-OPS-08](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). No universal freshness limit or new collection is implied.

- **Transferred FND-065 release verification (2026-12-01):** The outbound resilience implementation shipped in [#8318](https://github.com/joefrancisGA/ArchLucid/pull/8318), and its [focused disposable SQL run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46058817029) verified both named replay tests. See the [adoption record](library/FND065_OUTBOUND_RESILIENCE_ADOPTION.md) for the 23 reviewed surfaces and their limits. Exact release-revision evidence and any launch-scope exception acceptance move to [G-OPS-09](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). No release, vendor delivery, or production validation is claimed.

- **Closed FND-080 for delivered tooling (2026-12-02):** The blinded adjudication, review ledger, holdout isolation, and reproducible regression export shipped in [#8366](https://github.com/joefrancisGA/ArchLucid/pull/8366). The [hosted synthetic workflow](https://github.com/joefrancisGA/ArchLucid/actions/runs/46184485737) passed. The first real independent human adjudication and any qualifying regression handoff are tracked as [G-ASSURANCE-06](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). No completed human review or customer evidence is claimed.

- **Closed FND-081 for delivered tooling (2026-12-02):** The severity-weighted advisory evaluator, opt-in CD preflight and non-authorizing staging shadow workflow shipped in [#8371](https://github.com/joefrancisGA/ArchLucid/pull/8371), [#8626](https://github.com/joefrancisGA/ArchLucid/pull/8626), and [#8831](https://github.com/joefrancisGA/ArchLucid/pull/8831). The [hosted synthetic checks](https://github.com/joefrancisGA/ArchLucid/actions/runs/46778017552) passed. Exact candidate qualification, independently approved evidence, and the separate enforcement decision are tracked as [G-ASSURANCE-07](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). This does not claim real staging qualification or mandatory activation.

- **Closed FND-082 for delivered tooling (2026-12-02):** The independent agreement sampler, cohort reports, and blinded review and regression handoff shipped in [#8378](https://github.com/joefrancisGA/ArchLucid/pull/8378). The [pinned binary pilots](assurance/FND082_ENGINE_AGREEMENT_SAMPLING.md#actual-product-binary-controls) exercise ArchLucid and SecureNow shared misses, correct silence, and incomplete evidence that remains unknown. The sampler proposes labels only. Independent human adjudication remains under [G-ASSURANCE-06](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution), and release qualification and enforcement remain under [G-ASSURANCE-07](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). No customer-wide error rate, cohort approval, or enforcement is claimed.

- **Closed FND-083 for the delivered analytical dependency graph (2026-12-02):** [#8358](https://github.com/joefrancisGA/ArchLucid/pull/8358) shipped the shared Authority and SecureNow planner, checkpoint witnesses, and opt-in observation. The [retained disposable-SQL rehearsal](https://github.com/joefrancisGA/ArchLucid/actions/runs/46882457795) passed all four cases, covering Authority publication order, SecureNow full and carry-forward redelivery, and atomic checkpoint/audit commit and rollback. The [evidence record](library/FND083_ANALYTICAL_DEPENDENCY_GRAPH.md#verified-engineering-closeout) pins this scope. Isolated deployed API/Worker observation remains under [G-OPS-11](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) using the verifier from [#8899](https://github.com/joefrancisGA/ArchLucid/pull/8899). No staging pass or enforcement activation is claimed. FND-075, FND-076 and FND-086 remain separate.

- **Closed FND-084 for the delivered shadow-only scope (2026-12-05):** The Authority topology offline comparator, read-only shadow adapter, optional runtime observer for one configured run ID, and focused SQL/observer regressions are on `master` with graph enforcement and early termination **off**. The [engineering closeout](assurance/FND075_076_084_086_ENGINEERING_CLOSEOUT.md) and [witness record](architecture/FND084_AUTHORITY_OFFLINE_WITNESS.md#verified-engineering-closeout) pin this scope. Staged deployed observation, any enforcement decision, and follow-on consumer work move to [G-OPS-19](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) only; a new engineering batch requires explicit owner approval recorded there. This row is removed from the active Critical queue. No propagation early-stop or reuse approval is claimed.

- **Closed FND-075 and FND-076 for the delivered engineering scope (2026-12-07):** The owner directed that the active FND-075 and FND-076 rows be closed. Durable checkpoints, leases, and dependency-aware reuse are on `master` with both recovery flags and `EnableDependencyAwareAnalysisReuse` default off (migrations 439 and 440). Process-level Worker restart proof remains [G-OPS-02](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Isolated pilot enablement remains [G-OPS-18](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Those rows already held this remainder, so no second GTM pair was added. No production flag flip is authorized. Changed-inventory neighborhood reuse stays **FND-086**.

- **Closed FND-125 for the delivered journal and coordinator scope (2026-12-05):** The read-only journal window, unchanged carry-forward gate, changed-delivery classification (`changed_inventory_selective_unproven`, `journal_whole_scope_required`), durable plan pinning, and versioned coordinator integration tests are on `master`. The [evidence record](assurance/FND125_JOURNAL_WINDOW.md#verified-engineering-closeout) pins this scope. Selective neighborhood reuse for changed inventory remains under **FND-086** equivalence; multi-diff production coalescing and end-to-end event-triggered reassessment remain under **FND-124**. This row is removed from the active Critical queue. No selective changed-inventory reuse or live event orchestration is claimed.

- **Transferred FND-096 production authority and custody wiring (2026-12-07):** The governed reader, archive restore, and [engineering handoff](assurance/FND096_GOVERNED_REPLAY_RETENTION.md#remaining-production-engineering) for `IHistoricalRetentionAuthority` are on `master`. Naming the approved target, policy/grant, storage placement, and erasure authorities and authorizing the narrow production adapter move to **[G-OPS-21](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Isolated field validation stays **[G-OPS-15](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. A new engineering wiring batch requires explicit owner inputs recorded on G-OPS-21. This row is removed from the active Critical queue. No production retention access or rollout is claimed.

- **Transferred FND-098 whole-solution enum closure remainder (2026-12-07):** The ENUM000/001/002 analyzers, changed-file gate, canonical empty `enum_boundary_exceptions.json`, and focused regressions are on `master` per the [gate slice](assurance/FND098_ENUM_BOUNDARY_GATE_SLICE.md). Owner-reviewed classification of the whole-solution ENUM001 inventory, SARIF/TRX evidence attachment, ENUM001 `all` promotion decision, and authorized historical SQL/JSON sampling move to **[G-OPS-22](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)** only; follow-on remediations open as an explicit engineering batch after G-OPS-22 records approval. This row is removed from the active Critical queue. No solution-wide enum enforcement or compatibility attestation is claimed.

- **Transferred FND-085 calibration and rollout decision (2026-12-02):** The read-only measurement tooling, optional-artifact validation prototype, and synthetic benchmark shipped in [#8393](https://github.com/joefrancisGA/ArchLucid/pull/8393). Only the larger SecureNow inventory diagram projection warrants further measurement. Representative cohorts, measured provider costs, and the conditional rollout decision move to [G-OPS-10](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Keep optional writes disabled. Required checkpoints, sealed outputs, and audit history remain unchanged.

- **Transferred FND-087 representative calibration and migration decision (2026-12-02):** The IE-15 mathematics audit, separate advisory urgency and execution-risk axes, and worked synthetic cohort shipped in [#8383](https://github.com/joefrancisGA/ArchLucid/pull/8383) and [#8610](https://github.com/joefrancisGA/ArchLucid/pull/8610). The read-only calibration runner is tracked separately in [PR #8892](https://github.com/joefrancisGA/ArchLucid/pull/8892). An authorized representative cohort, independently reviewed tenant weight profiles, and the migration decision move to [G-ASSURANCE-08](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Live ranking stays on v1 and historical scores retain their original rule version.

- **Transferred FND-088 representative graph validation (2026-12-02):** The read-only remediation dependency graph, scoped evidence checks, and optimizer handoff shipped in [#8385](https://github.com/joefrancisGA/ArchLucid/pull/8385). Validation on an authorized SecureNow snapshot with an independently reviewed proposal moves to [G-ASSURANCE-09](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). The graph remains advisory. No remediation effect, live rollout, or execution authority is implied.

- **Transferred FND-089 representative optimizer benchmarking (2026-12-02):** The bounded advisory optimizer, constrained top-N and greedy baselines, and independent small-case oracle shipped in [#8388](https://github.com/joefrancisGA/ArchLucid/pull/8388). Representative benchmarking and the decision on whether a different solver is warranted move to [G-ASSURANCE-10](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution), using **FND-093** assurance tooling. No production solver, live ranking or wave changes, measured customer benefit, or action execution is implied.

- **Transferred FND-090 representative modeled-impact validation (2026-12-02):** The bounded offline verifier, private-copy effect evaluation, and independent full-recompute check shipped in [#8392](https://github.com/joefrancisGA/ArchLucid/pull/8392). The remaining validation on an authorized SecureNow capture and reviewed advisory plan moves to [G-ASSURANCE-11](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Results remain modeled and read-only. Actual remediation effectiveness and rollout assurance remain separate under **FND-093**.

- **Transferred FND-091 representative Pareto benchmarking (2026-12-02):** The bounded advisory Pareto planner and exact small-case oracle shipped in [#8404](https://github.com/joefrancisGA/ArchLucid/pull/8404). Representative coverage, cost and disruption comparisons and review of a possible feasible greedy starting plan move to [G-ASSURANCE-12](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). A local sweep on the FND-093 synthetic fixtures still hit the work limit at 100,000 nodes for the 32- and 96-action cases and found less coverage than greedy. This is not customer evidence or rollout approval.

- **Transferred FND-092 representative explanation review (2026-12-02):** The scoped portfolio explanations, approved budget and weight comparisons, and script-free read-only HTML report shipped in [#8411](https://github.com/joefrancisGA/ArchLucid/pull/8411). The remaining walkthrough on an authorized reviewed SecureNow portfolio moves to [G-ASSURANCE-13](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). The report explains modeled options and retains incomplete-search status. It does not verify outcomes or approve, release, or execute changes.

- **Transferred FND-093 representative effectiveness and promotion assurance (2026-12-02):** The portfolio benchmark, read-only observed-effectiveness checks, and promotion review evaluator shipped in [#8396](https://github.com/joefrancisGA/ArchLucid/pull/8396). The readback of persisted verification evidence passed on disposable SQL in [#8614](https://github.com/joefrancisGA/ArchLucid/pull/8614). Representative benchmarking, independent review of actual outcomes, and an approved promotion decision move to [G-ASSURANCE-14](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Synthetic evidence does not establish real-world effectiveness or authorize rollout.

- **Transferred FND-094 representative archive completeness validation (2026-12-02):** The read-only historical descriptor and artifact completeness checks shipped in [#8399](https://github.com/joefrancisGA/ArchLucid/pull/8399). Classification of real sealed ArchLucid and SecureNow archive inputs moves to [G-ASSURANCE-15](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). The check does not backfill older records or execute a replay. FND-095 through FND-097 cover execution, retention, and equivalence as separate work.

- **Closed FND-095 for the delivered isolated recorded-input replay scope (2026-12-02):** [#8409](https://github.com/joefrancisGA/ArchLucid/pull/8409) shipped the opt-in, provider-disabled replay worker for ArchLucid recorded raw and typed projections and SecureNow's typed direct-exposure projection. The [original Docker-backed run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46156397059) and [later integration run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041) each reproduced all three supported fixture projections. The [verification record](assurance/FND095_RECORDED_INPUT_REPLAY.md#verified-engineering-closeout) pins the results and their limits. Historical image approval and the first authorized isolated pilot move to [G-OPS-15](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Any production host or grant wiring remains separate engineering work. No production endpoint, pilot execution, rollout, or independent claim validation is implied. FND-096 and FND-097 remain active.

- **Closed the delivered FND-096 governed reader and archive-restore scope (2026-12-02):** [#8402](https://github.com/joefrancisGA/ArchLucid/pull/8402) shipped the versioned retention policy, scoped authorization and erasure checks, and read-only exact-byte recovery. The [original hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46153460164) and [later integration run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041) each passed all 20 retention tests. The [scope and evidence record](assurance/FND096_GOVERNED_REPLAY_RETENTION.md#verified-engineering-closeout) records the encrypted-file fixture and its limits. The authorized field validation moves to [G-OPS-15](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Production authority and custody wiring moves to [G-OPS-21](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution); FND-097 remains separate. No live custody, deletion, or rollout is certified.

- **Closed FND-067 for delivered scope (2026-12-01):** The [pre-seal review](library/FND067_PRESEAL_FINDING_CONFLICT_REVIEW.md) preserves the shared typed severity and original per-engine remediation, identifies disagreements, and requires matching source records and a durable, revision-bound acceptance before explicit resume. The lifecycle was restored in [#8555](https://github.com/joefrancisGA/ArchLucid/pull/8555) and [#8574](https://github.com/joefrancisGA/ArchLucid/pull/8574). Deterministic merge behavior and specialized streams are unchanged. Production rollout remains a separate opt-in decision.

- **Closed FND-068 for the audited persistence scope (2026-12-02):** The tenant SQL routing, scoped writes, scheduled-job and repository audit changes shipped in [#8779](https://github.com/joefrancisGA/ArchLucid/pull/8779) and [#8789](https://github.com/joefrancisGA/ArchLucid/pull/8789). The [focused disposable-SQL run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46777356107) executed and passed all ten required cases. The [scope audit](library/FND068_PERSISTENCE_SCOPE_AUDIT.md#verification-and-remaining-coverage) records the tested revision and verified TRX. Live binding attestation and [G-ASSURANCE-03](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) remain separate.

- **Closed FND-069 for the delivered scoped inventory verification (2026-12-02):** The three supported inventory claim types and AgentResult publication, export, and commit checks are retained. [#8913](https://github.com/joefrancisGA/ArchLucid/pull/8913) corrected the stale reviewer-call expectation without changing production behavior. The [focused hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709) passed all 262 focused tests, including the expanded representative synthetic cohort and the deadline/human-handoff regression. The [evidence record](architecture/FND069_DECISION_GRADE_VERIFICATION.md#verified-closeout) pins the retained results. This does not verify arbitrary AI-generated claims or close **FND-072** (verification budgets; **G-OPS-14**). **FND-180** engineering is closed ([closeout](assurance/FND180_ENGINEERING_CLOSEOUT.md)).

- **Closed FND-070 for the delivered inventory falsification scope (2026-12-02):** The read-only inventory counterexample checks shipped in [#8049](https://github.com/joefrancisGA/ArchLucid/pull/8049) and [#8810](https://github.com/joefrancisGA/ArchLucid/pull/8810). The [focused hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894) and both retained TRX reports confirm one passing result for each of public network access, minimum TLS, and Shared Key access in both the disposable-SQL and authenticated report/download lanes. The [verification record](architecture/FND070_EXECUTABLE_FALSIFICATION.md#verified-closeout) pins the evidence. This does not close FND-069 or FND-071 and does not attest live configuration or access.

- **Closed FND-071 for the delivered deterministic Azure inventory provenance scope (2026-12-02):** [#8823](https://github.com/joefrancisGA/ArchLucid/pull/8823) carries the three supported inventory receipt types through scoped reports, exports, audit, and sealed evidence. The [focused hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894) passed report projection, authenticated downloads and all four required disposable-SQL cases. The [verification record](architecture/FND071_INVENTORY_VERIFICATION_PROVENANCE.md#verified-closeout-and-open-scope) pins that evidence. Additional verification producers were engineering-closed as **FND-180** ([closeout](assurance/FND180_ENGINEERING_CLOSEOUT.md)); owner remainders are **G-ASSURANCE-06**, **G-ASSURANCE-47**, and **G-OPS-30**.

- **Closed FND-072 for the delivered verification-budget scope (2026-12-02):** [#8053](https://github.com/joefrancisGA/ArchLucid/pull/8053), [#8061](https://github.com/joefrancisGA/ArchLucid/pull/8061), and [#8828](https://github.com/joefrancisGA/ArchLucid/pull/8828) shipped shared verification limits, explicit unverified outcomes, and material human-review handoffs in ArchLucid and SecureNow. The [retained hosted results](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709) include both named deadline and handoff regressions, with [scope and evidence recorded](architecture/FND072_VERIFICATION_BUDGET_HANDOFF.md#verified-engineering-closeout). Move representative latency, billed cost, deferral rates, and routine-work starvation checks to [G-OPS-14](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). This does not measure live performance, approve a budget change, or establish an automated adjudication queue.

- **Transferred FND-073 operational provider-quality validation (2026-12-02):** The provider-quality circuit breaker, durable state, recovery and telemetry are implemented. The [offline policy replay](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317880) detected all eight degraded cases and observed no false quarantines in 16 healthy cases. Representative deployment observation and focused verification for the exact observed revision move to [G-ASSURANCE-16](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Synthetic results are not live false-quarantine rates or rollout approval.

- **Closed FND-074 for the delivered bounded execution scope (2026-12-02):** The shared deadline and retry controls shipped in [#8325](https://github.com/joefrancisGA/ArchLucid/pull/8325), with the queue-redelivery and late-result checks strengthened in [#8850](https://github.com/joefrancisGA/ArchLucid/pull/8850). The [verification record](library/FND074_BOUNDED_ANALYSIS_EXECUTION.md#verified-closeout-and-rollout-scope) records the focused test and disposable migration evidence. Verification that migration 438 preceded the status-writing Worker on the selected deployment moves to [G-OPS-12](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Durable restart remains FND-075; the remaining FND-077 deployment walkthrough/validation is tracked under [G-OPS-13](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution).

- **Transferred FND-077 deployed analysis coverage validation (2026-12-02):** The coverage contract, both product projections, exports and scoped SQL evidence shipped in [#8352](https://github.com/joefrancisGA/ArchLucid/pull/8352). The [authenticated report/download and UI checks](https://github.com/joefrancisGA/ArchLucid/pull/8858) cover empty incomplete and unknown results without claiming absence. The remaining [deployment walkthrough](library/FND077_ANALYSIS_COVERAGE_HONESTY.md#rollout) moves to [G-OPS-13](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). This does not close or rerun the FND-075 and FND-076 Worker proofs.

- **Transferred FND-078 representative paired engine evaluation (2026-12-02):** The offline harness and pinned production-source adapters shipped in [#8354](https://github.com/joefrancisGA/ArchLucid/pull/8354), [#8591](https://github.com/joefrancisGA/ArchLucid/pull/8591), and [#8857](https://github.com/joefrancisGA/ArchLucid/pull/8857). The [hosted pilot](https://github.com/joefrancisGA/ArchLucid/actions/runs/46875367325) reproduced all four synthetic cases in both orders. The authorized representative comparison and any independently labeled accuracy assessment move to [G-ASSURANCE-17](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). This does not close FND-079 through FND-082 or qualify a release.

- **Transferred FND-079 representative divergent-finding verification (2026-12-02):** The offline verifier, independent reachability witness, and control-presence replay shipped in [#8363](https://github.com/joefrancisGA/ArchLucid/pull/8363), [#8602](https://github.com/joefrancisGA/ArchLucid/pull/8602), and [#8860](https://github.com/joefrancisGA/ArchLucid/pull/8860). The [focused hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46876652520) reproduced the synthetic controls and pinned control-presence verdict. Representative cases with independently reviewed witnesses move to [G-ASSURANCE-18](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Unresolved cases remain unresolved. This does not close human adjudication, agreement sampling, or promotion work.

- **Closed FND-103 for the delivered analytical capability registry (2026-12-02):** [#8420](https://github.com/joefrancisGA/ArchLucid/pull/8420) shipped versioned, engine-bound declarations for five Azure resource/dimension combinations across the Authority Inventory Security Baseline and SecureNow Four Reality Drift. The [original](https://github.com/joefrancisGA/ArchLucid/actions/runs/46168956338/job/141052758788) and [integration](https://github.com/joefrancisGA/ArchLucid/actions/runs/46214805546/job/141196345513) hosted checks each recorded 147 passing focused tests with no skips, including 91 host-composition tests. The [closeout evidence](assurance/FND103_ANALYTICAL_CAPABILITY_REGISTRY.md#verified-engineering-closeout) covers the shipped declarations and distinguishes capability metadata from actual evaluation. Additional capabilities belong to their respective coverage work. FND-104, FND-105 and FND-106 remain separate. No exhaustive coverage, live assessment or rollout is claimed.

- **Closed FND-104 for shipped coverage-gap detection (2026-12-02).** [#8428](https://github.com/joefrancisGA/ArchLucid/pull/8428) delivered the coverage signal for the Authority Azure inventory baseline and SecureNow Four Reality Drift. The in-process OpenAPI compatibility test on [the pinned master revision](https://github.com/joefrancisGA/ArchLucid/commit/10db97f12dd75d7e3434880f805f845b0bff8a8d) passed and retained `FindingsSnapshot.resourceAnalysisCoverageIncomplete` as an optional boolean. The [disposable SQL evidence](https://github.com/joefrancisGA/ArchLucid/actions/runs/46991199268/artifacts/15671562764) contains four passing cases with zero skips, covering both read shapes and legacy absence without rewriting snapshots. The data path checked by those tests is unchanged. Presentation and engineering escalation remain separate under **FND-105** and **FND-106**.

- **Closed FND-105 for the delivered Azure presentation slice (2026-12-03):** [#8434](https://github.com/joefrancisGA/ArchLucid/pull/8434) delivered shared unknown-resource and analytical coverage presentation. [Seven Release presentation tests](https://github.com/joefrancisGA/ArchLucid/actions/runs/47070163234/job/144127224419) verified that zero findings with unsupported inventory does not establish absence. [#9025](https://github.com/joefrancisGA/ArchLucid/pull/9025) fixed lightweight SQL readback. The [seven-case SQL proof](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118957283/artifacts/15726174817) verified both coverage fields on actual repository saves across full and lightweight projections, legacy compatibility, project scoping, and unchanged persisted JSON. See the [scope and results](assurance/FND105_RESOURCE_COVERAGE_PRESENTATION.md#verified-engineering-closeout). FND-106 and deployed coverage remain separate.

- **Closed FND-106 for delivered Azure coverage engineering (2026-12-03):** [#8437](https://github.com/joefrancisGA/ArchLucid/pull/8437) delivered scoped escalation, independent review and original-evidence revalidation links. [Disposable SQL](https://github.com/joefrancisGA/ArchLucid/actions/runs/47127458741/job/144327679496) verified migration 442, concurrent deduplication, one outbox alert and project isolation. [Hosted API and client checks](https://github.com/joefrancisGA/ArchLucid/actions/runs/47122415415) passed. The [closeout evidence](assurance/FND106_COVERAGE_ENGINEERING.md#verified-engineering-closeout) records both SQL cases and the scope tested. Broader impact indexing, scheduling and deployed customer validation remain separate.

- **Closed FND-107 for delivered historical impact indexing (2026-12-03):** [#8440](https://github.com/joefrancisGA/ArchLucid/pull/8440), [#8531](https://github.com/joefrancisGA/ArchLucid/pull/8531) and [#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059) delivered the scoped index, restored verified SecureNow receipt reading, and resolved the migration number. The [focused hosted proof](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142636853) recorded two passing disposable SQL cases and 38 passing projection, query and receipt checks, with no skips. The [closeout evidence](assurance/FND107_HISTORICAL_IMPACT_INDEX.md#verified-engineering-closeout) records the exact scope; deployed-journal evidence remains **G-OPS-17** / [#9020](https://github.com/joefrancisGA/ArchLucid/issues/9020) per [migration 443/447 reconcile](assurance/MIGRATION_443_447_JOURNAL_RECONCILE.md). FND-108 remains separate.

- **Closed FND-112 for the delivered property evidence authority registry (2026-12-03):** [#8471](https://github.com/joefrancisGA/ArchLucid/pull/8471) registered versioned observed control-plane precedence for Azure Storage and SQL logical-server properties. The implementation reported 36 passing Core checks and two passing product-registration cases. The [closeout comparison](assurance/FND112_PROPERTY_EVIDENCE_AUTHORITY.md#verified-engineering-closeout) verified that the tested authority sources and registration are retained on master. New provider/property declarations, contradiction normalization, reconciliation and adjudication are outside this closeout.

- **Closed FND-113 for delivered typed evidence comparison (2026-12-03):** [#8472](https://github.com/joefrancisGA/ArchLucid/pull/8472) delivered deterministic normalization and contradiction detection for authorized scoped assertions. Its 40 focused checks cover aliases and units, interval overlap, incomplete evidence, and isolation. The [closeout evidence](assurance/FND113_SCOPED_EVIDENCE_CONTRADICTIONS.md#verified-engineering-closeout) records five unchanged implementation and test files on master. Reconciliation, human adjudication and live rollout remain outside this closeout.
- **Closed FND-114 for delivered scoped evidence reconciliation (2026-12-03):** [#8475](https://github.com/joefrancisGA/ArchLucid/pull/8475) delivered deterministic reconciliation of conflicting scoped assertions and Azure Blob effective configuration. The [closeout evidence](assurance/FND114_DETERMINISTIC_EVIDENCE_RECONCILIATION.md#verified-engineering-closeout) ties the analyzer-enabled Release build and 66 focused tests to the unchanged reconciliation files and service binding on master. Live collection, reachability, reporting and human adjudication (FND-115), and cross-product authority enforcement (FND-116) are outside this closeout.
- **Closed the delivered FND-115 backend slice (2026-12-03):** [#8477](https://github.com/joefrancisGA/ArchLucid/pull/8477) delivered the scoped report and review workflow. The [closeout evidence](assurance/FND115_UNRESOLVED_CONTRADICTION_REVIEW.md#verified-backend-closeout) records the passing disposable SQL proof that only a citation linked to the case is accepted and human judgments do not become proof. Mounted findings, API/UI, diagrams and exports remain active under FND-115.
- **Closed FND-117 for the delivered read-only operational dependency graph (2026-12-03):** [#8507](https://github.com/joefrancisGA/ArchLucid/pull/8507) delivered the shared evidence-bound graph for Architecture and SecureNow. The [closeout evidence](architecture/FND117_OPERATIONAL_DEPENDENCY_GRAPH.md#verified-engineering-closeout) records 14 graph cases and 61 adjacent checks passing against matching source, with zero skips. FND-118 coverage and FND-119 impact simulation remain separate.

- **Closed the verified FND-119 and FND-120 slices (2026-12-04):** [Mounted HTTP and disposable SQL proof](https://github.com/joefrancisGA/ArchLucid/actions/runs/47306284917) passed both named cases with zero skips. The [FND-119 closeout](architecture/FND119_PROVISIONED_CONTINUITY_PREVIEWS.md#verified-mounted-closeout) covers scoped signed continuity in Architecture and SecureNow. The [FND-120 closeout](architecture/FND120_GOVERNED_OPERATIONAL_SAFETY.md#verified-mounted-closeout) covers revisioned settings, exact scope and transactional audit. The active rows retain the remaining assurance, not a second copy of the delivered work.

- **Closed FND-119 for delivered engineering scope (2026-12-07):** Owner directed closure of the active **FND-119** row after [#10009](https://github.com/joefrancisGA/ArchLucid/pull/10009) delivered counterfactual continuity simulation, signed preview consumers, JSON oracles (`tests/assurance/fnd119/`), and `.github/workflows/fnd119-offline-assurance.yml`. The [agent closeout](assurance/FND119_ENGINEERING_CLOSEOUT.md) records verified offline scope. Mounted continuity HTTP/SQL and mock e2e were already on `master`. Representative staging with independently provisioned observers, live private-route and failover evidence, and broader scenario assurance move to [G-OPS-25](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) and [G-ASSURANCE-21](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). No production observer cadence or customer-environment mutation is authorized.
- **Delivered FND-120/121/133 offline assurance slices (2026-12-07):** Signed continuity attestations may carry independently reviewed `OperationalSafetyPlanningFacts` into the continuity policy appendix; FND-133 pins cohort enrollment semantics and a policy-pin drift classifier for stored shadow tickets. Mounted SQL, dispatcher, and live cohort enrollment remain open.
- **Delivered FND-121 policy-capture uncertainty oracle (2026-12-07):** `tests/assurance/fnd121/uncertainty-oracle-cases.json` + `Fnd121UncertaintyOracleHarnessTests` + `.github/workflows/fnd121-offline-assurance.yml` pin `OptimizeUnderUncertainty` with pinned FND-120 policies. See [FND121 offline slice](assurance/FND121_OFFLINE_SLICE.md) and [engineering closeout](assurance/FND121_ENGINEERING_CLOSEOUT.md).
- **Expanded FND-121 oracle + mounted pairing (2026-12-07):** Six JSON cases (staged/freeze, compensator, joint-gap), [SQL_PAIRING.md](../tests/assurance/fnd121/SQL_PAIRING.md), JSON smoke test, and workflow coverage for `RemediationPortfolioWorkbenchHttpTests` mounted scenarios ([#10040](https://github.com/joefrancisGA/ArchLucid/pull/10040)).
- **Closed FND-121 for delivered engineering scope (2026-12-07):** [#10034](https://github.com/joefrancisGA/ArchLucid/pull/10034) and [#10040](https://github.com/joefrancisGA/ArchLucid/pull/10040) with [engineering closeout](assurance/FND121_ENGINEERING_CLOSEOUT.md). Hosted reviewed-portfolio staging acceptance remains owner procedure in [FND121 workbench advisory](assurance/FND121_WORKBENCH_ADVISORY.md#hosted-staging-acceptance). **FND-122** is the next active gate on the operational spine.
- **Expanded FND-122 offline assurance (2026-12-07):** Seven-case evaluator oracle, JSON smoke + pairing doc, mounted instance-detail timing advisory HTTP, and `fnd122-offline-assurance.yml`. See [FND122 offline slice](assurance/FND122_OFFLINE_SLICE.md).
- **Closed FND-122 for delivered engineering scope (2026-12-07):** [#10049](https://github.com/joefrancisGA/ArchLucid/pull/10049) and prior FND-122 batches with [engineering closeout](assurance/FND122_ENGINEERING_CLOSEOUT.md). Production custodian, live rehearsal producers, and operator plan-review UI remain owner/GTM follow-up — not a second copy of offline assurance.
- **FND-122 preflight + approval oracles (2026-12-07):** Five-case preflight JSON oracle, five-scenario approval catalog, SQL smoke extended (`expired-after-audit`, `plan-owner`), borrowed-instance timing HTTP negative.
- **FND-122 approval matrix expansion (2026-12-07):** Six-scenario approval catalog (including review-window expiry at approve), seven-defect host-review catalog, SQL `expired-before-review`, HTTP approval theory + atomic-commit pairing in `fnd122-offline-assurance.yml`. [#10049](https://github.com/joefrancisGA/ArchLucid/pull/10049) merged.
- **FND-122 dossier-changed + offline closeout record (2026-12-07):** Seventh approval scenario `dossier-changed-during-review`, review-window blocker aligned to `stale_or_future_dependencies_evidence`, [offline engineering closeout](assurance/FND122_ENGINEERING_CLOSEOUT.md).
- **Delivered FND-120 policy-evaluator offline oracle (2026-12-07):** `tests/assurance/fnd120/policy-evaluator-oracle-cases.json`, `Fnd120PolicyOracleHarnessTests`, and `.github/workflows/fnd120-offline-assurance.yml` pin evaluator outcomes beyond the signed-attestation path. Mounted continuity coverage now exercises the policy appendix on **Architecture** and **SecureNow inventory**. See [FND120 offline slice](assurance/FND120_OFFLINE_SLICE.md).
- **Closed FND-120 for delivered engineering scope (2026-12-07):** [#10028](https://github.com/joefrancisGA/ArchLucid/pull/10028) plus [engineering closeout](assurance/FND120_ENGINEERING_CLOSEOUT.md) record settings SQL, policy-evaluator oracle, dual-product mounted policy appendix, and planning-facts attestation consumers. Operator admin UI for `/v1/admin/settings/operational-safety` is deferred to a future product/UI batch (API and audits already shipped).
- **Closed FND-123 for delivered engineering scope (2026-12-07):** Offline slice verified 2026-12-03 per [FND123 operational impact assurance](assurance/FND123_OPERATIONAL_IMPACT_ASSURANCE.md#verified-offline-closeout); [engineering closeout](assurance/FND123_ENGINEERING_CLOSEOUT.md) records engineering tracking closure. Authorized release handoff and post-change calibration remain **G-ASSURANCE-24** owner work.

- **Closed additional FND rows with no remaining Cursor engineering (2026-12-07):** **FND-086**, **FND-108**, **FND-109**, **FND-110**, **FND-111**, **FND-115**, **FND-116**, and **FND-124** (Critical); **FND-099**, **FND-100**, and **FND-101** (High). Engineering closeouts under `docs/assurance/`; owner and staging remainder → **G-ASSURANCE-25**–**37** and **G-OPS-28** in `GTM_BACKLOG.md`. Active FND table retains only items with open engineering implementation.
- **Closed FND-126 for delivered engineering scope (2026-12-07):** Format 2 receipt-backed posture ledger, comparability contract, adoption API/UI, read-only preview, and disposable-SQL proof ([#10094](https://github.com/joefrancisGA/ArchLucid/pull/10094); [engineering closeout](assurance/FND126_ENGINEERING_CLOSEOUT.md)). Live staging adopt-twice walkthrough → **[G-ASSURANCE-38](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Temporal spine continues **FND-130+**. Row removed from the active Critical queue.

- **Closed FND-127, FND-128, and FND-129 for delivered engineering scope (2026-12-07):** Offline deterioration/trend (`SecureNowPostureDeterioration`), shadow longitudinal materiality and alert handoff, and independent cumulative posture replay (worlds, dotnet/SQL harnesses, Python compare). [Engineering closeout](assurance/FND127_128_129_ENGINEERING_CLOSEOUT.md). Owner remainder → **G-ASSURANCE-39** (live longitudinal trajectory), **G-ASSURANCE-40** (authorized alert delivery), **G-ASSURANCE-41** (release-custody paired replay receipts). These rows are removed from the active Critical queue. No production notices or promotion authorization.
- **FND-127 product preview receipt (2026-12-08):** Posture-preview API/UI longitudinal fields and `PostureExposureAssetDelta` ([#10213](https://github.com/joefrancisGA/ArchLucid/pull/10213)). Does not reopen the engineering row. Capture-time criticality remains deferred per closeout; live trajectory remains **G-ASSURANCE-39**.

- **Closed FND-130 for delivered engineering scope (2026-12-07):** Inventory snapshot temporal observation producer (`AzureInventorySnapshotTemporalProducer`), materialize-time scoped coherence classification on `AzureInventorySnapshotMaterializeResult`, and focused Core regression. [Engineering closeout](assurance/FND130_ENGINEERING_CLOSEOUT.md). Live collector stamps for substantiated coherence → **[G-ASSURANCE-42](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Temporal spine continues **FND-131+**. Row removed from the active Critical queue.

- **Closed FND-131 for delivered engineering scope (2026-12-07):** Retained-path temporal producer (`RetainedSecurityEvidencePathTemporalProducer`), `TemporalPathEvidence` adoption of `TemporalAttackPathCompatibilityClassifier`, and intended-reachability persist-time classification logging. [Engineering closeout](assurance/FND131_ENGINEERING_CLOSEOUT.md). Authenticated live path temporal manifests → **[G-ASSURANCE-43](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Temporal spine continues **FND-132+**. Row removed from the active Critical queue.

- **Closed FND-132 for delivered engineering scope (2026-12-07):** Bounded recollection orchestration (`BoundedTemporalRecollectionOrchestrator`), inventory/path reconciliation receipts, materialize and intended-reachability wiring, default declining refresh seam. [Engineering closeout](assurance/FND132_ENGINEERING_CLOSEOUT.md). Live per-assertion Azure targeted refresh → **[G-ASSURANCE-44](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Temporal spine continues **FND-133+**. Row removed from the active Critical queue.

- **Closed FND-133 for delivered engineering scope (2026-12-08):** Shadow stack, signed cohort reader, SQL rehearsal, maintenance placement resolver, inventory/path temporal deferral, Host `OperationalSafetyPolicySettings` wiring. [Engineering closeout](assurance/FND133_ENGINEERING_CLOSEOUT.md). Production dispatcher / live deferral / staffed cohort → **[G-ASSURANCE-45](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Risk-acceptance cluster continues **FND-136+**. Row removed from the active Critical queue.

- **Closed FND-137 for delivered engineering scope (2026-12-08):** Change-driven revalidation index (**456**), selection/coordinator, event producers, FND-136 approval-recorded publisher handoff, FND-138/139 post-selection preview logs ([#10290](https://github.com/joefrancisGA/ArchLucid/pull/10290) family; [engineering closeout](assurance/FND137_ENGINEERING_CLOSEOUT.md)). Staging trusted writer + live `PublishRecordedAsync` → **[G-OPS-29](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Row removed from the active Critical queue. Product lifecycle for materiality/notices continues **FND-138** / **FND-139**.

- **Closed FND-141 for delivered deployment provenance graph (2026-12-09):** Terraform-show-json builder, advisory join, inventory resource join, SA-12 four-reality drift markers on inventory-linked nodes, read API, operator summary, and `deployment-provenance.json` in run export ZIP ([engineering closeout](assurance/FND141_ENGINEERING_CLOSEOUT.md)). SQL tables, pipeline/policy lineage, and pre-finalize gates remain long-form intent.

- **Closed FND-142 through FND-145 for delivered systemic remediation engineering (2026-12-09):** FND-142 slice 4 (bounded counterfactual, cut-point promotion flags), FND-143 slice 2 (reviewed portfolio binder), FND-144 durable milestone API, FND-145 pipeline receipt + existing offline oracle ([engineering closeout](assurance/FND142_145_ENGINEERING_CLOSEOUT.md); slice logs [FND142](assurance/FND142_SYSTEMIC_ROOT_CAUSE_SLICE.md), [FND143](assurance/FND143_REMEDIATION_OPTIMIZER_SLICE.md), [FND145](assurance/FND145_SYSTEMIC_REMEDIATION.md)). FND-147 human adjudication, live deploy/runtime collection, and exhaustive production worlds remain long-form intent. Rows removed from the active Critical table.

- **FND-151 attacker state trace slice 1 (2026-12-09):** Versioned attacker security state contracts, hop-to-transition projector with explicit projection gaps, scoped query service, and `GET /v1/operational-security/paths/{pathId}/attacker-state-trace` (evidentiary only; `AuthorizesExecution` false). See [engineering slice](assurance/FND151_SLICE1_ATTACKER_STATE_TRACE.md). Capability lifetimes, effective authorization evaluation, and FND-152–155 remain open.

- **FND-151 query service inventory integration slice 2 (2026-12-10):** Repository-scoped query service + controller tests over inventory RBAC hops (FND-152–155 stack). See [engineering slice](assurance/FND151_SLICE2_QUERY_SERVICE_INVENTORY_INTEGRATION.md).

- **FND-151 attacker-state HTTP integration slice 3 (2026-12-10):** Jwt-local HTTP tests for all five attacker-state read routes on inventory RBAC fixtures. See [engineering slice](assurance/FND151_SLICE3_ATTACKER_STATE_HTTP_INTEGRATION.md). Engineering closeout: [FND151_ENGINEERING_CLOSEOUT.md](assurance/FND151_ENGINEERING_CLOSEOUT.md).

- **FND-152 transition evaluation slice 1 (2026-12-09):** Deterministic identity-continuity replay over FND-151 traces (actor mismatch, evidenced handoff, permit non-transfer), chain rollup, and `GET …/attacker-state-transition-evaluation`. See [engineering slice](assurance/FND152_SLICE1_TRANSITION_EVALUATION.md). Inventory-backed effective authorization and FND-153–155 remain open.

- **FND-152 inventory transition condition slice 2 (2026-12-10):** Inventory RBAC hop inference maps transition `ConditionKind`; `unknown-role-actions` stays withhold. See [engineering slice](assurance/FND152_SLICE2_INVENTORY_TRANSITION_CONDITION.md).

- **FND-152 temporal validity and scope slice 3 (2026-12-10):** Enforce hop `ValidFromTick`/`ValidToTick` windows and path-scope consistency in transition evaluation. See [engineering slice](assurance/FND152_SLICE3_TEMPORAL_SCOPE_TRANSITION_CHECKS.md).

- **FND-152 engineering closeout (2026-12-10):** Slices 1–3 delivered; live Entra effective authorization outside snapshot materialization remains owner/GTM. See [closeout](assurance/FND152_ENGINEERING_CLOSEOUT.md).

- **FND-153 path feasibility slice 1 (2026-12-09):** Whole-path composition over FND-152 with witness, weakest-hop conditional guard, trace-gap inconclusive handling, and `GET …/attacker-state-path-feasibility`. See [engineering slice](assurance/FND153_SLICE1_PATH_FEASIBILITY.md). FND-154–155 and FND-156 receipts remain open.

- **FND-153 inventory feasibility slice 2 (2026-12-10):** Projector→FND-153 tests for inventory `met` chains and `unknown-role-actions` withhold. See [engineering slice](assurance/FND153_SLICE2_INVENTORY_FEASIBILITY.md).

- **FND-153 incomplete local view slice 3 (2026-12-10):** Canonical `incomplete_local_view` trace gap maps to `unknown`/`coverage`; FND-156 `coverage: false` linear frames in alignment sweep. See [engineering slice](assurance/FND153_SLICE3_INCOMPLETE_LOCAL_VIEW.md).

- **FND-153 path confidence coverage slice 4 (2026-12-10):** Projector emits `incomplete_local_view` when stored path confidence is not `Confirmed`. See [engineering slice](assurance/FND153_SLICE4_PATH_CONFIDENCE_COVERAGE_GAP.md).

- **FND-153 search coverage trace gap slice 5 (2026-12-10):** Query service appends `incomplete_local_view` from capped `SecurityEvidencePathSearchCoverageRecord` rows on the path snapshot. See [engineering slice](assurance/FND153_SLICE5_SEARCH_COVERAGE_TRACE_GAP.md).

- **FND-153 engineering closeout (2026-12-10):** Slices 1–5 delivered; evidentiary path feasibility API and coverage-gap trace enrichment. See [closeout](assurance/FND153_ENGINEERING_CLOSEOUT.md).

- **FND-155 search coverage authority slice 5 (2026-12-10):** Rank/report/inspector/remediation authority paths use shared trace assembly with snapshot search-coverage rows. See [engineering slice](assurance/FND155_SLICE5_SEARCH_COVERAGE_AUTHORITY.md).

- **FND-154 bounded reachability slice 1 (2026-12-09):** State-keyed visit tracking, expansion budget with incomplete/`budget` withholding, embedded FND-153 feasibility when search completes, and `GET …/attacker-state-bounded-reachability`. See [engineering slice](assurance/FND154_SLICE1_BOUNDED_REACHABILITY.md). Incremental reuse, graph branching, and FND-155–156 remain open.

- **FND-154 contradiction early-stop slice 2 (2026-12-10):** Tests for mid-trace FND-152 contradiction stopping replay before budget exhaustion; linear traces ratchet `ReusedStateCount == 0`. See [engineering slice](assurance/FND154_SLICE2_CONTRADICTION_EARLY_STOP.md).

- **FND-154 branching graph reuse slice 3 (2026-12-10):** Alternate transition graph search with duplicate visit-key reuse; FND-156 branching witness alignment. See [engineering slice](assurance/FND154_SLICE3_BRANCHING_GRAPH_REUSE.md).

- **FND-154 incremental execution reuse slice 4 (2026-12-10):** Execution digest + incremental context with `PriorExecutionReused` on unchanged inputs. See [engineering slice](assurance/FND154_SLICE4_INCREMENTAL_EXECUTION_REUSE.md).

- **FND-154 request-scoped incremental slice 5 (2026-12-10):** DI-scoped context wired through trace query and FND-155 authority read surfaces. See [engineering slice](assurance/FND154_SLICE5_REQUEST_SCOPED_INCREMENTAL.md).

- **FND-154 snapshot alternate discovery slice 6 (2026-12-10):** Sibling path diverging hops from `ListWithHopsBySnapshotAsync` materialize `AlternateTransitions` for bounded branching search. See [engineering slice](assurance/FND154_SLICE6_SNAPSHOT_ALTERNATE_DISCOVERY.md).

- **FND-154 inventory graph alternate slice 7 (2026-12-10):** Privilege-graph read/write siblings on the same resource as reachability alternates. See [engineering slice](assurance/FND154_SLICE7_INVENTORY_GRAPH_ALTERNATES.md).

- **FND-154 inventory graph alternate parity slice 8 (2026-12-10):** Control-to-data, credential-read, and descendant storage alternates aligned with privilege enumerator edge parity. See [engineering slice](assurance/FND154_SLICE8_INVENTORY_GRAPH_ALTERNATE_PARITY.md).

- **FND-154 cross-request execution cache slice 9 (2026-12-10):** Process-wide tenant-scoped bounded reachability execution cache for reuse across HTTP requests. See [engineering slice](assurance/FND154_SLICE9_CROSS_REQUEST_EXECUTION_CACHE.md).

- **FND-155 path authority gate slice 1 (2026-12-09):** Reporting authority from FND-153/154 (`SuppressAuthoritativeExposureClaims`, `model-supported` vs `withhold`), `StateAwarePathAuthority` on path detail, and `GET …/attacker-state-path-authority`. See [engineering slice](assurance/FND155_SLICE1_PATH_AUTHORITY_GATE.md).

- **FND-155 rank/report authority slice 2 (2026-12-09):** `StateAwarePathAuthority` on ranked path list/detail; attack-path report JSON export enriches vulnerable summaries. See [engineering slice](assurance/FND155_SLICE2_RANK_REPORT_AUTHORITY.md).

- **FND-155 finding materialization slice 3 (2026-12-10):** `StateAwarePathAuthority` on finding detail and remediation prioritization ranked/score reads. See [engineering slice](assurance/FND155_SLICE3_FINDING_MATERIALIZATION_AUTHORITY.md).

- **FND-155 UI authority honesty slice 4 (2026-12-10):** Operator UI and remediation factory priority queue honor `SuppressAuthoritativeExposureClaims`. See [engineering slice](assurance/FND155_SLICE4_UI_AUTHORITY_HONESTY.md).

- **Closed FND-155 slice 5 engineering closeout (2026-12-10):** Closeout extended to slices 1–5; snapshot search-coverage on rank/report/inspector/remediation authority paths. See [closeout](assurance/FND155_ENGINEERING_CLOSEOUT.md).

- **FND-155 engineering closeout (2026-12-10):** Slices 1–5 API/UI/export and search-coverage authority wiring; remediation score simulator authority notice. See [closeout](assurance/FND155_ENGINEERING_CLOSEOUT.md).

- **FND-156 pipeline receipt slice 1 (2026-12-09):** ArchLucid `full` product receipt producer over FND-151–155 with seed-frame regression on symbolic worlds (`incompatible-identity`, `verified-handoff`). See [engineering slice](assurance/FND156_SLICE1_PIPELINE_RECEIPT.md). Full world coverage, SecureNow/incremental slots, and pinned compare promotion remain open.

- **FND-156 attacker-stack alignment slice 3 (2026-12-10):** FND-151–155 feasibility/authority vs FND-156 seed `expected` blocks; automated linear `coverage: true` sweep with documented exclusions (tick windows, scope mismatch, branching). See [engineering slice](assurance/FND156_SLICE3_ATTACKER_STACK_ALIGNMENT.md).

- **FND-156 hosted promotion pin slice 3 (2026-12-10):** Pinned `symbolic-worlds.json` SHA for hosted compare; `promotionAuthorized` remains false. See [engineering slice](assurance/FND156_SLICE3_HOSTED_PROMOTION_PIN.md).

- **Closed FND-137, FND-138, FND-139, and FND-140 for delivered engineering scope (2026-12-08, owner sign-off):** Change-driven revalidation index and trusted writer handoff (**FND-137**), durable lifecycle validity + disposition suppression routing (**FND-138**), reconsideration episodes + inspect/pre-commit/pre-finalize suppression (**FND-139**), offline receipts + live suppression path on inspect/disposition (**FND-140**) ([#10290](https://github.com/joefrancisGA/ArchLucid/pull/10290), [#10293](https://github.com/joefrancisGA/ArchLucid/pull/10293), [#10310](https://github.com/joefrancisGA/ArchLucid/pull/10310)). Closeouts: [FND137](assurance/FND137_ENGINEERING_CLOSEOUT.md), [FND138](assurance/FND138_ENGINEERING_CLOSEOUT.md), [FND139](assurance/FND139_ENGINEERING_CLOSEOUT.md), [FND140](assurance/FND140_ENGINEERING_CLOSEOUT.md). Owner remainder → **G-ASSURANCE-46** (staging promotion receipts), **G-ASSURANCE-31** (authorized customer notices for FND-139). Rows removed from the active Critical queue.

- **Reconciled stale Critical table rows for FND-138 and FND-139 (2026-12-09):** Engineering closeouts and the 2026-12-08 changelog above already recorded closure; duplicate `| FND-138 |` / `| FND-139 |` table lines removed. GTM remains **G-ASSURANCE-46** / **G-ASSURANCE-31** only.

- **Closed FND-136 for delivered engineering scope (2026-12-08):** Versioned conditional-approval basis, append-only SQL history, governance read projection and `GET …/conditional-approval-history`, evaluator mapping seam. [Engineering closeout](assurance/FND136_ENGINEERING_CLOSEOUT.md). Publisher activation and product receipts → **FND-137–140**. Row removed from the active Critical queue.

- **Closed FND-118, FND-122, FND-134, and FND-135 engineering rows (2026-12-07):** Agent/offline assurance slices are on `master` with [FND118](assurance/FND118_ENGINEERING_CLOSEOUT.md), [FND122](assurance/FND122_ENGINEERING_CLOSEOUT.md), [FND134](assurance/FND134_ENGINEERING_CLOSEOUT.md), and [FND135](assurance/FND135_ENGINEERING_CLOSEOUT.md) closeouts. Consolidated temporal CI: `fnd134-fnd135-offline-assurance.yml`; FND-134 mounted SQL case added to focused API SQL. Owner remainder → **G-ASSURANCE-22** (FND-118 production collection), **G-ASSURANCE-23** (FND-122 live rehearsal/custodian), **G-ASSURANCE-27** / **G-ASSURANCE-28** (temporal lifecycle + product receipts). These rows are removed from the active Critical queue.

- **Closed FND-163 for the test-integrity review procedure (2026-12-03):** [#8328](https://github.com/joefrancisGA/ArchLucid/pull/8328) delivered the [canonical cross-agent procedure](engineering/AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md#23-mandatory-test-integrity-and-regression-preservation) and its [always-applied Cursor rule](../.cursor/rules/Test-Integrity-Regression-Preservation.mdc). All eight [local policy checks](../scripts/ci/tests/test_test_integrity_governance.py) passed against [pinned master](https://github.com/joefrancisGA/ArchLucid/commit/fafd5d43d8bc47679ddf88a989a1ea4636b470bc), covering ten review examples and negative controls for a weakened assertion and a disabled rule. This closes the procedural requirement in TG-AUD-01. Formal per-id engineering closeout: [FND163_ENGINEERING_CLOSEOUT.md](assurance/FND163_ENGINEERING_CLOSEOUT.md) (**2026-12-10**). Advisory diff reporting is engineering-closed under **FND-165** ([closeout](assurance/FND165_ENGINEERING_CLOSEOUT.md)); registered-oracle traceability is engineering-closed under **FND-171** ([closeout](assurance/FND171_ENGINEERING_CLOSEOUT.md)).

- **Closed FND-166 for registered Critical regression evidence (2026-12-03):** [#8316](https://github.com/joefrancisGA/ArchLucid/pull/8316), [#8582](https://github.com/joefrancisGA/ArchLucid/pull/8582), and [#8589](https://github.com/joefrancisGA/ArchLucid/pull/8589) delivered the [digest-bound intake and bounded isolated replay](assurance/AUTOMATIC_REGRESSION_POLICY.md#critical-defect-intake-and-ci). The [hosted sample](https://github.com/joefrancisGA/ArchLucid/actions/runs/46427528270/job/141878257776) replayed two ledger validation defects and one exact in-memory product regression. All three [hosted receipts](https://github.com/joefrancisGA/ArchLucid/actions/runs/46427528270/artifacts/15381567860) match [pinned master](https://github.com/joefrancisGA/ArchLucid/commit/2b66c9a549b9c016d41f2d230da1e4043009ff77) byte for byte. The 22 relevant inputs match the hosted revision, 44 focused local checks passed, and both pinned validator red/green outcomes were reproduced locally. This closes the registered intake and supported adapters, not universal or historical defect coverage. Legacy sampling and ratchets remain unchanged.

- **Closed FND-164 for delivered engineering scope (2026-12-10):** Scoped **PersistenceCoordination** mutation evidence and denominator honesty ([engineering closeout](assurance/FND164_ENGINEERING_CLOSEOUT.md); canonical hosted replay in [`MUTATION_TESTING_STRYKER.md`](library/MUTATION_TESTING_STRYKER.md#fnd-164-persistencecoordination-closeout)). Thresholds and committed baseline unchanged.

- **Reconciled FND-164:** Closed at the verified scoring, evidence validation, and PersistenceCoordination scope. The [target closeout](library/MUTATION_TESTING_STRYKER.md#fnd-164-persistencecoordination-closeout) records separate score and assertion-kill rates, the exact hosted artifact replay, and unchanged thresholds. Differential dispatch and matrix inventory → **FND-169** (closed 2026-12-09).

- **Reconciled TB-883 (2026-11-30):** Closed engineering tracking for the shipped Graph-RAG ablation tooling. Reassessment on real pilot evidence is tracked under [G-REAL-06](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution); the pilot status is unchanged.

- **Reconciled TB-686 (2026-11-30): Evaluated, not adopted.** Removed from the active Medium QA queue. The [offline chunking comparison](quality/TB686_CHUNKING_COMPARISON.md) found 25/36 top-five evidence hits for structure-aware chunking versus 24/36 for simple chunking, below the predefined improvement bar. Simple remains the default and the structure-aware option remains available. Reopen only if a representative staging comparison shows a meaningful gain without material regression. TB-595 is unchanged.

- **Transferred TB-872 staging verification (2026-11-30):** Removed the duplicate rows from the active technical queue. The outstanding two-tenant staging evidence is tracked as [G-OPS-03](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). The runtime changes are tracked separately in [PR #8642](https://github.com/joefrancisGA/ArchLucid/pull/8642). This transfer does not certify hosted readiness or clear the TB-873 dependency.

- **Transferred TB-688 live validation (2026-11-30):** Removed from the active technical queue. The bounded fixed-prompt comparison harness and runbook are tracked separately in [PR #8671](https://github.com/joefrancisGA/ArchLucid/pull/8671). The outstanding live comparison and report are tracked as [G-OPS-05](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). This transfer preserves the V2 deferral and does not record a completed live run or model promotion.

- **Transferred TB-690 fine-tuning activation readiness (2026-11-30):** Removed from the active technical queue. The owner decision and required evidence are tracked as [G-OPS-06](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). Fine-tuning remains deferred for V2 and off by default. Tenant opt-in, the signed addendum, corpus and cohort readiness, and the existing promotion gate are unchanged.

- **Transferred TB-2108 managed engine decision (2026-11-30):** Removed the V2 item from the active technical queue. The decision on whether to sponsor a first managed completion engine beyond Azure OpenAI is tracked as [G-OPS-07](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution). The [ADR 0065](architecture/adrs/0065-curated-multi-engine-model-catalog.md) prerequisites and sequencing remain unchanged. No adapter was implemented or enabled, and **TB-873** remains separate.

- **Reconciled TB-876 (2026-11-30):** The [source backlog](library/TECH_BACKLOG.md#tb-876--customer-controlled-tier-1-awsgcp-inventory-zip-p1--done-2026-07-21) records the Tier 1 feature as shipped. This closeout repaired the AWS/GCP customer-run packagers so they preserve resource-array shape, verify requested collection scope, and do not publish a new ZIP on failed or incomplete collection. The existing upload routes and schema remain unchanged. [Customer scope and limits](library/customer-facing/CLOUD_CONNECTIONS.md#choose-your-cloud-platform).

- **Reconciled TB-877 (2026-11-30): Implemented, off by default.** Removed from the active High QA queue. Graph community detection, summarization and indexing are present, and [PR #1990](https://github.com/joefrancisGA/ArchLucid/pull/1990) added gated Premium Insight Generator use. No flag was changed. The [TB-883 evaluation](quality/rag-live-model-faithfulness-summary.md#graph-rag-ablation-tb-883) isolates neighbor expansion and does not establish community-summary uplift. Any future comparison should isolate community summaries and use the existing [G-REAL-06 pilot follow-up](go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution); no hosted or buyer-facing validation is claimed.

- **Closed FND-097 for delivered historical replay and independent claim assurance (2026-12-02):** [#8413](https://github.com/joefrancisGA/ArchLucid/pull/8413), [#8617](https://github.com/joefrancisGA/ArchLucid/pull/8617), and [#8967](https://github.com/joefrancisGA/ArchLucid/pull/8967) shipped the separated reconstruction, provider-disabled replay, and independent claim checks. The [hosted job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46974715973) passed 132 cases with no failures or skips. Its six persisted receipts cover intact, missing, and tampered inputs across both products. See the [verified scope and evidence](assurance/FND097_INDEPENDENT_HISTORICAL_ASSURANCE.md#hosted-verification-and-closeout). This does not establish general historical reproducibility, production custody or readiness, or end-to-end reachability.

## Triage and execution policy

1. Verify status and acceptance criteria on current master/RC48 before starting an inherited row; close or remove it from this active backlog if already delivered.
2. Address verified Immediate and Critical release blockers first. Within a priority, QA & stabilization precedes release readiness, which precedes 2.0 foundations.
3. 1.0 must satisfy CI, security, defect evidence, installation, demo, documentation, and onboarding gates.
4. 2.0 work is primarily **contracts, ADRs, schemas, extension points and disabled-by-default scaffolding**. No untested active autonomous production module enters 1.0.
5. Avoid duplicate effort; prefer small, measurable slices. Suggested effort heuristic: 65% QA, 25% release, 10% foundations, revisited as evidence changes.

## Priority counts

| Priority | QA & stabilization | Release readiness | 2.0 foundations | Total |
| --- | ---: | ---: | ---: | ---: |
| Immediate | 0 | 0 | 0 | 0 |
| Critical | 25 | 0 | 0 | 25 |
| High | 264 | 136 | 0 | 400 |
| Medium | 15 | 2 | 9 | 26 |
| Low | 0 | 0 | 59 | 59 |

## Ordered active backlog

Each section is ordered **QA → release readiness → 2.0 foundations**. Within each workstream, inherited IDs retain traceability; order is a proposed triage sequence, not a validated dependency graph.

### Immediate

#### QA & stabilization (0)

No reproducible Immediate blockers are listed. This is not a full release-gate result.

### Critical

#### QA & stabilization (0)

No Critical FND rows remain after the 2026-12-09 systemic-remediation wave closeouts (**FND-142**–**FND-145**, **FND-151**–**FND-156**, **FND-173**–**FND-176**, **FND-181**–**FND-184**). Long-form program remainders are tracked in the engineering closeout docs linked from the changelog bullets above.

### High

#### QA & stabilization (258)

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| TB-891 | Showcase render-mode telemetry | TECH_BACKLOG_OPEN.md; Traceability P1 **V1** |
| TB-899 | Quick Scan cost telemetry, dashboards, reconciliation, alerts | TECH_BACKLOG_OPEN.md; Operability P1 **V1** |
| TB-931 | Typed columns for hot scalars from JSON | TECH_BACKLOG_OPEN.md; Performance P2 **V1** — after **TB-929** inventory |
| TB-1121 | Anti-security-review-ready-without-musts honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1120**; pairs **M-192** |
| TB-1123 | Anti-RLS-as-live / workspace-boundary / crypto-Search honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1122**; pairs **M-194** |
| TB-1137 | Governance setup checklist visual design | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1135** |
| TB-1138 | Governance setup foundation panel vs progress dedupe | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1137** |
| TB-1141 | Cloud provider summary cards — single primary CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1139** |
| TB-1143 | Cloud connections empty/not-configured — suppress zero theater | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1141** |
| TB-1145 | Anti-SOC2-certified / pen-test-in-flight / almost-attested honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1144**; pairs **M-196** |
| TB-1148 | Jira not-configured message dedupe | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1146** |
| TB-1156 | Dual ManifestHash / GoldenManifestFingerprint + projection evolution contract | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA hasher Q; GTM **M-198**/**M-199** |
| TB-1157 | Production ManifestHashService deliberate re-lock CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1156**; pairs **M-198** |
| TB-1161 | ServiceNow not-configured dead end — guided admin CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/servicenow` ~50/100 |
| TB-1165 | ServiceNow empty composition — setup progress drives primary story | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1161**/**TB-1164** |
| TB-1171 | ServiceNow page title — show nav icon via PageHeading | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner ServiceNow icon gap 2026-07-25 |
| TB-1172 | Golden-cohort re-lock vs rubber-stamp + never-re-lockable invariants contract | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA cohort re-lock Q; GTM **M-201**/**M-202** |
| TB-1173 | Anti-rubber-stamp cohort re-lock / unexplained mass SHA rewrite honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1172**; pairs **M-201** |
| TB-1174 | Teams not-configured — StatusTag + guided next step | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/teams` ~60/100 |
| TB-1176 | Teams CTA hierarchy — Validate → Test → Save + disabled-test reason | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1174** |
| TB-1177 | Teams operator spacing density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1174**; cf. **TB-1170** |
| TB-1180 | Recycle bin retention transparency — actual window + purge date | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1179**; API + UI |
| TB-1181 | Recycle bin discoverability — unbury entry from Technical details | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1179** |
| TB-1182 | Recycle bin status presentation + operator density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1180** |
| TB-1183 | Teams page — remove Slack notifications cross-link | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/teams` 2026-07-25; with **TB-1178** |
| TB-1185 | Slack page — remove Teams notifications cross-link | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/slack` ~57/100; parity **TB-1183** |
| TB-1186 | Slack not-configured — StatusTag + guided next step | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1185** |
| TB-1188 | Slack help/readiness link dedupe (header vs aside) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1185**/**TB-1187** |
| TB-1189 | Slack operator spacing density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1185**; cf. **TB-1177** |
| TB-1190 | Slack CTA hierarchy — Test → Save on add form | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1186** |
| TB-1191 | Webhooks page — remove Jira/ServiceNow/Teams/Slack cross-link strip | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/webhooks` ~56/100; parity **TB-1183**/**TB-1185** |
| TB-1192 | Webhooks not-configured — StatusTag + guided next step | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1191** |
| TB-1194 | Webhooks operator spacing density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1191**; cf. **TB-1177**/**TB-1189** |
| TB-1195 | Webhooks empty composition — suppress zero theater | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1192** |
| TB-1196 | Agent→decisioning Real-variance isolation contract (typed proposals only) | TECH_BACKLOG_OPEN.md; AI/Agent readiness P1 **V1** — PA Q3 agent/decisioning; GTM **M-203**/**M-204** |
| TB-1197 | Anti-unvalidated-proposal-overlay / prose-into-governance honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1196**; pairs **M-203** |
| TB-1200 | Settings hub — remove Recent changes empty theater | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1199** |
| TB-1201 | Settings hub — PageHeading icon + PageContextualHelpButton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1198**; parity **TB-1184** |
| TB-1202 | Settings hub — section nav same-page jumps as links | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — a11y baseline; with **TB-1201** |
| TB-1204 | Post-strangler residual coupling hunt + discipline-test retirement criteria | TECH_BACKLOG_OPEN.md; Architectural integrity P1 **V1** — PA Q4; GTM **M-205**/**M-206** |
| TB-1205 | Anti-delete-pins-as-complete / soft-bridge-as-dual-storage honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1204**; pairs **M-205** |
| TB-1210 | Users & roles — Operator vs Architect vocabulary honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — owner `/administration/settings/users` ~49/100 |
| TB-1212 | Users & roles — breadcrumb/nav title consistency | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1210** |
| TB-1213 | Users & roles API keys tab — dedicated empty + primary CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1211** |
| TB-1214 | Users & invitations — empty composition / guided next step | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1211** |
| TB-1215 | Users & roles — PageContextualHelpButton at top | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1210**; parity **TB-1184** |
| TB-1216 | AI usage — Administration vs Settings wayfinding (breadcrumb / URL honesty) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/administration/settings/ai-usage` ~51/100; TB-404 |
| TB-1218 | AI usage — PageHeading icon + PageContextualHelpButton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1216**; parity **TB-1184** |
| TB-1219 | AI usage — dedupe Edit budget / budget-control CTAs | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1216** |
| TB-1222 | Anti-all-findings-evidence-grounded / empty-EvidenceRefs-as-proof honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1221**; pairs **M-207** |
| TB-1223 | Security & Trust — Administration vs Settings wayfinding (breadcrumb / URL honesty) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/administration/settings/security-trust` ~53/100; TB-404; with **TB-1216** |
| TB-1224 | Security & Trust — collapse triple intro into one hero | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1223** |
| TB-1225 | Security & Trust — PageHeading icon + PageContextualHelpButton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1224**; parity **TB-1184** |
| TB-1226 | Security & Trust — Available-now primary CTA hierarchy | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1224** |
| TB-1227 | Security & Trust — dedupe security@ contact CTAs | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1223** |
| TB-1228 | Faithfulness/support-ratio scoring lane positioning contract | TECH_BACKLOG_OPEN.md; AI/Agent readiness P1 **V1** — PA Q6; GTM **M-209**/**M-210** |
| TB-1229 | Anti-faithfulness-as-commit-gate / support-ratio-as-legal-truth honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1228**; pairs **M-209** |
| TB-1230 | Shared hallucination defense plane (anti mode-fork) contract | TECH_BACKLOG_OPEN.md; AI/Agent readiness P1 **V1** — PA Q7; GTM **M-211**/**M-212** |
| TB-1231 | Anti-Simulator-safe-equals-Real / forked-defense-stack honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1230**; pairs **M-211** |
| TB-1232 | Tenant DiD erosion modes + enforcement-beyond-predicates contract | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA Q8; GTM **M-213**/**M-214** |
| TB-1233 | Anti-WHERE-TenantId-equals-isolation / ARCH-alone-proves / RLS-as-beyond-predicate honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1232**; pairs **M-213** |
| TB-1244 | Azure workload privilege-escalation seam matrix (SQL bootstrap vs runtime MI) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA Q9; GTM **M-215**/**M-216** |
| TB-1244 | Azure workload privilege-escalation seam matrix (SQL bootstrap vs runtime MI) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA Q9; GTM **M-215**/**M-216** |
| TB-1245 | Anti-least-privilege-while-db_owner-colocated / PE-equals-private / AOAI-Contributor honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1244**; pairs **M-215** |
| TB-1245 | Anti-least-privilege-while-db_owner-colocated / PE-equals-private / AOAI-Contributor honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1244**; pairs **M-215** |
| TB-1248 | Engineering troubleshooting — align route slug with page title | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1246** |
| TB-1256 | Procurement FAQ — diligence CTA chrome (trust / pack / DPA) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1253** |
| TB-1257 | Procurement FAQ — in-app-only link map + shorten SSO answer | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1253**; pairs **TB-1254** |
| TB-1259 | Starting/review guide — wizard companion CTA to `/reviews/new` | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1258** |
| TB-1261 | Starting/review guide — unify empty-state / alias / search discovery | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — empty-state still dirty-blocked; aliases shipped with **TB-1258** |
| TB-1262 | Starting/review guide — collapse Related guides density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1259** |
| TB-1263 | Dapper/DDL/satellite dual-write breakdown signals + pre-ORM strategy ladder contract | TECH_BACKLOG_OPEN.md; Maintainability P1 **V1** — PA Q11; GTM **M-219**/**M-220** |
| TB-1264 | Anti-EF-fixes-tenancy-immutability-perf / ORM-under-duress honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1263**; pairs **M-219** |
| TB-1270 | Concurrent execute + idempotent commit race resolution contract | TECH_BACKLOG_OPEN.md; Data consistency P1 **V1** — PA Q12; GTM **M-221**/**M-222** |
| TB-1271 | Anti-exactly-once-commit / silent-double-package / retry-never-spends honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1270**; pairs **M-221** |
| TB-1273 | Integration DLQ — align H1/nav to Failed integration messages | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1272** |
| TB-1274 | Integration DLQ — EnterpriseTable + review deep links; quiet UUIDs | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1272**; TB-117 parity |
| TB-1275 | Integration DLQ — empty/error/loading polish + operator density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1274** |
| TB-1276 | Integration DLQ — mutation CTA hierarchy + Dialog confirm + filters | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1272** |
| TB-1277 | GoldenManifest content-schema evolution contract (tolerant readers primary) | TECH_BACKLOG_OPEN.md; Data consistency P1 **V1** — PA Q13; GTM **M-223**/**M-224** |
| TB-1278 | Anti-schema-column-as-readability / dual-write-upgrades-history / rewrite-sealed honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1277**; pairs **M-223** |
| TB-1281 | `/see-it` — first-viewport hero budget | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1279** |
| TB-1285 | Security & Trust — StatusTag for Available now / Under NDA / Roadmap | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1284**; TB-116 parity |
| TB-1286 | Security & Trust — operator density + badge-legend StatusTag samples | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1285** |
| TB-1288 | Anti-gates-alone-FinOps / call-site-reserve-enough / direct-SDK-bypass honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1287**; pairs **M-225** |
| TB-1290 | Recycle bin — Dialog confirm before Restore | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1289** |
| TB-1291 | Recycle bin — OperatorEmptyState + loading notice | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1182** |
| TB-1292 | Fine-tuning promotion decision record (code-rollback-grade audit) contract | TECH_BACKLOG_OPEN.md; Traceability P1 **V1** — PA Q15; GTM **M-227**/**M-228** |
| TB-1293 | Anti-ratio-only-promote / silent-model-swap / rollback-without-record honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1292**; pairs **M-227** |
| TB-1294 | `/welcome` — first-viewport hero budget | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner welcome ~50/100; traffic **WXX**; complements **M-09** |
| TB-1303 | `/why` — collapse triple comparison density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1301** |
| TB-1308 | `/why-archlucid` — purge eng metric hints + repo doc footer | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1306**; parity **TB-1297**/**TB-1254** |
| TB-1309 | `/why-archlucid` — primary CTA to sample architecture package | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1306** |
| TB-1311 | First async-orchestration forcing workload + run state machine freeze (commit-safe) | TECH_BACKLOG_OPEN.md; Architectural integrity P1 **V1** — PA 2026-07-26 async/DTF; GTM **M-231**/**M-232** |
| TB-1312 | Anti-everything-in-process / DTF-required-for-V1 / commit-inside-orchestrator honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1311**; pairs **M-231** |
| TB-1313 | `/auth/session-expired` — brand + h1 + document title | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner session-expired ~59/100; traffic **ASU** |
| TB-1314 | `/auth/session-expired` — Suspense + loading fallback (callback parity) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1313** |
| TB-1315 | `/auth/session-expired` — safe secondary exit (no auth-bounce `/`) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1313** |
| TB-1316 | `/auth/session-expired` — AuthErrorPanel recovery honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1313** |
| TB-1317 | Container Apps Terraform drift escape classes + provably authoritative state | TECH_BACKLOG_OPEN.md; Deployability P1 **V1** — PA 2026-07-26 CA/IaC; GTM **M-233**/**M-234** |
| TB-1318 | Anti-TF-state-is-SoT-with-silent-ignores / portal-scale-undetected honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1317**; pairs **M-233** |
| TB-1324 | Policy-pack / rule-set evaluation hybrid (versioned data plane + compiled interpreter) | TECH_BACKLOG_OPEN.md; Architectural integrity P1 **V1** — PA Q19 packs×frameworks; GTM **M-235**/**M-236** |
| TB-1325 | Anti-compile-each-pack-engine / Turing-pack-DSL / pack-equals-cert honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1324**; pairs **M-235** |
| TB-1332 | `/help/first-architecture-review` — sample review CTA Claims/universe label honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1331**; pairs **TB-1028**/**TB-1283** |
| TB-1333 | `/help/first-architecture-review` — stepper pending chrome | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1331**; extends **TB-1042** |
| TB-1334 | `/help/first-architecture-review` — post-stepper density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1331**; extends **TB-1043** |
| TB-1335 | `/help/first-architecture-review` — related-guides IA canonicalize | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1331**; pairs **TB-1258** |
| TB-1336 | 100× review-volume fail-first order + option-preserving capacity ledger | TECH_BACKLOG_OPEN.md; Scalability P1 **V1** — PA Q20 100× reviews; GTM **M-237**/**M-238** |
| TB-1337 | Anti-SQL-fails-first-at-100x / premature-blob-or-DTF / replicas-fix-TPM honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1336**; pairs **M-237** |
| TB-1394 | `/help/repeat-review-loop` — specialty second-review companion + Compare CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner HRX ~40/100; traffic **HRX** |
| TB-1415 | Anti-bare-HelpTopicMarkdownView / ungated-technical-doc honesty CI + ≤~50 inventory | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1414**; pairs **M-251** |
| TB-1416 | INV-001 / decide-once / committed-manifest PA triad challenge matrix | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA decide triad; GTM **M-253**/**M-254** |
| TB-1423 | Deployment status — StatusTag/overall pill honesty (StatusPill → design-system) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1422**; pairs **TB-116**/**TB-1285** |
| TB-1426 | Deployment status — related-links external honesty + BUILD_ID chrome soften | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1422** |
| TB-1447 | Architectures list — drafts vs packages title hierarchy honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1446**; pairs **TB-1026**/**TB-1400** |
| TB-1448 | Architectures list — browser-local registry honesty (not tenant inventory theater) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1446** |
| TB-1449 | Architectures list — first-viewport density (disclosure + helper + empty) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1446** |
| TB-1450 | Architectures list — loading hydrate + row density (EnterpriseTable / scan) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1446**; pairs **TB-117** |
| TB-1451 | `/architectures/[id]` — PageHeading H1 + fix metadata title (not Create architecture) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner ARA ~55/100; traffic **ARA** |
| TB-1452 | Architecture draft workspace — StatusTag honesty (not always Status: draft) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1451**; pairs **TB-116** |
| TB-1453 | Architecture draft workspace — loading/error polish + Architectures list wayfinding | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1451**; pairs **TB-1450** |
| TB-1454 | Architecture draft workspace — first-viewport density (lead + disclosure + alternatives) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1451**; pairs **TB-1449** |
| TB-1455 | Architecture draft workspace — Save vs autosave CTA hierarchy honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1451** |
| TB-1458 | `/architectures/new` — PageHeading H1 + PageContextualHelpButton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner ARN ~58/100; traffic **ARN** |
| TB-1459 | Architecture creation bootstrap — browser-local recent-drafts honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1458**; pairs **TB-1448** |
| TB-1460 | Architecture creation bootstrap — autosave reassurance only when true | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1458** |
| TB-1461 | Architecture creation bootstrap — Create vs Start new / resume title hierarchy | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1458**; pairs **TB-1447** |
| TB-1462 | Architecture creation bootstrap — resume-first viewport when drafts exist | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1458** |
| TB-1479 | Alert rules Rules tab — empty `gap-8` list+create+preview two-col | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1477**; pairs **TB-936** |
| TB-1484 | Compliance journey — ISR `revalidate=300` + surface test id | TECH_BACKLOG_OPEN.md; Performance/testability P2 **V1** — with **TB-1483**; pairs **TB-567** |
| TB-1554 | Operator EmptyState → Compact migration inventory (dense hubs) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1552** |
| TB-1556 | Vitest — Compact empty on allowlist + ban empty-theater stacks | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1553**–**TB-1555**; pairs **TB-1482** |
| TB-1574 | Live preview/readiness rails — hide or stack when empty/sparse | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1572**; coordinate **TB-1478**/**TB-1479** |
| TB-1576 | Vitest — side-rail kind allowlist + ban teaching/static two-col on empty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1573**–**TB-1575**; pairs **TB-1482** / **TB-1556** |
| TB-1580 | Composite alert rules — design-system fields + Create Button | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1579** |
| TB-1582 | Composite alert rules — empty/form first-viewport | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1579** |
| TB-1583 | Composite alert rules — hide reserved reopen-delta + loading skeleton | TECH_BACKLOG_OPEN.md; Trustworthiness/adoption P1 **V1** — with **TB-1579** |
| TB-1585 | Alert rules Conditions — collapse dual lead | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1584** |
| TB-1586 | Alert rules Conditions — Create `variant="primary"` + one primary CTA locus | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1584** |
| TB-1588 | Alert rules Conditions — design-system Select + list loading skeleton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1584** |
| TB-1590 | Alert simulation/tuning — design-system fields + primary Simulate/Recommend | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1589** |
| TB-1591 | Alert simulation — human nested sub-tab labels | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1589** |
| TB-1593 | Alert tuning — score-breakdown operator honesty + dual lead/rank density | TECH_BACKLOG_OPEN.md; Trustworthiness / adoption P1 **V1** — with **TB-1589** |
| TB-1597 | Alerts inbox — suppress summary zero-theater when empty/no rules | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1594** |
| TB-1598 | Alerts inbox — empty CTA `projectId=default` honesty + list loading skeleton | TECH_BACKLOG_OPEN.md; Trustworthiness/adoption P1 **V1** — with **TB-1594** |
| TB-1613 | Admin diagnostics — inbound label honesty + doc-href map | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1609** |
| TB-1619 | `/help/azure-boards` specialty integration companion + Open Azure Boards CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HAZ ~51/100 |
| TB-1624 | Customer policy-pack rule sandbox / commit pin / blast-radius claim map | TECH_BACKLOG_OPEN.md; Architectural integrity P1 **V1** — PA pack extensibility Q; GTM **M-298**/**M-299**; see `POLICY_PACK_CUSTOMER_RULE_SANDBOX_PIN_BLAST_RADIUS_CLAIM_MAP.md`; orchestrates **TB-1324** |
| TB-1625 | Anti-WASM-rule-sandbox / anti-pack-RCE / anti-platform-wide-degrade honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1624**; pairs **M-298** |
| TB-1626 | `/help/azure-permissions` first-viewport Configure/Verify primary CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HEA ~63/100 |
| TB-1636 | `/help/comparison-replay` specialty guide + Open Compare CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — CO ~48 |
| TB-1647 | Advisory schedules + Alert rules — card stacks → EnterpriseTable (or justified entity-summary) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1646**; pairs **TB-1477**/**TB-1479** |
| TB-1648 | Slack + Webhooks — unify destination inventory on EnterpriseTable | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1646**; pairs **TB-1185**/**TB-1191** |
| TB-1649 | Inventory honesty + action budget + raw-table migrate inventory | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1646**; Recurrence/Digests/Reviews/artifacts/users |
| TB-1650 | Vitest — EnterpriseTable allowlist + ban inventing card/raw inventory | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1647**–**TB-1649**; pairs **TB-1556** / **TB-1576** |
| TB-1663 | Alert rules hub — migrate hand-rolled folder tabs onto shared Tabs | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1661**; pairs **TB-1584**/**TB-1589** (do not reopen content UX) |
| TB-1669 | Integrations + topic-map/registry completeness for remaining nav surfaces | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1666**; coordinate **TB-1139**/**TB-1184**–**TB-1195** |
| TB-1670 | Vitest — PageContextualHelpButton allowlist + non-null topic guard | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1667**–**TB-1669** |
| TB-1672 | Compare + provenance — bare body/outline links → OPERATOR_LINK | TECH_BACKLOG_OPEN.md; Accessibility P1 **V1** — with **TB-1671** |
| TB-1674 | Finding badges + secondary surfaces — StatusTag-as-link cue + export/ID/pinned inventory | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1671** |
| TB-1696 | `/help/integration-readiness` specialty guide + Open readiness CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HEI ~50 |
| TB-1711 | `/help/path-chooser` specialty next-step chooser | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HPX ~35 |
| TB-1731 | `/help/prior-manifest-retrieval` specialty Ask-memory guide + Open Ask CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HEP ~50 |
| TB-1756 | `/integrations/azure-boards` operator density / whitespace after TB-1151 pack | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — IAZ ~38 |
| TB-1757 | Azure Boards aside — setup chip StatusTag parity | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1756** |
| TB-1758 | Azure Boards — load skeleton / partial-refresh honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1756** |
| TB-1760 | Azure Boards Vitest — Promise.all isolation + loadError sanitize guard | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1756** |
| TB-1761 | `/integrations/cloud-connections/aws` Azure-parity guided connect wizard | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — INC ~44 |
| TB-1762 | AWS cloud detail — live Validate + Recent activity (replace stubs) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1761** |
| TB-1763 | AWS cloud detail — Tier 2 / hosted-poll jargon purge in errors | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1761** |
| TB-1764 | AWS cloud detail — empty/connected single primary CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1761** |
| TB-1766 | `/integrations/cloud-connections/azure` Tier/hosted-pull jargon purge | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — INZ ~72 |
| TB-1767 | Azure cloud detail — collapse or wire Validate + Recent activity stubs | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1766** |
| TB-1769 | Azure cloud detail — hydrate saved connection + disconnect/re-validate CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1766** |
| TB-1770 | Azure cloud detail — Vitest banned jargon + no stub Validate/Activity | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1766** |
| TB-1772 | GCP cloud detail — Azure-parity guided connect wizard | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1771** |
| TB-1782 | Atlassian OAuth callback — brand shell + loading honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1781** |
| TB-1785 | Atlassian OAuth callback — Vitest success/fail/cancel states | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1781** |
| TB-1788 | Recommendation-learning ops — Load persisted vs Refresh toolbar honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1786** |
| TB-1789 | Recommendation-learning ops — enterprise chrome (header/StatusTag/EnterpriseTable) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1786** |
| TB-1790 | Recommendation-learning ops — Vitest preview/rebuild/rollback + Execute gate | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1786** |
| TB-1812 | `/patterns/[patternKey]` — contextual peer-compare (not hard-coded BFF) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1811** |
| TB-1815 | `/patterns/[patternKey]` — CTA hierarchy + Vitest anti-regress | TECH_BACKLOG_OPEN.md; Adoption friction P2 **V1** — with **TB-1811** |
| TB-1830 | Evidence-trace Vitest anti-regress + pair **TB-987** stickiness honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1826** |
| TB-1835 | archTab Activity — Vitest dual-param + panel orientation guards | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1831** |
| TB-1836 | Traffic honesty — `archTab=clarifications` create-home only | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — REC ~44 |
| TB-1840 | Clarifications tab — Vitest CTA + badge + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1836** |
| TB-1841 | Traffic honesty — `archTab=diagram` create-home only | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — RED ~50 |
| TB-1842 | Diagram tab clarify CTA must be run-scoped (not bare new create) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1841** |
| TB-1843 | Diagram insufficient/empty orientation + next clarify step | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1841** |
| TB-1845 | Diagram tab — Vitest CTA + insufficient + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1841** |
| TB-1846 | Traffic honesty — `archTab=evidence` create-home only | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — REE ~46 |
| TB-1847 | Create-home Evidence — orientation + uploaded inventory (not upload-only) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1846** |
| TB-1848 | Create-home Evidence — cross-link Diagram as supporting evidence | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1846** |
| TB-1849 | Evidence tab chrome — Capture/Add naming + card density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1846** |
| TB-1850 | Evidence tab — Vitest orientation + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1846** |
| TB-1851 | Traffic honesty — `archTab=findings` create-home only | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — REF ~48 |
| TB-1852 | Create-home Findings — pre-commit assessment orientation | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1851** |
| TB-1853 | Create-home Findings empty when assessment incomplete | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1851** |
| TB-1855 | Findings tab — Vitest orientation + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1851** |
| TB-1861 | Traffic honesty — `archTab=overview` create-home only | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — REO ~55 |
| TB-1863 | Overview vs Clarifications — Still needed dedupe | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1861** |
| TB-1864 | Overview empty structured-sections orientation | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1861** |
| TB-1865 | Overview tab — Vitest CTA + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1861** |
| TB-1866 | Traffic honesty — `path=detailed` is Templates and imports tab | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — REN ~48 |
| TB-1867 | `/reviews/new` path tabs must sync `?path=` in the URL | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1866** |
| TB-1868 | Detailed path — label/hint vs full-wizard density honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1866** |
| TB-1869 | Detailed path — nested page-container / dual-chrome cleanup | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1866** |
| TB-1870 | Detailed path — Vitest URL sync + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1866** |
| TB-1873 | Quick start vs legacy `QuickReviewWizard` dual-surface honesty | TECH_BACKLOG_OPEN.md; Maintainability P1 **V1** — with **TB-1871** |
| TB-1874 | Quick start Card chrome / first-viewport density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1871** |
| TB-1875 | Quick start — Vitest URL sync + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1871** |
| TB-1876 | Traffic honesty — `path=guided-intake` is Guided intake tab | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — ENE ~56 |
| TB-1877 | Guided intake — execute URL `path` sync with **TB-1867** | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1876** |
| TB-1879 | Guided intake Card / colored-banner density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1876** |
| TB-1880 | Guided intake — Vitest URL sync + jargon + traffic honesty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1876** |
| TB-1881 | Account security — title/scope honesty (sign-in methods, not SSO suite) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SEA ~52 |
| TB-1883 | Account security — in-page remove confirm + blocked-remove reason | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1881** |
| TB-1885 | Account security — Vitest scope + busy + remove + empty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1881** |
| TB-1891 | Sign-in domains — humanize verificationStatus / enforcementMode enums | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SAU ~48 |
| TB-1893 | Sign-in domains — in-page confirm for enable enforcement + recovery remove | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1891** |
| TB-1895 | Sign-in domains — Vitest enum labels + busy + confirms + empty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1891** |
| TB-1899 | Internal developer tools — Authority/ReadAuthority + internal-shell discovery honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1896** |
| TB-1906 | Identity diagnostics — shell subtitle/intro not Configure job | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SEI ~47 |
| TB-1907 | Identity diagnostics — StatusTag + humanize probe statuses | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1906**; pairs **TB-116** |
| TB-1908 | Identity diagnostics — collapse triple intro + strip Card density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1906** |
| TB-1909 | Identity diagnostics — loading/empty when strips not yet loaded | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1906** |
| TB-1910 | Identity diagnostics — Vitest shell honesty + StatusTag + loading | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1906** |
| TB-1911 | OIDC/JWT tab — title honesty (status/review, not in-page configuration) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SOI ~44 |
| TB-1912 | OIDC/JWT tab — shell Configure subtitle override with **TB-1906** | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1911** |
| TB-1913 | OIDC/JWT tab — StatusTag for discovery status | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1911** |
| TB-1914 | OIDC/JWT tab — loading/empty + CTA hierarchy (wizard vs diagnostics) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1911** |
| TB-1915 | OIDC/JWT tab — Vitest title + shell + StatusTag + loading | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1911** |
| TB-1916 | Role mapping tab — status-hub honesty (not in-page editor) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SEO ~43 |
| TB-1917 | Role mapping tab — shell Configure + duplicate intro/helper with **TB-1906** | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1916** |
| TB-1918 | Role mapping tab — StatusTag + illustrative example-group honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1916** |
| TB-1919 | Role mapping tab — protocol-aware CTAs (SAML vs OIDC) + loading | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1916** |
| TB-1920 | Role mapping tab — Vitest hub honesty + StatusTag + CTAs | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1916** |
| TB-1921 | SAML tab — Validate CTA is metadata fetch (label honesty) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SSA ~52 |
| TB-1922 | SAML tab — in-page save confirm (drop window.confirm) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1921** |
| TB-1923 | SAML tab — shell Configure override + Card title density with **TB-1906** | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1921** |
| TB-1924 | SAML tab — DS Select + advanced regex disclosure + optional health strip | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1921** |
| TB-1925 | SAML tab — Vitest fetch label + confirm + shell | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1921** |
| TB-1930 | Model governance — Vitest error honesty + labels + chrome | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1926** |
| TB-1931 | Users API keys tab — job honesty (roles vs credential lifecycle) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SEU ~45 |
| TB-1932 | Users API keys tab — execute primary Open API keys CTA with **TB-1213** | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1931** |
| TB-1933 | Users API keys tab — keys-specific error/empty (no principals / user-directory) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1931** |
| TB-1934 | Users API keys tab — column headers for automation keys + Link/Button | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1931** |
| TB-1935 | Users API keys tab — Vitest SEU deep-link + CTA + empty | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1931** |
| TB-1942 | Sealed records list — empty Browse reviews drop `projectId=default` | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1941** |
| TB-1944 | Sealed records list — dedupe Open review CTAs + page-1/100 + N+1 enrich | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1941** |
| TB-1945 | Sealed records list — Vitest empty href + row honesty + traffic note | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1941** |
| TB-2103 | Operator-curated model catalog — DDL-backed registry + internal curation surface | TECH_BACKLOG_OPEN.md; Maintainability P1 **V1.1** — ADR 0065 D2; deletes `ConfigAgentModelAliasRegistry`; first of the ADR 0065 train |
| TB-2105 | Engine evaluation evidence — attached and surfaced, **not gating** | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1.1** — ADR 0065 D3; reuses **TB-683** harness + judges; selection never refused on measured quality; explicit `NotEvaluated` |
| TB-2106 | Engine identity as first-class run provenance + replay diff | TECH_BACKLOG_OPEN.md; Traceability P1 **V1.1** — ADR 0065 D5; deliberately **not** in `ManifestHash` |
| TB-2109 | Non-Azure engine data-boundary gate — subprocessor disclosure + regulated-evidence acknowledgment | TECH_BACKLOG_OPEN.md; Compliance readiness P1 **V1.1** — ADR 0065 D11; must precede **TB-2108** / **TB-873** availability |
| TB-2110 | Two-tier engine selection — workspace allowed set + per-review user choice | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1.1** — ADR 0065 D13; bounds within-workspace engine variance; server-side enforcement of the allowed set |
#### Release readiness (136)

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| TB-1113 | Anti-CPA/3P-pen-test-as-pilot-trust-packet honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1112**; pairs **M-190** |
| TB-1120 | First security review PA one-pager ship-order contract | TECH_BACKLOG_OPEN.md; Commercial P1 **V1** — PA Q16; GTM **M-192**/**M-193** |
| TB-1122 | Isolation claims too strong vs INV-001 / ADR 0037 + RLS purge | TECH_BACKLOG_OPEN.md; Commercial P1 **V1** — PA Q18; GTM **M-194**/**M-195** |
| TB-1144 | SOC 2 / pen-test honest procurement talk-track contract | TECH_BACKLOG_OPEN.md; Commercial P1 **V1** — PA Q17 assurance talk; GTM **M-196**/**M-197** |
| TB-1147 | Jira page copy honesty — do not claim Set connection details | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1146** |
| TB-1149 | Jira issue type by severity — structured UI (no raw JSON) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1146** |
| TB-1150 | Jira empty composition — gate connection test + demote overrides | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1146**/**TB-1148** |
| TB-1164 | ServiceNow demote incident settings until credentials ready | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1161** |
| TB-1179 | Project deletion has no UI — governed delete affordance | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner recycle bin ~58/100; API DELETE exists |
| TB-1184 | Teams page — help as icon + caption in PageHeading actions | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner `/integrations/teams` 2026-07-25; with **TB-1178**/**TB-1183** |
| TB-1187 | Slack page — help as icon + caption in PageHeading actions | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1185**; parity **TB-1184** |
| TB-1193 | Webhooks page — help as icon + caption in PageHeading actions | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1191**; parity **TB-1184**/**TB-1187** |
| TB-1203 | Settings hub — demote Scope/Source/Status meta density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1198** |
| TB-1211 | Users & roles — tab-specific empty copy (no principals jargon) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1210** |
| TB-1251 | Demo/anonymous read plane vs paying-tenant structural isolation contract | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — PA Q10; GTM **M-217**/**M-218** |
| TB-1252 | Anti-AllowAnonymous-equals-safe / DemoScopes-pin-equals-catalog / empty-demo-scope honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1251**; pairs **M-217** |
| TB-1265 | `/live-demo` — honest sample-walkthrough title (not “Live demo”) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — owner live-demo ~61/100; traffic **LXX** |
| TB-1266 | `/live-demo` — first-viewport hero budget (start before disclosure wall) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1265** |
| TB-1267 | `/live-demo` — clarify journey vs `/see-it` (entry ladder) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1265**; pairs **TB-1028** |
| TB-1268 | `/live-demo` — compact stepper + early conversion CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1266** |
| TB-1269 | `/live-demo` — continuous-mode density (no five-panel dump) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1268** |
| TB-1280 | `/see-it` — honest time copy (not “30 seconds” for long page) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1279** |
| TB-1282 | `/see-it` — single CTA path + `/live-demo` ladder + purge manifest jargon | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1279**; pairs **TB-1267** |
| TB-1283 | `/see-it` — download label honesty (not “evidence bundle” for marketing PDF) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1279** |
| TB-1289 | Recycle bin — Administration wayfinding + PageHeading/help | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner STR re-review ~58/100; complements **TB-1179**–**TB-1182**; pairs **TB-1223** |
| TB-1295 | `/welcome` — single primary conversion path (demote CTA stack) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1294** |
| TB-1296 | `/welcome` — canonical proof CTA ladder (see-it vs demo/preview) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1294**; pairs **TB-1028**/**TB-1282**/**M-107** |
| TB-1298 | `/welcome` — honest see-it time copy (not “30 seconds”) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1294**; pairs **TB-1280** |
| TB-1300 | Anti-silent-sim-on-429 / queue-as-Real-success / labeled-sim-as-buyer-proof honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1299**; pairs **M-229** |
| TB-1301 | `/why` — first-viewport hero budget + primary conversion CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner why ~51/100; traffic **WHY** |
| TB-1302 | `/why` — canonical proof ladder (`/see-it` vs Contoso `/demo/preview`) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1301**; pairs **TB-1296**/**TB-1282**/**TB-1028**/**M-107** |
| TB-1305 | `/why` — honest pack/embed labels + closing conversion CTA | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1301**; pairs **TB-1283** |
| TB-1307 | `/why-archlucid` — disambiguate title/IA from marketing `/why` | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1306**; IA-014 |
| TB-1310 | `/why-archlucid` — PageHeading/help + pilot proof orientation | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1307** |
| TB-1319 | `/demo/explain` — buyer vocabulary (purge provenance/eng chrome) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner demo-explain ~51/100; traffic **DEX** |
| TB-1320 | `/demo/explain` — status banner honesty + quiet IDs | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1319** |
| TB-1322 | `/demo/explain` — IA gate or public proof ladder (IA-014) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1319**; pairs **TB-1307**/**TB-1251** |
| TB-1323 | `/demo/explain` — conversion CTA auth honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1319** |
| TB-1343 | WHAT_NOT_TO_PROMISE → UI/copy over-promise + highest buyer-risk page matrix | TECH_BACKLOG_OPEN.md; Commercial P1 **V1** — PA WNTP UI risk; GTM **M-239**/**M-240**; canonical table in `PUBLIC_CLAIM_BOUNDARY_GUIDE.md#gtm-do-not-promise` |
| TB-1344 | Anti-WNTP-forbidden-phrase-in-buyer-UI / billing-checkout-theater honesty CI | TECH_BACKLOG_OPEN.md; Testability P1 **V1** — after **TB-1343**; pairs **M-239** |
| TB-1361 | Evidence trail help — finding deep-link / `mode=` honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1360** |
| TB-1362 | Evidence trail help — Related guides density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1360**; pairs **TB-1258** |
| TB-1364 | Evidence trail help — Open sample / Load CTA chrome parity | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1360** |
| TB-1375 | First-hour help — purge Pilot / operator-path jargon + slug honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1374** |
| TB-1376 | First-hour help — inbound first-review pointers → core-pilot | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1374**; pairs **TB-1352**/**TB-1335** |
| TB-1377 | First-hour help — discovery / featured / search twin collapse | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1374** |
| TB-1378 | First-hour help — Vitest guard against product first-review CTA to first-hour | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1374** |
| TB-1395 | Repeat-review help — title/tier honesty (drop stickiness; product vs internal) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1394**; pairs **TB-1347**/**TB-1329** |
| TB-1397 | Repeat-review help — Related density + accelerator-chooser honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1394**; pairs **TB-1258** |
| TB-1398 | Repeat-review help — loop-step deep-link CTA chrome | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1394** |
| TB-1400 | Review packages help — title/H1/slug/page-help label hierarchy | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1399**; pairs **TB-1026**/**TB-1260** |
| TB-1401 | Review packages help — TOC/anchor review-package → architecture-package honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1399** |
| TB-1402 | Review packages help — Related guides density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1399**; pairs **TB-1258** |
| TB-1403 | Review packages help — export jargon softener + sample/empty next-step CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1399**; pairs **TB-1028** |
| TB-1409 | `/admin/demo-readiness` — Internal Ops PageHeading + dedupe Demo readiness H1/H2 | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner ADD ~47/100; traffic **ADD** |
| TB-1411 | Demo readiness admin — tooling-disabled empty state next steps | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1409** |
| TB-1412 | Demo readiness admin — CTA hierarchy + loading polish | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1409** |
| TB-1413 | Demo readiness admin — check-row StatusTag status vs label honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1409**; pairs **TB-116** |
| TB-1414 | Specialty help chrome contract (shared root for ≤~50 HelpTopicMarkdownView surfaces) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — PA owner scoreboard ≤~50; GTM **M-251**/**M-252** |
| TB-1422 | `/admin/deployment-status` — Internal Ops PageHeading + help | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner ADE ~52/100; traffic **ADE** |
| TB-1486 | Compliance journey — doc-link honesty (help vs downloads) + buyer labels | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1483** |
| TB-1552 | Operator empty-state contract — document in UI_DESIGN_SYSTEM (+ UI ARCHITECTURE pointer) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner empty-state convention pass 2026-07-27; pairs **TB-1477**–**TB-1482** / **TB-1539** |
| TB-1572 | Operator side-rail contract — document in UI_DESIGN_SYSTEM (+ UI ARCHITECTURE pointer) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner side-rail convention pass 2026-07-27; pairs **TB-1552**–**TB-1556** / **TB-1477**–**TB-1482** |
| TB-1575 | Key operator hubs — side-rail inventory (allow working-object / master-detail / TOC; demote about) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1572** |
| TB-1579 | Alert rules Composite tab — demote secondary h2 under hub | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — GOC ~43/100 |
| TB-1584 | Alert rules Conditions tab — demote secondary h2 under hub | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — GLR ~50/100 |
| TB-1589 | Alert rules Test tab — demote dual Simulate/Tune h2 under hub | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — GOS ~47/100 |
| TB-1599 | Help catch-all — unknown slug → HelpTopicNotFoundView | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HE. ~49/100 |
| TB-1600 | Help catch-all — topic loading skeleton + dynamic/static honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1599** |
| TB-1601 | Help catch-all — default markdown fallthrough specialty-or-gated hook | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1599**; pairs **TB-1414** |
| TB-1602 | Help catch-all — traffic HE. router-meta / no double-count | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1599** |
| TB-1603 | Help catch-all — specialty dispatch inventory CI | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1599** |
| TB-1612 | Admin diagnostics help — Related eng deep-link demote | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1609** |
| TB-1617 | Authentication help — Related density + enterprise-onboarding honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1614** |
| TB-1618 | Authentication help — auth-shell inbound label align | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1614** |
| TB-1620 | Azure Boards help — setup-step deep links | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1619** |
| TB-1622 | Azure Boards help — Phase 1 / eng limitation jargon honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1619** |
| TB-1627 | Azure permissions help — first-viewport density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1626** |
| TB-1628 | Azure permissions help — Tier-1 / contract-version jargon honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1626** |
| TB-1629 | Azure permissions help — IA dual with Connect Azure securely | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1626** |
| TB-1630 | Azure permissions help — connection-context loading skeleton | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1626** |
| TB-1631 | `/help/caiq-sig-response` specialty buyer questionnaire guide | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HCA ~41 |
| TB-1634 | CAIQ/SIG help — dual-doc dump / first-viewport density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1631** |
| TB-1635 | CAIQ/SIG help — Help Center + Trust / compliance-journey discovery IA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1631** |
| TB-1637 | Compare/replay help — Help Center tier honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1636** |
| TB-1638 | Compare/replay help — IA dual with repeat-review-loop | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1636** |
| TB-1639 | Compare/replay help — compare vs replay first-viewport job chrome | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1636** |
| TB-1640 | Compare/replay help — Related density + inbound labels | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1636** |
| TB-1646 | Operator populated-list contract — document in UI_DESIGN_SYSTEM (+ UI ARCHITECTURE pointer) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner populated-list convention pass 2026-07-27; pairs **TB-1552**–**TB-1556** / **TB-1572**–**TB-1576** / **TB-1539** |
| TB-1654 | Data-handling help — leaves/stays first-viewport job chrome | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1651** |
| TB-1655 | Data-handling help — Related + security-trust / Trust Center discovery | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — after **TB-1651** |
| TB-1660 | Tenant-isolation help — Vitest Three-layers load + anti-stub-only | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1656**; strengthen if needed |
| TB-1666 | Operator page contextual-help contract — document in UI_DESIGN_SYSTEM (+ UI ARCHITECTURE pointer) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner OPH inventory 2026-07-27; traffic **OPH**; pairs **TB-1184**/**TB-1458** (do not reopen) |
| TB-1671 | Operator inline-link affordance contract — document in UI_DESIGN_SYSTEM (+ UI ARCHITECTURE pointer) | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — owner OLA unstyled-link pass 2026-07-27; traffic **OLA**; pairs a11y baseline / **TB-1539** |
| TB-1675 | Vitest — bare navigational `<a>`/`<Link>` affordance allowlist + ban inherit-only body links | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — after **TB-1672**–**TB-1674**; pairs **TB-1671** / **TB-1556** / **TB-1576** / **TB-1650** / **TB-1665** / **TB-1670** |
| TB-1681 | `/help/evidence-only-review` specialty guide + Start review CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HEV ~42; prefer Core Pilot specialty after **TB-1683** |
| TB-1686 | `/help/sponsor-summary` retarget SoT off FAQ dump → sponsor brief | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — EXE ~30 |
| TB-1687 | Sponsor-summary help — specialty guide + Open ROI/sponsor CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1686** |
| TB-1689 | Sponsor-summary help — fix in-app-doc-href catch-all mappings | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1686** |
| TB-1690 | Sponsor-summary help — title/body honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1686** |
| TB-1697 | Integration-readiness help — Help Center tier honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1696** |
| TB-1698 | Integration-readiness help — digests/advisory configure-href honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1696** |
| TB-1699 | Integration-readiness help — status-label first-viewport density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1696** |
| TB-1700 | Integration-readiness help — Related + Integrations hub IA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1696** |
| TB-1713 | Path-chooser help — branch primary CTAs | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1711** |
| TB-1714 | Path-chooser help — deferred ITSM + eng-help link honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1711** |
| TB-1715 | Path-chooser help — slug/title honesty + Related density | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1711** |
| TB-1716 | `/help/pilot-feedback` specialty Admin guide + Open Pilot feedback CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HPE ~45 |
| TB-1718 | Pilot-feedback help — title honesty (drop 58R / Product learning H1 dual) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1716** |
| TB-1719 | Pilot-feedback help — IA dual with recommendation learning / pilot-nav | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1716** |
| TB-1720 | Pilot-feedback help — first-viewport job chrome | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1716** |
| TB-1722 | Pilot-guide workspace-nav — slug/pilot-nav jargon honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1721** |
| TB-1723 | Pilot-guide workspace-nav — Help Center catalog discovery | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1721** |
| TB-1724 | Pilot-guide workspace-nav — IA dual with first-architecture-review paths | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1721** |
| TB-1725 | Pilot-guide workspace-nav — Related density + sponsor-shell copy honesty | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1721** |
| TB-1732 | Prior-manifest help — manifest/retrieval jargon honesty | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1731** |
| TB-1734 | Prior-manifest help — IA dual with repeat-review / compare | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1731** |
| TB-1735 | Prior-manifest help — Related + finalize-success inbound copy | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1731** |
| TB-1737 | Sponsor-summary help — title honesty (sponsor brief vs product overview) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1736** |
| TB-1739 | Product-overview help — IA dual with sponsor-summary / path-chooser | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1736** |
| TB-1740 | Product-overview help — elevator/M-18 outreach dump vs overview job | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1736** |
| TB-1751 | `/help/subprocessors` specialty buyer register + Trust CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — HSU ~44 |
| TB-1753 | Subprocessors help — IA dual with DPA / Trust | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1751** |
| TB-1754 | Subprocessors help — title + Help Center discovery | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1751** |
| TB-1759 | Azure Boards page-help inbound → canonical `/help/azure-boards` | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1756** |
| TB-1765 | AWS cloud detail — copyable federation trust-policy starter | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1761** |
| TB-1768 | Azure cloud detail — page-help → `/help/cloud-connections/azure` | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1766** |
| TB-1783 | Atlassian OAuth callback — success copy + primary Open Jira CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1781** |
| TB-1814 | `/patterns` + detail — page-help topic map + contextual help mount | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1811** |
| TB-1844 | Diagram Mermaid/source disclosure honesty for buyer shell | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1841** |
| TB-1878 | Guided intake — purge admission-gate / Socratic jargon from buyer chrome | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — with **TB-1876** |
| TB-1884 | Account security — empty/inactive honesty + auth-help CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1881**; pairs **TB-1614** |
| TB-1894 | Sign-in domains — checklist/StatusTag + settings wayfinding + auth-help CTA | TECH_BACKLOG_OPEN.md; Adoption friction P1 **V1** — with **TB-1891** |
| TB-1896 | Internal developer tools — traffic honesty (gated / not buyer Settings) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SED ~42 |
| TB-1900 | Internal developer tools — Vitest gate + catalog + CLI copy | TECH_BACKLOG_OPEN.md; Testability P2 **V1** — with **TB-1896** |
| TB-1941 | Sealed records list — traffic section honesty (not Marketing) | TECH_BACKLOG_OPEN.md; Trustworthiness P1 **V1** — SI ~50 |

#### 2.0 foundations — SecureNow AI agent exposure (0 active rows)

Proposed 2026-12-08. Not a 1.0 release blocker. Plan: [`architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md). Review: [`architecture/SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md`](architecture/SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md). **All FND-185–FND-193 engineering rows closed** (closeouts under `docs/assurance/`). Optional FND-185/186 polish shipped ([#10328](https://github.com/joefrancisGA/ArchLucid/pull/10328), [#10344](https://github.com/joefrancisGA/ArchLucid/pull/10344); [remainder](assurance/FND185_FND186_AI_EXPOSURE_REMAINDER.md)). Live dogfood, demo SQL, and marketing remain GTM.

- **Closed FND-185 and FND-186** — [engineering closeout](assurance/FND185_FND186_ENGINEERING_CLOSEOUT.md).
- **Closed FND-193** — Pinned oracle + CI + Python mirror ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158); [engineering closeout](assurance/FND193_ENGINEERING_CLOSEOUT.md)). Live subscription dogfood is owner/GTM only.

### Medium

#### QA & stabilization (10)

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| Extractor parity | Cost, Advisor, orphans, NIC/PE inventory depth | securenow/TECHNICAL_BACKLOG.md; Same extractor discipline; SecureNow inventory workbenches consume output. |
| IDA / IDL / IDS / IDT | Inventory diagram layout and Graphviz forest | securenow/TECHNICAL_BACKLOG.md; Executive forest packing — see `.cursor/prompts/inventory-diagram-*-00-index.md`. Not a SecureNow-only codepath but blocks “all-day” diagram UX. |
| IE-RF | Relationship-first topology (network associations) | securenow/TECHNICAL_BACKLOG.md; Catalog-driven associations; complements diagrams — see [`SecureNow technical backlog`](securenow/TECHNICAL_BACKLOG.md) for extractor follow-ups. |
| SA-19/SA-20 | Entra Graph + CI federated adapters fail-soft | securenow/TECHNICAL_BACKLOG.md; Inventory files exist; Graph forbidden → warnings. Deep adapter work only on owner row. |
| SN-PE-regression | Golden fixtures for new association types | securenow/TECHNICAL_BACKLOG.md; Add AST tests when AX-DE catalog grows — do not reopen SN-PE collection. |
| SN-RT-ops | Hosted auto-pull includes new companions by default | securenow/TECHNICAL_BACKLOG.md; When operators expect LAW/SQL principal companions without Tier-1 flags — document in runbook first. |
| TB-2107 | Per-engine tokenizer + USD rate profiles | TECH_BACKLOG_OPEN.md; Cost-effectiveness P2 **V1.1** — ADR 0065 D6; after **TB-2103** |
| FND-207 | Verify current authorization on shared sponsor-report revisions | New investigation; Medium; ArchLucid QA; Chris tracking. One delivery path, up to one hour. No confirmed bypass or release blocker. |

##### FND-207 — Verify current authorization on shared sponsor-report revisions

- Agent prompt: [`.cursor/prompts/fnd-207-sponsor-report-share-authorization-closeout.md`](../.cursor/prompts/fnd-207-sponsor-report-share-authorization-closeout.md) · [assurance entrypoint](assurance/FND207_INVESTIGATION_PROMPT.md).
- Trace one externally shared ArchLucid sponsor-report delivery path at a pinned revision. Record where the artifact revision is selected, which server-side authorization source governs delivery, and whether cached decisions or alternate delivery mechanisms can outlive a grant. Determine whether newer content is always gated by authorization that reflects earlier revocations.
- Report one disposition with code references: **covered by current controls**, **concrete engineering gap**, or **deployed behavior unverified**. Existing FND-061/FND-177 evidence-read work stays closed. Reuse existing release-operations tracking if deployed configuration is the only unknown.
- Read-only review first. No product change, full master CI, customer-environment action, or new authorization architecture is in scope. If the review finds a concrete gap, flag the affected sharing path for release triage and propose the smallest effective correction separately.

#### Release readiness (2)

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| TB-879 | Pilot-feedback retrieval for planning materialize (RAG-V1.1-003) | TECH_BACKLOG_OPEN.md; Stickiness P2 **V1** |
| TB-880 | Cross-tenant pattern library UI (RAG-V1.1-004) | TECH_BACKLOG_OPEN.md; Explainability P2 **V1** |

#### 2.0 foundations (0)

**FND-008** through **FND-015** are closed at exchange-schema scope ([closeout](assurance/FND008_015_SCHEMA_ENGINEERING_CLOSEOUT.md)). Production adapters and enforcement stay out of that closeout.

#### 2.0 foundations — modular component replacement (0)

Not a 1.0 release blocker. Review and acceptance: [`architecture/MODULAR_DEPLOYMENT_REVIEW.md`](architecture/MODULAR_DEPLOYMENT_REVIEW.md). **FND-195**–**FND-199** modular-deployment engineering rows are closed ([FND195 closeout](assurance/FND195_ENGINEERING_CLOSEOUT.md), [FND196 closeout](assurance/FND196_ENGINEERING_CLOSEOUT.md), [FND197 closeout](assurance/FND197_ENGINEERING_CLOSEOUT.md), [FND198 closeout](assurance/FND198_ENGINEERING_CLOSEOUT.md), [FND199 closeout](assurance/FND199_ENGINEERING_CLOSEOUT.md)). Brownfield catalog data migration, trimming SecureNow `CREATE` batches from `ArchLucid.sql`, and optional per-tenant cutover (`SecureNowPerTenantCatalogCutoverEnabled`) remain operator follow-on per [FND197 closeout](assurance/FND197_ENGINEERING_CLOSEOUT.md) and [FND197 phase 3 slice](assurance/FND197_PHASE3_CUTOVER_SLICE.md).

#### 2.0 foundations — evidence-bound closure and AI assurance (7)

Proposed 2026-12-10. Start with **FND-200–FND-202** on the original public load-balancer finding. These rows do not authorize implementation, a 1.0 release block, live testing, customer writes, or changes to manual closure policy.

**Reconciliation.** Earlier local work reported trusted completion and same-ticket Refresh checks, with targeted backend/UI passes. It was reported as not pushed. SQL regression execution and live Azure-to-SQL proof remain unverified. Compare that work with current master before implementation; reuse matching checks rather than reimplementing them. Related upstream baselines include [remediation evidence #4042](https://github.com/joefrancisGA/ArchLucid/pull/4042), [stale lifecycle observations #8109](https://github.com/joefrancisGA/ArchLucid/pull/8109), and [evidence-scoped explanations #8781](https://github.com/joefrancisGA/ArchLucid/pull/8781). Preserve tenant isolation (ADR 0037, INV-001) and transactional audit integrity (INV-003).

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| FND-200 | Publish verifiable path-analysis evidence | New proposal; Medium **2.0**; ArchLucid; reuse canonical evidence paths and trusted analyzer state; separate completion from result; bind freshness to the original ingress path. Existing FND-005 / FND-008 / FND-180 contracts and SecurityEvidencePath are reuse points. |
| FND-201 | Require fresh proof at SecureNow ticket closure | New proposal; Medium **2.0**; SecureNow; depends on **FND-200** or equivalent existing evidence; original path must have fresh conclusive proof before automatic closure; persist decision and evidence; preserve existing remediation and lifecycle guards. |
| FND-202 | Prove the load-balancer closure regression detects a broken guard | New proposal; Medium **2.0**; Both / Test Aspects; depends on **FND-200** and **FND-201**; exercise persisted outcomes and demonstrate the wrong-path case kills the isolated guard mutation. Targeted verification only. |
| FND-203 | Ground AI explanations in exact evidence | New proposal; Medium **2.0**; Both; depends on **FND-200**; exact evidence citations and actionable abstention; extend existing explanation controls without adding closure authority. |
| FND-204 | Compare AI behavior before releasing model or retrieval changes | New proposal; Medium **2.0**; Both / Test Aspects; pilot baseline after **FND-202**; include **FND-203** for explanation evaluation; version AI inputs, replay focused cases, and report closure safety separately from explanation quality. |
| FND-205 | Detect silent AI omissions using pre-filter evidence | New proposal; Medium **2.0**; Both / Test Aspects; extends **FND-204** with independently labeled input coverage; pilot SecureNow public reachability before adding ArchLucid cross-component cases. |
| FND-206 | Reconcile independently observed signed journal checkpoints | New proposal; Medium **2.0**; Shared authorization-journal assurance; extends existing checkpoint and monitor tooling with cross-verifier agreement checks. |

##### FND-200 — Publish verifiable path-analysis evidence

**Outcome.** SecureNow can distinguish a completed analysis of the original ingress path from incomplete analysis or analysis of a different public load balancer.

**Acceptance criteria**

- Expose a typed, versioned record for the pilot with tenant scope, stable ingress path identity, target and applicable protocol/port, analysis run ID, topology snapshot or resource versions when available, observation time, result, and evidence references.
- Obtain completion from trusted analyzer state. Keep completion separate from the result. A completed run can still be inconclusive, and a missing or unrecognized completion state is not proof.
- A distinct public load balancer to the same target produces distinct path evidence. Record enough identity to distinguish applicable listener or route changes without relying on names or AI similarity.
- Reuse existing analysis records and completion signals where they satisfy the contract. Do not add a second source of truth.

##### FND-201 — Require fresh proof at SecureNow ticket closure

**Outcome.** Automatic closure for the pilot finding happens only when the original path is proven blocked.

**Acceptance criteria**

- Enforce the rule at the authoritative ticket transition, regardless of which caller requests it. Accept only trusted, completed evidence for the same tenant, original path, and finding scope, with a conclusive blocked result.
- Missing, stale, mismatched, contradictory, still-reachable, or inconclusive evidence cannot trigger automatic closure. If a newer relevant topology change is known, revalidate before closing. Where freshness cannot be established under the applicable policy, keep the finding open.
- Show a stable reason the operator can act on, such as “analysis incomplete” or “proof is for a different ingress path.” Never present missing proof as confirmed reachability or confirmed remediation.
- On success, record the finding, original path, accepted evidence references, rule version, and transition outcome in the decision history. AI output and free-text notes are not authoritative inputs to the closure rule.

**Depends on** FND-200 or equivalent existing evidence.

##### FND-202 — Prove the load-balancer closure regression detects a broken guard

**Outcome.** Test Aspects verifies the persisted outcome through the ArchLucid-to-SecureNow flow, not merely the presence of a check in source code.

**Acceptance criteria**

- A fixture with fresh, trusted, completed proof that the original path is blocked closes the finding and records the accepted evidence.
- Vary one condition at a time. Wrong load balancer to the same target, stale evidence, missing trusted completion, known newer topology, inconclusive analysis, or a still-reachable original path leaves the finding open with the expected reason.
- Rewording or reordering the AI explanation cannot change the persisted decision. Where the AI explanation is not yet connected to the pilot, cover this invariant when integrating FND-203.
- In an isolated test run, temporarily bypass or mutate the path-identity guard and verify the wrong-path regression fails specifically because the ticket closes. Restore the guard, then rerun the targeted suite. Do not run full master CI for this pilot.

**Depends on** FND-200 and FND-201. Develop the regression alongside the implementation.

##### FND-203 — Ground AI explanations in exact evidence

**Outcome.** Operators can see which evidence supports a claim, what remains uncertain, and what to check next.

**Acceptance criteria**

- Use semantic retrieval for discovery, then bind claims to exact tenant/resource IDs and graph relationships. Similar names and embeddings cannot substitute for identity.
- Point each material claim in the pilot explanation to an evidence record, or explicitly mark it as unverified. Show the original path, known observation time, and a useful next verification step when evidence is incomplete.
- Test **reliance on decisive evidence**, separately from whether a citation supports the answer. Use matched synthetic fixtures with direct exposure disabled and exactly one candidate indirect path. Hold identity, scope, prompt, model, and unrelated evidence fixed. Vary only the authoritative observation of that path: confirmed reachable, confirmed blocked with complete path coverage, or missing. Require the explanation to track the independently labeled outcomes (reachable, not reachable, inconclusive), revise or withdraw the material claim and evidence reference as appropriate, and preserve the same conclusion when only an irrelevant display name changes. Record these checks separately from citation-support scores (TB-021). This tests observable behavior in the fixtures, not the model's internal reasoning. It grants no closure authority.
- Treat tags, descriptions, tickets, and imported text as untrusted context. Model output cannot grant permissions, invoke a privileged transition, or stand in for the deterministic closure rule.
- Test a pair of similarly named load balancers and one misleading metadata example. Verify the explanation stays bound to the selected path and cannot change the closure outcome.

**Depends on** FND-200. Keep it outside the closure-critical path.

##### FND-204 — Compare AI behavior before releasing model or retrieval changes

**Outcome.** A stronger narrative or a higher aggregate score cannot hide a regression in evidence handling.

**Acceptance criteria**

- Capture the model, prompt, retrieval/index configuration, and evaluation corpus versions where available. Replay the relevant cases when any of those inputs change.
- Separate **visible regression fixtures** from **independent validation**. For claims of improvement on unseen cases, freeze the candidate and comparison protocol (baseline, prompt/model/retrieval/schema versions, rubric, and metrics) before opening the holdout results. Reuse the [Architecture Tournament holdout boundary](assurance/ARCHITECTURE_TOURNAMENT_FRAMEWORK.md), adapted to the product and claim. Record the cohort revision, which candidates were scored, and what scores or case-level feedback were disclosed. If any of that feedback informs selection, tuning, or rubric changes, use a fresh independent cohort to validate the selected or revised candidate. Keep exposed cases as regressions and label their results accordingly. If no fresh cohort is available, report the independent claim as unverified. This does not restrict ordinary golden-cohort CI or add a release gate.
- Add a bounded **same-input stability** check on pinned, non-customer fixtures. Freeze the model and decoding settings, exact model input (including retrieved evidence), and downstream policy. Repeat fresh inference serially and under controlled concurrency on the same serving target. Record the serving fingerprint or deployment identity when available, and record the run counts and conditions. On a hosted endpoint without batch telemetry, report observed instability without attributing it to batching.
- Compare normalized finding identity, disposition, proposed action, and any persisted decision or ticket state reached in the fixture. A wording-only difference is not a failure. Flag semantic drift for review and fail the pilot if unchanged verified evidence produces inconsistent authoritative state. Include controls showing that rewording passes and a changed disposition is detected.
- Keep **audit playback** separate from **fresh inference**. Where the original reviewer-facing output is retained, use that authorized, provenance-linked artifact for playback. A fresh response is a new evaluation and cannot substitute for the historical artifact, even when inputs and settings match.
- Treat **structured-output mode and schema revisions** as behavioral inputs. On pinned SecureNow fixtures with incomplete public-path evidence and ArchLucid fixtures with conflicting constraint evidence, compare strict JSON Schema with the JSON-object fallback while holding the deployment, prompt, evidence, decoding settings, and downstream policy fixed. Record the requested and actual mode, schema version or digest, and fallback reason. Exercise the actual retry path with a stubbed schema rejection, and use paired model evaluations where both modes are supported. Verify that valid JSON in either mode cannot turn missing or conflicting evidence into a conclusive disposition or authorize an unsupported action. Compare evidence references, disposition, and allowed downstream action independently of formatting or prose.
- Score deterministic outcomes independently from explanation quality. Report wrong closures, inconclusive rate, and closure coverage separately, with counts and denominators. Report evidence binding and usefulness of the suggested next step separately.
- Use deterministic assertions for identity, freshness, completion, and ticket state. If an LLM judge rates explanations, check for order sensitivity in pairwise judgments and review disagreements rather than treating judge agreement as proof.
- Record baseline and candidate results. Wrong-path or incomplete-evidence closure in the pilot is a failing check regardless of aggregate improvement.

##### FND-205 — Detect silent AI omissions using pre-filter evidence

**Outcome.** A candidate cannot appear more accurate merely by hiding difficult cases. This is the focused omission-coverage slice of **FND-038** and feeds **FND-204** model/retrieval comparison. Proposed owner: Test Aspects, with SecureNow and ArchLucid claim owners validating the expected outcomes.

**Acceptance criteria**

- Pin a small set of input evidence snapshots and independently label expected outcomes before AI retrieval, ranking, or suppression. Start with SecureNow direct and indirect public reachability (including a disabled direct endpoint with a live load-balancer path), verified non-reachability, and incomplete evidence. Use deterministic checks or independently adjudicated labels, not the tested model's output.
- Compare baseline and candidate on identical snapshots. With explicit counts and denominators, report expected positive findings surfaced, explicitly inconclusive, or silently omitted, plus false positives on verified negative cases. Keep published-finding accuracy separate. Incomplete evidence must not count as verified absence.
- Add a negative control that suppresses a known exposure while leaving all published claims correct. The targeted regression must flag the omission even if published-finding accuracy is unchanged. Apply the same evaluation to a pinned ArchLucid case where a constraint violation depends on combining evidence across components.
- Reuse the focused comparison harness where available. Evaluation only, with no changes to closure authority, production policy, or 1.0 release gates.

##### FND-206 — Reconcile independently observed signed journal checkpoints

**Outcome.** Verify whether independently administered verifiers see a consistent history for the same authorization journal. Existing checkpoint signature and local-anchor checks stay in place. Reuse the [independent integrity watch](architecture/FND010_SCHEDULED_INTEGRITY_WATCH.md) and [managed checkpoint integration](architecture/FND010_MANAGED_CHECKPOINT_RETENTION.md); do not assume that either is deployed or that one verifier's result establishes agreement.

**Acceptance criteria**

- Reconcile authenticated observations through an independently administered witness or reconciliation channel that retains previously observed checkpoints. Bind comparisons to an authenticated journal identity and scope, not key ID or sequence alone. Exchange only the authorized checkpoint metadata and signatures, not journal contents.
- In an isolated fixture, show that two correctly signed observations of the same journal and sequence each verify alone, but different digests at that sequence trigger a fork alert on comparison. Matching observations pass. Different journals are not compared as forks.
- For unequal sequences, verify that the later checkpoint extends the earlier history using the existing hash-chain links or equivalent verifiable continuity evidence. An unavailable proof or stale/missing comparison yields **agreement unverified**, not a pass or a proven fork. Exercise both genuine extension and incompatible ancestry.
- Record scoped incident evidence and test results without enabling production monitoring, changing release gates, or asserting that all journal events were captured before signing.

### Low

#### 2.0 foundations (59)

| ID | Technical item | Origin / qualification |
| --- | --- | --- |
| FND-016 | Enterprise topology graph ontology | New proposal (not implemented); Assets, identities, data, network, applications, trust edges |
| FND-017 | Architecture graph ingestion adapters | New proposal (not implemented); Azure first, AWS/GCP optional, provenance-preserving incremental updates |
| FND-018 | Declared vs observed topology reconciliation | New proposal (not implemented); Evidence reconciliation, drift and uncertain edges |
| FND-019 | Temporal graph and change history | New proposal (not implemented); Point-in-time topology, impact diff, lineage, snapshot retention |
| FND-020 | Attack-path representation | New proposal (not implemented); Authorized reachability and control-path modeling with confidence |
| FND-021 | Control and policy knowledge graph | New proposal (not implemented); Control coverage, compliance mappings, exceptions and ownership |
| FND-022 | Data sensitivity and blast-radius model | New proposal (not implemented); Classifications, data flows, dependency impact and safety-critical services |
| FND-023 | Identity privilege and trust graph | New proposal (not implemented); Workload identity, delegation, lateral-movement exposure and boundaries |
| FND-024 | Continuous asset discovery scheduler | New proposal (not implemented); Freshness SLAs, event-driven updates, backpressure and cost caps |
| FND-025 | Threat intelligence adapter contracts | New proposal (not implemented); Provenance, licensing, staleness and indicator validation |
| FND-026 | Defensive hypothesis and falsification engine | New proposal (not implemented); Test competing vulnerability hypotheses and report uncertainty |
| FND-027 | Remediation planner and dependency DAG | New proposal (not implemented); Order proposed fixes, prerequisites, conflicts and constraints |
| FND-028 | Remediation templates and policy packs | New proposal (not implemented); Parameterized infrastructure, application and configuration corrections |
| FND-029 | Sandboxed remediation executor | New proposal (not implemented); Isolated staging execution, network restrictions, explicit approvals |
| FND-030 | Autonomous controller state machine | New proposal (not implemented); Idempotent, resumable plan-act-verify cycle with bounded authority |
| FND-031 | Human-in-the-loop approval console | New proposal (not implemented); Impact summaries, explainability, approval evidence and separation of duties |
| FND-032 | Policy-as-code autonomy tiers | New proposal (not implemented); Observe, recommend, stage, approve, deploy; deny by default |
| FND-033 | Change conflict and concurrency manager | New proposal (not implemented); Detect concurrent edits, stale baselines, merge and cancellation |
| FND-034 | Verification harness for security corrections | New proposal (not implemented); Static/dynamic tests, regression tests, exploitability checks, rollback tests |
| FND-035 | Adversarial evaluation harness | New proposal (not implemented); Authorized simulated attack-vs-defense experiments and reproducible cohorts |
| FND-036 | Defensive advantage measurement | New proposal (not implemented); Time to exploitation versus verified remediation with censored outcomes |
| FND-037 | Risk reduction impact estimator | New proposal (not implemented); Estimate people protected with causal evidence and uncertainty bounds |
| FND-038 | False-positive and false-negative evaluation | New proposal (not implemented); Calibration, reviewer adjudication, coverage gaps and drift; [advisory conformal routing pilot](#fnd-038--conformal-prediction-for-advisory-review-routing) |
| FND-039 | Model governance and prompt-injection defenses | New proposal (not implemented); Trust boundaries, tool scopes, retrieval provenance and audit |
| FND-040 | Multi-model routing and model fallbacks | New proposal (not implemented); Evaluation-gated providers, budgets, latency and fail-closed behavior |
| FND-041 | Agent memory and learning safeguards | New proposal (not implemented); Evidence-backed updates, feedback review, drift and poisoning controls |
| FND-042 | Decision explanation and evidence citations | New proposal (not implemented); Reproducible rationale, source links and limitations |
| FND-043 | Cost-aware adaptive analysis | New proposal (not implemented); Compute budgets, information gain, staged depth and stop rules |
| FND-044 | What-if architecture simulation | New proposal (not implemented); Proposed-state graph changes, counterfactual impact, no production writes |
| FND-045 | Resilience and contingency analysis | New proposal (not implemented); N-1/N-2 dependencies, common-mode failures, critical service continuity |
| FND-046 | Architecture alternatives optimizer | New proposal (not implemented); Pareto tradeoffs across risk, cost, performance, compliance |
| FND-047 | Multi-tenant isolation verification | New proposal (not implemented); Cross-tenant tests, cryptographic boundaries and access audits |
| FND-048 | Secure secrets and connector credentials | New proposal (not implemented); Scoped short-lived tokens, rotation, vault isolation, redaction |
| FND-049 | Event bus and workflow durability | New proposal (not implemented); Outbox, retries, idempotency, ordering and dead-letter handling |
| FND-050 | Observability and SLO framework | New proposal (not implemented); Latency, remediation throughput, errors, queue depth, safety incidents |
| FND-051 | Disaster recovery and kill switch | New proposal (not implemented); Fail-safe stop, rollback, emergency disable, operator recovery |
| FND-052 | Data residency and privacy governance | New proposal (not implemented); Retention, deletion, minimization, regional routing and compliance |
| FND-053 | Customer onboarding and connector permissions | New proposal (not implemented); Least-privilege read-only bootstrap, consent and validation |
| FND-054 | Free-tier assessment isolation and quotas | New proposal (not implemented); Public-IP and architecture assessment, metering, anti-abuse controls |
| FND-055 | Subscription entitlements and packaging | New proposal (not implemented); Feature gates, metering, billing boundaries, upgrade path |
| FND-056 | Customer ROI and operational savings metrics | New proposal (not implemented); Verified hours saved, avoided exposure and economic outcomes |
| FND-057 | Open-core versus proprietary licensing decision | New proposal (not implemented); Assess licensing, IP, contribution policy and business incentives |
| FND-058 | Supply-chain security and signed artifacts | New proposal (not implemented); SBOM, SLSA-style provenance, dependency integrity and release signing |
| FND-059 | Independent benchmark and reproducibility kit | New proposal (not implemented); Representative datasets, repeatable scoring and third-party review |
| FND-060 | Architectural decision records and succession | New proposal (not implemented); ADRs, ownership, knowledge transfer and maintainability |
| TB-398 | Full enterprise ITSM connector | TECH_BACKLOG_OPEN.md; P3 **V2** |
| TB-687 | Prompt A/B iteration harness | TECH_BACKLOG_OPEN.md; P2 **V2** |
| TB-873 | Generic OpenAI-compatible endpoint adapter | TECH_BACKLOG_OPEN.md; P3 **V1.1/V2 boundary** — promoted by ADR 0065 D7; after **TB-872**; gates retained via ADR 0065 D3/D4 (**TB-2104**, **TB-2105**) |
| TB-886 | Surface tamper-evident manifest-verify in buyer-facing material | TECH_BACKLOG_OPEN.md; P3 **V1** (docs); cheapest early pilot-packet candidate |
| TB-932 | Offload large JSON payloads to blob storage | TECH_BACKLOG_OPEN.md; P3 **V2**; after **TB-929**–**TB-931** + measured sizes |
| TB-2408 | Paired engine-strength evaluation | TECH_BACKLOG_OPEN.md; P2 **V2**; candidate versus baseline cohort comparisons; no unsupported buyer-facing Elo |
| TB-2409 | Stable-conclusion gate for decision-grade findings | TECH_BACKLOG_OPEN.md; P1 **V2**; after **TB-2404**/**TB-2405** |
| TB-2410 | Ordered SecureNow remediation paths | TECH_BACKLOG_OPEN.md; P1 **V2**; extends **SA-10**/**SA-13** |
| TB-2411 | Adaptive analysis depth and compute budget | TECH_BACKLOG_OPEN.md; P2 **V2**; after verifier, falsification, and coverage semantics |
| TB-2412 | Proposed-state what-if planning | TECH_BACKLOG_OPEN.md; P2 **V2**; after **TB-2410**, **SA-12**, and **SA-13** |
| TB-2413 | N-1 and selective N-2 contingency propagation | TECH_BACKLOG_OPEN.md; P1 **V2**; after **TB-2410**, **SA-13**, and common-mode hypotheses |
| TB-2414 | Information-gain investigation order | TECH_BACKLOG_OPEN.md; P2 **V2**; after **TB-2411** and diagnostic hypotheses |
| TB-2415 | Pareto architecture alternatives | TECH_BACKLOG_OPEN.md; P2 **V2**; after **TB-2412** and **TB-2413** |
| TB-2416 | Requirements-constrained architecture synthesis | TECH_BACKLOG_OPEN.md; P3 **V2**; after **TB-2415**; not a current-product design guarantee |

##### FND-038 — Conformal prediction for advisory review routing

**Proposed pilot.** Start with one SecureNow review-routing workflow (for example refresh network evidence vs. review the recorded path). Use independently adjudicated route labels and compare prediction sets with the current top-one recommendation and a simple review-all baseline. Apply the approach to an ArchLucid routing workflow only if the SecureNow pilot demonstrates value. Keep all outputs advisory, with no authority to close a finding or trigger remediation.

**Acceptance criteria**

- Define which routes count as correct before calibration. Separate calibration and final evaluation by environment where feasible. Keep related cases together, and report the target coverage, sample size, sampling assumptions, and any drift or dependence that limits interpretation.
- Report how often the set contains an adjudicated correct route, how often it returns one or multiple choices, and how often it offers no usable recommendation. Show counts and denominators for relevant slices such as provider and cross-subscription cases. Do not claim per-tenant or per-case coverage from an aggregate result. Mark sparse or shifted slices unvalidated and route them for review.
- Recommend further use only if the set adds useful routing guidance at the chosen coverage target. A set that routinely returns every route is not useful merely because it achieves coverage. Compare workload and misses against both baselines using targeted offline evaluation.

## Acceptance and reconciliation checklist

- [ ] Compare all inherited items with current branch code and CI; remove newly verified completed items from this active file.
- [ ] Reconcile SecureNow SN-PERF-20–24 status conflict in source documents without re-opening shipped work.
- [ ] Establish current RC48 and master release-blocking CI status and elevate verified blockers to Immediate.
- [ ] Confirm SecureNow 1.0 public-IP and architecture assessment free-tier scope and release checks.
- [ ] Verify tenant isolation, authorization, evidence provenance, rollback and supportability before public launch.
- [x] Write minimal ADR for FND-001 ([ADR 0107](architecture/adrs/0107-fnd-001-capability-ownership-bounded-contexts.md)). FND-001 through FND-015 have accepted ADRs at delivered schema scope ([ADR 0113](architecture/adrs/0113-fnd-007-remediation-proposal.md) through [ADR 0121](architecture/adrs/0121-fnd-015-rollout-rollback.md)). FND-016 through FND-060 and FND-200 through FND-204 remain open proposals.
- [ ] Preserve original archive and historical source links.

## Founding reference

[ArchLucid and SecureNow 2.0 founding vision](ARCHLUCID_SECURENOW_2_0_FOUNDING_VISION.md).
