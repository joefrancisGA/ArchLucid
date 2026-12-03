const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: architecture-intelligence-orchestrator\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 3):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log low-yield streak on \`alert-simulation\` is **1× dry**, not **3×**.). Picker \`architecture-intelligence-orchestrator\` (\`seedHunt: true\` flag; five open monitors from 2026-11-17 reseed). Cheap-disproof closed five \`(candidate)\` rows — **valid-no-repro** \`CoalesceAsync\` leader persists via coalesce path and outer \`PinScope\` contract (\`CoalesceAsync_with_pinned_storage_key_retains_entry_under_cache_pressure_during_leader\`; Set capacity family hunt **2026-11-17**), **valid-no-repro** \`ReviewSingleFlightCoordinator\` follower recovery after leader cancel (\`ReviewResultCacheSingleFlightTests\` / \`CoalesceAsync_waiters_receive_leader_result_when_invalidate_tombstones_pinned_run_during_flight\`), **valid-no-repro** dual \`PinScope\` reports not-pinned when distinct-key cap reached (\`PinScope_dual_manifest_reports_not_pinned_when_distinct_key_cap_reached\`), **valid-no-repro** continue coalesce hash folds workspace via \`HashTenantConfiguration\` on embedded content manifest (\`BuildContinueFromExistingRunCoalesceManifest_changes_hash_when_source_text_changes\`), **valid-no-repro** \`OnStorageKeyFullyUnpinned\` oldest-unpinned eviction is intentional capacity contract (\`TryEvictOldestUnpinnedEntry\`; Nov-17 dry parity). Reseeded five pass-3 \`(candidate)\` monitors below. Scoped **513/513** picker filter (Release, \`RunAnalyzers=false\`). **This dry is 2/3** on \`architecture-intelligence-orchestrator\`. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace("**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n\n", "**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n");
const startNeedle = "- [ ] (candidate) `ReviewResultCache.CoalesceAsync` — follower may attach";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`ReviewResultCache.CoalesceAsync\` — follower attach when leader Set skipped under capacity — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** coalesce + pin contract; capacity regression family.
- [x] (valid-no-repro) \`ReviewSingleFlightCoordinator\` — leader cancel leaves in-flight key until TTL — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** single-flight recovery regressions.
- [x] (valid-no-repro) \`ClosedLoopArchitectureReasoningOrchestrator.Cache\` — dual PinScope without secondary Set — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** distinct-key cap tests.
- [x] (valid-no-repro) \`ReviewCacheManifestBuilder.BuildContinueFromExistingRunCoalesceManifest\` — workspace drift omitted — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** \`HashTenantConfiguration\` includes workspace.
- [x] (valid-no-repro) \`ReviewResultCache.InvalidateForRun\` — flush evicts unrelated hot manifests — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** intentional oldest-unpinned eviction.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`ReviewResultCache.TryGet\` — pinned entry refresh may extend TTL for tombstoned run id after deferred invalidation — locus: TTL refresh vs tombstone; input: unpin flush deferred; wrong outcome: stale hit; reachability: invalidate during coalesce (pass-3 reseed).
- [ ] (candidate) \`ClosedLoopArchitectureReasoningOrchestrator.RunAsync\` — omitted RunId coalesce may share flight with client-supplied id when content hash matches — locus: manifest partition; input: omit then supply id same sources; wrong outcome: wrong run identity reuse; reachability: API omit RunId (pass-3 reseed).
- [ ] (candidate) \`ReviewCacheManifestBuilder.Build\` — whitespace-only declared priorities hash may collide with empty list under normalization — locus: \`HashPriorities\`; input: \`["  "]\` vs \`[]\`; wrong outcome: cross-tenant cache bleed; reachability: closed-loop full run (pass-3 reseed; Nov-17 family).
- [ ] (candidate) \`ReviewResultCache.CoalesceAsync\` — follower may observe leader exception after partial Set when capacity rejects insert — locus: leader exception path vs cache row; input: Set throws after coalesce start; wrong outcome: followers see fault without cache warm; reachability: concurrent reviews (pass-3 reseed).
- [ ] (candidate) \`ReviewSingleFlightCoordinator\` — concurrent TryAdd losers may spin until leader timeout when leader never calls Set — locus: wait loop; input: hung leader without finally; wrong outcome: delayed thundering herd; reachability: cache pressure (pass-3 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** architecture-intelligence-orchestrator\n- **status:** open\n- **impact:** high\n- **aliases:** closed-loop orchestrator; review result cache; architecture intelligence\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.cs; ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.Cache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewResultCache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewCacheManifestBuilder.cs\n- **test-filter:** FullyQualifiedName~ClosedLoopArchitectureReasoningOrchestrator|FullyQualifiedName~ReviewResultCache|FullyQualifiedName~ReviewCacheManifestBuilder\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never";
const metaNew = "- **id:** architecture-intelligence-orchestrator\n- **status:** open\n- **impact:** high\n- **aliases:** closed-loop orchestrator; review result cache; architecture intelligence\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.cs; ArchLucid.Application/ArchitectureIntelligence/ClosedLoopArchitectureReasoningOrchestrator.Cache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewResultCache.cs; ArchLucid.Application/ArchitectureIntelligence/ReviewCacheManifestBuilder.cs\n- **test-filter:** FullyQualifiedName~ClosedLoopArchitectureReasoningOrchestrator|FullyQualifiedName~ReviewResultCache|FullyQualifiedName~ReviewCacheManifestBuilder\n- **hunts:** 3\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-hunt:** 2026-12-03\n- **last-bug:** never";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "architecture-intelligence-orchestrator", note: "dry hunt 3 architecture-intelligence-orchestrator 513/513", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
