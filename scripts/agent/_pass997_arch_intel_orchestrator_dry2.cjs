const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass997_arch_intel_orchestrator_dry2.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: architecture-intelligence-orchestrator\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (dry, hunt 2):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary =
  "2026-12-03 seed hunt (dry, hunt 2): no rotation (`shouldRotate: false`; run-log streak on `alert-simulation` is **1× dry** at picker tail, not **3×** — ledger zone header already **3/3** dry; rotation may lag run log). Picker **`architecture-intelligence-orchestrator`** (`seedHunt: true`; five monitors from **2026-11-17** reseed). Cheap-disproof closed all five — **valid-no-repro** `CoalesceAsync` followers share leader in-flight result when leader `Set` skips under capacity (same shedding contract as `Set` at `MaxEntries`; `CoalesceAsync_with_pinned_storage_key_retains_entry_under_cache_pressure_during_leader`), **valid-no-repro** `ReviewSingleFlightCoordinator` removes canceled leader before follower retry (`OperationCanceledException` path + `ReviewCacheSingleFlightLeaderAbortedException`; `CoalesceAsync_waiters_receive_leader_result_when_invalidate_tombstones_pinned_run_during_flight`), **valid-no-repro** dual `PinScope` may reserve keys before `Set` via `_pinReservationsWithoutCacheEntry` (intentional eviction survival; `PinStorageKey` + dual `PinScope` regressions), **invalid** continue coalesce manifest \"omits workspace\" (`BuildWithResolvedRunId` content hash carries `TenantConfigurationHash`; in-flight dedupe intentionally keys tenant+run+content — `BuildCoalesceKey_matches_across_workspace_when_continue_content_matches`), **valid-no-repro** `InvalidateForRun` deferred flush + `OnStorageKeyFullyUnpinned` LRU eviction under `MaxEntries` (capacity contract; tombstone/deferred regressions). Reseeded five follow-on `(candidate)` rows. Scoped **513/513** @ `5117ad891d` (`RunAnalyzers=false`). No production code changed. **This dry is 2/3** on `architecture-intelligence-orchestrator` in the run log. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace(
  "## Zone: architecture-intelligence-orchestrator\n**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n\n",
  "## Zone: architecture-intelligence-orchestrator\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n"
);
const candOld = `- [ ] (candidate) \`ReviewResultCache.CoalesceAsync\` — follower may attach to leader whose \`Set\` was skipped under capacity, returning success without warming storage for subsequent manifests; locus: coalesce vs \`Set\` gate; input: 128-way pinned pressure during leader completion; wrong outcome: thundering herd on identical manifest; reachability: concurrent architecture-intelligence reviews on busy host.
- [ ] (candidate) \`ReviewSingleFlightCoordinator\` — leader cancellation after headers-only progress may leave in-flight key until timeout while tombstoned run blocks re-entry; locus: single-flight removal vs invalidate; input: cancel mid-coalesce then invalidate run; wrong outcome: permanent coalesce denial until TTL; reachability: operator cancel during long closed-loop review.
- [ ] (candidate) \`ClosedLoopArchitectureReasoningOrchestrator.Cache\` path — \`PinScope\` dual manifest may pin secondary storage key not written when primary \`Set\` fails silently; locus: composite pin vs single-key insert; input: full cache with mismatched primary/resolved manifests; wrong outcome: pin reservation without readable cache row; reachability: first full-run with client \`RunId\` under cache pressure.
- [ ] (candidate) \`ReviewCacheManifestBuilder.BuildContinueFromExistingRunCoalesceManifest\` — continue manifest hashes tenant+run+content but omits workspace/project drift in continue-only budget path; locus: continue coalesce hash; input: same run id moved across workspaces with identical sources; wrong outcome: cross-workspace cache hit; reachability: workspace transfer + continue-existing-run API.
- [ ] (candidate) \`ReviewResultCache.InvalidateForRun\` — flush on unpin may evict unrelated oldest unpinned entries under mixed pin pressure, evicting hot manifests; locus: \`OnStorageKeyFullyUnpinned\` eviction loop; input: mass unpin after deferred invalidations; wrong outcome: surprise cache misses for unrelated reviews; reachability: operator invalidates one run after batch pin during coalesce storm.`;
const candNew = `- [x] (valid-no-repro) \`ReviewResultCache.CoalesceAsync\` — follower when leader \`Set\` skipped under capacity — **cheap-disproof 2026-12-03 seed hunt (dry 2):** in-flight coalesce + capacity shedding; regression above.
- [x] (valid-no-repro) \`ReviewSingleFlightCoordinator\` — leader cancel + tombstone coalesce denial — **cheap-disproof 2026-12-03 seed hunt (dry 2):** leader removed on cancel; tombstone flight regression above.
- [x] (valid-no-repro) \`ClosedLoopArchitectureReasoningOrchestrator.Cache\` — dual \`PinScope\` without \`Set\` row — **cheap-disproof 2026-12-03 seed hunt (dry 2):** pin reservation contract.
- [x] (invalid) \`ReviewCacheManifestBuilder.BuildContinueFromExistingRunCoalesceManifest\` — workspace drift cross-workspace cache hit — **cheap-disproof 2026-12-03 seed hunt (dry 2):** tenant config in content hash; in-flight key contract above.
- [x] (valid-no-repro) \`ReviewResultCache.InvalidateForRun\` — unpin evicts unrelated unpinned LRU — **cheap-disproof 2026-12-03 seed hunt (dry 2):** \`MaxEntries\` eviction on unpin.

`;
const start = text.indexOf(candOld, zidx);
if (start < 0) throw new Error("candidates missing");
text = text.slice(0, start) + candNew + text.slice(start + candOld.length);
const reseed = `- [ ] (candidate) \`ReviewResultCache.TryGet\` — pinned entry past TTL may refresh expiry without re-checking tombstone when \`RunId\` normalized differently — locus: TTL refresh on pinned hit; input: hyphenated invalidate vs compact cached run id; wrong outcome: serve tombstoned logical run; reachability: concurrent invalidate + cache hit (reseed; hunt **10-27** family).
- [ ] (candidate) \`ClosedLoopArchitectureReasoningOrchestrator.ExecuteLiveReviewAsync\` — may \`Set\` continue manifest but omit dual partition when \`ReviewCacheStorageKind\` mismatches resolved run id — locus: storage kind wiring; input: client omits run id on continue path; wrong outcome: wrong cache partition; reachability: continue-existing-run without explicit run id (reseed).
- [ ] (candidate) \`ReviewCacheKeyBuilder.BuildInFlight\` — publish suffix on continue key may collide with storage key containing literal \`|publish=\` — locus: key delimiter; input: adversarial content hash; wrong outcome: coalesce cross-talk; reachability: fuzzed manifest hash (reseed).
- [ ] (candidate) \`ClosedLoopContinueRunSingleFlight.CoalesceAsync\` — separate map from review cache may admit two leaders for same continue key under races — locus: dual single-flight maps; input: continue + full-run same instant; wrong outcome: duplicate live reviews; reachability: mixed publish intent storm (reseed).
- [ ] (candidate) \`ReviewResultCachePinScope\` — dispose order may unpin before leader \`Set\` when orchestrator exits early on budget deny — locus: pin lifetime vs budget gate; input: budget exhausted mid-coalesce; wrong outcome: cache row evicted before persist; reachability: budget-capped pilot reviews (reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaOld =
  "- **id:** architecture-intelligence-orchestrator\n- **status:** open\n- **impact:** high\n- **aliases:** closed-loop orchestrator; review result cache; architecture intelligence\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.cs; ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.Cache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewResultCache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewCacheManifestBuilder.cs\n- **test-filter:** FullyQualifiedName~ClosedLoopArchitectureReasoningOrchestrator|FullyQualifiedName~ReviewResultCache|FullyQualifiedName~ReviewCacheManifestBuilder\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew =
  "- **id:** architecture-intelligence-orchestrator\n- **status:** open\n- **impact:** high\n- **aliases:** closed-loop orchestrator; review result cache; architecture intelligence\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.cs; ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.Cache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewResultCache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewCacheManifestBuilder.cs\n- **test-filter:** FullyQualifiedName~ClosedLoopArchitectureReasoningOrchestrator|FullyQualifiedName~ReviewResultCache|FullyQualifiedName~ReviewCacheManifestBuilder\n- **hunts:** 3\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "dry",
    zoneId: "architecture-intelligence-orchestrator",
    note: "arch-intel-orchestrator dry hunt 2 cheap-disproof 513/513",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], scriptOut);
console.log("ok");
