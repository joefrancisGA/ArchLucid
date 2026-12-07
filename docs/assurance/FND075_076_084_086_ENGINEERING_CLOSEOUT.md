> **Scope:** Engineering closeout for the **delivered slices** of FND-075, FND-076, FND-084, and FND-086 on `master`. This does not authorize production flag enablement, semantic early-stop enforcement, or changed-inventory neighborhood rollout.

# FND-075, FND-076, FND-084, FND-086 — implementation closeout (engineering)

**Status (engineering):** Protocols, default-off flags, migrations **439/440**, and focused unit/integration rehearsals were **engineering-complete on `master` as of 2026-12-05**. **FND-084** is **removed from the [active technical backlog](../ACTIVE_TECHNICAL_BACKLOG.md)**; all remainder is **[G-OPS-19](../go-to-market/GTM_BACKLOG.md)**. **FND-075** and **FND-076** were removed from the active backlog on **2026-12-07** per owner direction; rollout receipts stay on **G-OPS-02** and **G-OPS-18**. **FND-086** stays open for representative cohort evidence.

| ID | Engineering closed at | Remainder routed to |
| --- | --- | --- |
| **FND-075** | Checkpoint/lease/recovery protocol + flags | **[G-OPS-02](../go-to-market/GTM_BACKLOG.md)** (process restart), **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)** (isolated enablement) |
| **FND-076** | v2 fingerprints, reuse guards, migration 440 | **[G-OPS-02](../go-to-market/GTM_BACKLOG.md)**, **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)** |
| **FND-084** | **Shadow observation only** — **active backlog row closed** | **[G-OPS-19](../go-to-market/GTM_BACKLOG.md)** only (staging shadow, enforcement decision, any new engineering batch) |
| **FND-086** | Conservative reuse guards, shadow suite, Worker equivalence case in CI, versioned neighborhood recompute for a bounded journal delivery, and added-edge versioned cohort test ([#9841](https://github.com/joefrancisGA/ArchLucid/pull/9841)) | Coalesced versioned cohort, release pilot evidence (**G-OPS-18**), and row closure — see [CRITICAL_QUEUE_NEXT_SLICES.md](CRITICAL_QUEUE_NEXT_SLICES.md#1-fnd-086--incremental-equivalence-row-stays-open). |

## What each item delivered in code

| ID | Delivered engineering slice | Canonical reference |
| --- | --- | --- |
| **FND-075** | Scoped stage checkpoints, lease/fence, bounded recovery attempts; separate Authority and SecureNow flags (`EnableDurableAuthorityRecovery`, `EnableDurableSecureNowRecovery`). | [FND075](../library/FND075_DURABLE_ANALYSIS_RECOVERY.md) |
| **FND-076** | Versioned v2 input/output matching and supersession history (migration 440); `EnableDependencyAwareAnalysisReuse`; SecureNow carry-forward only on proved empty diff + receipt. | [FND076](../library/FND076_DEPENDENCY_AWARE_ANALYSIS_REUSE.md) |
| **FND-084** | **Observation only:** offline `TopologyAntiPattern` comparator, read-only shadow adapter, optional runtime observer for one configured run ID; does **not** stop propagation or approve reuse. | [FND084 design](../architecture/FND084_AUTHORITY_GRAPH_FINDINGS_EQUIVALENCE.md), [offline witness](../architecture/FND084_AUTHORITY_OFFLINE_WITNESS.md) |
| **FND-086** | Schema-3 SecureNow reuse coordinator guards, product reachability shadow suite, Python reviewed-synthetic equivalence harness; real-Worker SQL equivalence case in restart workflow. | [FND086](FND086_INCREMENTAL_EQUIVALENCE.md) |

FND-083 shared planner remains the dependency/witness layer; [its closeout](../library/FND083_ANALYTICAL_DEPENDENCY_GRAPH.md#verified-engineering-closeout) explicitly leaves **FND-075–086** runtime evidence separate.

**FND-125 (engineering closed 2026-12-05):** [journal window + coordinator closeout](FND125_JOURNAL_WINDOW.md#verified-engineering-closeout). Unchanged carry-forward and changed-delivery classification are on `master`; selective neighborhood reuse stays on **FND-086**.

## Focused verification (engineering — run before claiming slice health)

### Application.Tests (Release, no Docker)

```powershell
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter ^
  "FullyQualifiedName~AuthorityRecoveryPipelineTests|FullyQualifiedName~AuthorityTopologyShadowAdapterTests|FullyQualifiedName~AuthorityTopologyOfflineComparisonTests|FullyQualifiedName~SecureNowArchitectProductReachabilityShadowTests|FullyQualifiedName~SecureNowDependencyInputsTests|FullyQualifiedName~AnalysisDependencyGraphTests|FullyQualifiedName~SecureNowReassessmentJournal"
```

On `master` (2026-12-05), the prior filter without journal tests reported **102 passed, 0 failed** locally; include `SecureNowReassessmentJournalWindowTests` for the FND-125 window slice.

### FND-086 offline fixture (requires Python 3 on PATH)

```powershell
py -3 scripts/assurance/verify_incremental_equivalence.py `
  --case scripts/assurance/regression-evidence/fnd086-new-path.json `
  --case-sha256 ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843
```

### Hosted workflows (authoritative for Worker/SQL — not replaced by local unit tests)

| Workflow | Covers |
| --- | --- |
| [pr-securenow-restart-rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml) | FND-075 SecureNow restart + FND-076 reuse + **FND-086** `Actual_worker_checks_negative_reuse_against_independent_full_captures` (PR path-scoped) |
| [g-ops-02-securenow-worker-restart](../../.github/workflows/g-ops-02-securenow-worker-restart.yml) | **G-OPS-02** owner `workflow_dispatch` receipt on arbitrary SHA — [runbook](../runbooks/G_OPS_02_SECURENOW_WORKER_RESTART_REHEARSAL.md) |
| [fnd083-audited-lineage-rehearsal](../../.github/workflows/fnd083-audited-lineage-rehearsal.yml) | Shared planner + recovery observation |
| [fnd084-authority-lineage-sql](../../.github/workflows/fnd084-authority-lineage-sql.yml) | FND-084 SQL lineage + shadow adapter + recovery |
| [fnd125-journal-window](../../.github/workflows/fnd125-journal-window.yml) | FND-125 journal window unit suite |
| [pr-incremental-equivalence](../../.github/workflows/pr-incremental-equivalence.yml) | FND-086 product shadow + dependency graph tests |
| [pr-arc-release-evidence](../../.github/workflows/pr-arc-release-evidence.yml) | FND-084 comparison suite on API Release build |

Record the **exact run URL, checkout SHA, and TRX/summary artifacts** when closing release-blocker rows in [RELEASE_BLOCKERS](../runbooks/RELEASE_BLOCKERS.md).

## Still open (not finished by this closeout)

### Engineering follow-ons (pick explicitly — not implied shipped)

- **FND-084 enforcement:** stop invalidation propagation on a **verified** consumer edge — **GTM [G-OPS-19](../go-to-market/GTM_BACKLOG.md)** only; no agent implementation without owner authorization.
- **FND-086 bounded delivery:** the versioned coordinator calls neighborhood recompute when the journal delivery is not whole-scope and the diff summary matches. Representative cohort evidence is still open.

### Owner / human / ops (cannot be completed in-repo alone)

| Gate | ID | Action |
| --- | --- | --- |
| Isolated SQL or pilot with flags on | FND-075/076 | **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)** — migrations 439–440, staged flag enablement, drain in-flight jobs before disable; not an agent flag flip. |
| Process-level Worker restart evidence | FND-075/076 | **[G-OPS-02](../go-to-market/GTM_BACKLOG.md)** — kill Worker after checkpoint, redeliver, prove deadline + no duplicate publish. |
| Deployed API/Worker observation | FND-083 (related) | **[G-OPS-11](../go-to-market/GTM_BACKLOG.md)** — not a substitute for FND-075–086 proofs. |
| Staging shadow + enforcement decision | FND-084 | **[G-OPS-19](../go-to-market/GTM_BACKLOG.md)** — configure `AnalysisExecution:AuthorityTopologyShadowRunId`; compare observation off vs on; **enforcement stays off** until G-OPS-19 records a separate approval. |
| Release-blocker artifact read | FND-076/084/086 | Pin hosted run from [RELEASE_BLOCKERS](../runbooks/RELEASE_BLOCKERS.md) §Focused Arc; do not treat stale compile-failed jobs as pass. |

## Backlog row semantics after this closeout

- **FND-075 / FND-076:** **Closed** on the active technical backlog (2026-12-07). Rollout and operational enablement remain **G-OPS-02** and **G-OPS-18** only.
- **FND-084:** **Closed** — removed from active technical backlog; **G-OPS-19** owns all remainder (no open FND-084 engineering row).
- **FND-086:** **Conservative reuse guards + synthetic/full shadow tests + Worker equivalence case closed at engineering**; broader changed-inventory reuse remains backlog.
- **FND-125:** **Closed** — removed from active Critical queue; remainder is FND-086 selective reuse and FND-124 event orchestration.

Do not reduce Critical backlog priority solely from this document; owner may close or narrow rows only after pinned hosted evidence and GTM rollout decisions.