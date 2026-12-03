const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: quick-scan-distributed-concurrency\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 4):";
if (text.indexOf(guard, zidx) >= 0) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Picker \`quick-scan-distributed-concurrency\` (\`seedHunt: true\`; five open monitors). Cheap-disproof closed five hunt **3** reseed \`(candidate)\` rows — **valid-no-repro** admit-refresh \`UtcNow\` vs service \`admitUtcNow\` (**#6971**; \`AdmitLimitRefreshStore_sets_admit_utc_now_from_time_provider\`), **valid-no-repro** one-second lease renewal clamp (\`ExecutionCancellationToken_stays_active_when_renewal_interval_is_clamped_before_lease_expires\`), **invalid** in-memory promote-before-lease ordering (\`InsertLease\` then \`Promoted\`), **valid-no-repro** abandon cleanup \`CancellationToken.None\` (TB-896), **valid-no-repro** promote-time live lease duration (**#1542**). Reseeded five pass-4 monitors below. Scoped **48/48** (Release, \`RunAnalyzers=false\`). **This dry is 3/3** on \`quick-scan-distributed-concurrency\`. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 3):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace("**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n", "**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3\n\n");
const startNeedle = "- [ ] (candidate) `QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryAdmitAsync` — limit refresh replaces";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds");
const closed = `- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryAdmitAsync\` — limit refresh replaces \`UtcNow\` on every admit call while service deadline still uses pre-enqueue clock — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** #6971 deadline anchor.
- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyLeaseRenewal.RunLoopAsync\` — renewal interval capped with \`Math.Max(1, leaseDurationSeconds - 1)\` — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** intentional clamp regression family.
- [x] (invalid) \`InMemoryQuickScanDistributedConcurrencyStore.TryPromoteAsync\` — queue row marked \`Promoted\` before lease insert — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** \`InsertLease\` precedes status flip.
- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyService.AbandonQueueEntryForCleanupAsync\` — abandon always uses \`CancellationToken.None\` — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** TB-896 contract.
- [x] (valid-no-repro) \`QuickScanDistributedConcurrencyAdmitLimitRefreshStore.TryPromoteAsync\` — live \`LeaseDurationSeconds\` refresh at promote — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** #1542 / hunt **23**.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`DapperQuickScanDistributedConcurrencyStore.TryPromoteAsync\` — SQL promote may leave queue promoted when lease insert rolls back — locus: transactional promote; input: deadlock between queue update and lease insert; wrong outcome: waiter sees promoted row without lease; reachability: SQL store under concurrent promote (pass-4 reseed).
- [ ] (candidate) \`QuickScanDistributedConcurrencyLeaseRenewal.RunLoopAsync\` — \`PeriodicTimer\` wait uses wall clock while lease expiry uses \`TimeProvider\` — locus: renewal delay; input: stepped clock harness; wrong outcome: renewal skipped until real time elapses; reachability: fake time tests (pass-4 reseed).
- [ ] (candidate) \`QuickScanDistributedConcurrencyService.WaitForAdmissionAsync\` — promote poll \`Task.Delay(250)\` vs \`TimeProvider\` deadline — locus: promote loop; input: stepping clock; wrong outcome: early promote skew; reachability: hunt **88** family (pass-4 reseed).
- [ ] (candidate) \`InMemoryQuickScanDistributedConcurrencyStore.ExpireStale\` — timed-out queue row blocks promote until unrelated mutating call — locus: lazy expiry; input: queue row past TTL; wrong outcome: capacity under-count; reachability: in-memory hosts (pass-4 reseed).
- [ ] (candidate) \`QuickScanDistributedConcurrencyAdmissionResult.DisposeAsync\` — double dispose may issue second \`ReleaseLeaseAsync\` — locus: dispose idempotency; input: concurrent dispose; wrong outcome: spurious store errors; reachability: quick-scan completion (pass-4 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** quick-scan-distributed-concurrency\n- **status:** open\n- **impact:** high\n- **aliases:** quick scan queue; anonymous concurrency; quick scan lease\n- **paths:** ArchLucid.Application/Architecture/QuickScanDistributedConcurrencyService.cs; ArchLucid.Persistence/Architecture/DapperQuickScanDistributedConcurrencyStore.cs; ArchLucid.Application/Architecture/InMemoryQuickScanDistributedConcurrencyStore.cs\n- **test-filter:** FullyQualifiedName~QuickScanDistributedConcurrency\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never";
const metaNew = "- **id:** quick-scan-distributed-concurrency\n- **status:** open\n- **impact:** high\n- **aliases:** quick scan queue; anonymous concurrency; quick scan lease\n- **paths:** ArchLucid.Application/Architecture/QuickScanDistributedConcurrencyService.cs; ArchLucid.Persistence/Architecture/DapperQuickScanDistributedConcurrencyStore.cs; ArchLucid.Application/Architecture/InMemoryQuickScanDistributedConcurrencyStore.cs\n- **test-filter:** FullyQualifiedName~QuickScanDistributedConcurrency\n- **hunts:** 4\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-03\n- **last-bug:** never";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "quick-scan-distributed-concurrency", note: "dry hunt 4 quick-scan 48/48", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
