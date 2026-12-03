const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass994_quick_scan_distributed_concurrency_dry4.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: quick-scan-distributed-concurrency\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (dry, hunt 4):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 8000) {
  console.log("already patched");
  process.exit(0);
}
const diary = "2026-12-03 seed hunt (dry, hunt 4): no rotation (`shouldRotate: false`; run-log streak on `run-execute-ownership` is **1× seed-only**, not **3×**.). Picker **`quick-scan-distributed-concurrency`** (`seedHunt: true`; five catalog monitors from hunt **2026-11-18** reseed). Cheap-disproof closed all five — **valid-no-repro** service queue deadline anchored to pre-admit `admitUtcNow` while store refresh re-stamps `UtcNow` at admit entry (#6969/#6971; regression `WaitForAdmissionAsync_times_out_at_pre_admit_deadline_when_capacity_frees_after_deadline_but_before_store_queue_expiry`), **invalid** one-second renew storm (`QuickScanSafetyOptionsValidator` positive `LeaseDurationSeconds`; `ExecutionCancellationToken_stays_active_when_renewal_interval_is_clamped_before_lease_expires`), **invalid** in-memory promote marks `Promoted` after `InsertLease` (lease-first ordering), **valid-no-repro** abandon cleanup uses CancellationToken.None (TB-896 fail-complete cleanup; regression `WaitForAdmissionAsync_abandons_queue_entry_when_promote_store_error_and_abandon_retries`), **valid-no-repro** promote path re-reads `LeaseDurationSeconds` each poll (#1542; regression `AdmitLimitRefreshStore_preserves_promote_utc_now_from_caller` + promote must re-read LeaseDurationSeconds each attempt). Reseeded five follow-on `(candidate)` rows. Scoped filter **48/48** @ `bca03b2440` (`RunAnalyzers=false`). No production code changed. **This dry is 3/3** on `quick-scan-distributed-concurrency` in the run log. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 3):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const candOld = `- [ ] (candidate) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryAdmitAsync\` — limit refresh replaces \`UtcNow\` on every admit call while service deadline still uses pre-enqueue clock — locus: refresh wrapper \`UtcNow\` stamp; input: operational snapshot delay before \`TryAdmitAsync\`; wrong outcome: queue/store expiry skew vs promote deadline; reachability: slow kill-switch snapshot during anonymous admit.
- [ ] (candidate) \`QuickScanDistributedConcurrencyLeaseRenewal.RunLoopAsync\` — renewal interval capped with \`Math.Max(1, leaseDurationSeconds - 1)\` may renew one-second leases every second — locus: interval math; input: \`LeaseDurationSeconds\` = 1 with default renewal; wrong outcome: renew storm on short leases; reachability: ops minimum lease tuning on quick-scan limits.
- [ ] (candidate) \`InMemoryQuickScanDistributedConcurrencyStore.TryPromoteAsync\` — queue row marked \`Promoted\` before lease insert completes — locus: in-memory ordering; input: exception between status flip and lease map; wrong outcome: queue slot stuck promoted without active lease; reachability: in-memory/simulator only (SQL is source of truth in production).
- [ ] (candidate) \`QuickScanDistributedConcurrencyService.AbandonQueueEntryForCleanupAsync\` — abandon always uses \`CancellationToken.None\` while promote path honors caller cancel — locus: cleanup token asymmetry; input: cancel during abandon retry; wrong outcome: hung shutdown with waiting queue row; reachability: host stop during queued anonymous quick scan (TB-896).
- [ ] (candidate) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryPromoteAsync\` — live \`LeaseDurationSeconds\` refresh at promote may extend TTL beyond row stamped at enqueue — locus: promote refresh vs queued TTL; input: ops lengthen lease duration during queue wait; wrong outcome: promoted lease outlives queue budget semantics; reachability: live options reload during queued wait (monitor \`#1542\` family).`;
const candNew = `- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryAdmitAsync\` — limit refresh replaces \`UtcNow\` on every admit call while service deadline still uses pre-admit clock — **cheap-disproof 2026-12-03 seed hunt (dry 4):** #6969/#6971 deadline anchor; regression above.
- [x] (invalid) \`QuickScanDistributedConcurrencyLeaseRenewal.RunLoopAsync\` — renewal interval \`Math.Max(1, leaseDurationSeconds - 1)\` one-second renew storm — **cheap-disproof 2026-12-03 seed hunt (dry 4):** validator positive seconds; clamp regression above.
- [x] (invalid) \`InMemoryQuickScanDistributedConcurrencyStore.TryPromoteAsync\` — queue row marked \`Promoted\` before lease insert — **cheap-disproof 2026-12-03 seed hunt (dry 4):** \`InsertLease\` precedes status flip in source.
- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyService.AbandonQueueEntryForCleanupAsync\` — abandon uses \`CancellationToken.None\` — **cheap-disproof 2026-12-03 seed hunt (dry 4):** intentional TB-896; regression above.
- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryPromoteAsync\` — live \`LeaseDurationSeconds\` refresh at promote — **cheap-disproof 2026-12-03 seed hunt (dry 4):** #1542 promote re-read family; regressions above.

- [ ] (candidate) \`QuickScanDistributedConcurrencyService.TryCreateEmergencyDisabledRejectAfterAdmitAsync\` — slow operational snapshot after direct lease admit may return \`SafetyDisabled\` without releasing SQL lease when refresh path races — locus: post-admit emergency gate; input: kill-switch flip during admit delay; wrong outcome: stranded active lease; reachability: ops toggle during anonymous quick scan (reseed).
- [ ] (candidate) \`DapperQuickScanDistributedConcurrencyStore.TryPromoteAsync\` — stored proc promotes atomically but in-memory diverges on earlier-waiting fairness when \`EnqueueSequence\` ties — locus: fairness ordering; input: simultaneous enqueue same sequence; wrong outcome: promote starvation; reachability: simulator parity vs SQL (reseed).
- [ ] (candidate) \`QuickScanDistributedConcurrencyAdmissionResult.DisposeAsync\` — renewal loop fault cancels execute token before \`ReleaseLeaseAsync\` when caller token already cancelled — locus: dispose ordering; input: dual cancel during long scan; wrong outcome: release skipped; reachability: host shutdown mid-scan (reseed; #1402 family).
- [ ] (candidate) \`QuickScanDistributedConcurrencyService.WaitForAdmissionAsync\` — \`TryCreateEmergencyDisabledRejectAfterPromoteAsync\` slow path may omit queue abandon when operational lookup faults after promote — locus: post-promote validation; input: ops store timeout after promote success; wrong outcome: queue row left \`Waiting\` with active lease; reachability: promoted permit + stale queue (reseed).
- [ ] (candidate) \`QuickScanDistributedConcurrencyLeaseRenewal.RunLoopAsync\` — first renew runs immediately before any delay window may expire lease when \`LeaseRenewalIntervalSeconds\` equals \`LeaseDurationSeconds\` — locus: loop entry renew; input: misconfigured equal interval and duration; wrong outcome: single renew then expiry; reachability: ops mis-tune limits (reseed).`;
if (!text.includes(candOld)) throw new Error("candidates missing");
text = text.replace(candOld, candNew);
const headerOld = "## Zone: quick-scan-distributed-concurrency\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2";
const headerNew = "## Zone: quick-scan-distributed-concurrency\n**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3";
if (text.includes(headerOld)) text = text.replace(headerOld, headerNew);
const metaOld = `- **id:** quick-scan-distributed-concurrency
- **status:** open
- **impact:** high
- **aliases:** quick scan queue; anonymous concurrency; quick scan lease
- **paths:** ArchLucid.Application/Architecture/QuickScanDistributedConcurrencyService.cs; ArchLucid.Persistence/Architecture/DapperQuickScanDistributedConcurrencyStore.cs; ArchLucid.Application/Architecture/InMemoryQuickScanDistributedConcurrencyStore.cs
- **test-filter:** FullyQualifiedName~QuickScanDistributedConcurrency
- **hunts:** 0
- **bugs-found:** 0
- **consecutive-dry-hunts:** 0
- **last-hunt:** never
- **last-bug:** never`;
const metaNew = `- **id:** quick-scan-distributed-concurrency
- **status:** open
- **impact:** high
- **aliases:** quick scan queue; anonymous concurrency; quick scan lease
- **paths:** ArchLucid.Application/Architecture/QuickScanDistributedConcurrencyService.cs; ArchLucid.Persistence/Architecture/DapperQuickScanDistributedConcurrencyStore.cs; ArchLucid.Application/Architecture/InMemoryQuickScanDistributedConcurrencyStore.cs
- **test-filter:** FullyQualifiedName~QuickScanDistributedConcurrency
- **hunts:** 4
- **bugs-found:** 0
- **consecutive-dry-hunts:** 3
- **last-hunt:** 2026-12-03
- **last-bug:** never
- **code-changed-since:** no
- **related-pd-tb:** none`;
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "quick-scan-distributed-concurrency", note: "quick-scan dry hunt 4 cheap-disproof 5 48/48", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.writeFileSync(scriptOut, fs.readFileSync(process.argv[1], "utf8"));
console.log("ok");
