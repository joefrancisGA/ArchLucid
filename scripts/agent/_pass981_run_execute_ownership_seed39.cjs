const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: run-execute-ownership\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only pass-39):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Automatic set-1 picker \`run-execute-ownership\` (\`seedHunt: true\`). Cheap-disproof closed five open reseed \`(candidate)\` monitors from 2026-11-22 hit follow-on — **valid-no-repro** selective outer \`catch (RunNotFoundException)\` records \`RunFailed\` before rethrow (parity \`ExecuteRunAsync\`; applies before acquire too); **valid-no-repro** live schedule clear guards before acquire (\`ExecuteSelectiveRunAsync_does_not_acquire_ownership_when_live_schedule_clears_immediately_before_acquire\` family); **valid-no-repro** renewal quiet \`ConflictException\` cancel (TB-943; \`BeginRenewalScope_cancels_linked_execute_token_when_renewal_loses_lease\`); **valid-no-repro** acquire drain rollback SQL release (hunt **293** pass 10); **valid-no-repro** non-Guid selective path skips lease when \`TryParseRunGuid\` fails by design. No row promoted hunt-ready; reseeded five pass-39 \`(candidate)\` rows below. Scoped **88/88** filter (Release, \`RunAnalyzers=false\`). Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-22 seed hunt (seed→hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace(
  "**Hunts:** 1 · **Bugs found:** 1 · **Consecutive dry hunts:** 0\n\n",
  "**Hunts:** 2 · **Bugs found:** 1 · **Consecutive dry hunts:** 0\n\n",
);
const startNeedle = "- [ ] (candidate) `ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync` — outer `RunNotFound` catch should record audit";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — outer \`RunNotFound\` catch should record audit when the run vanishes before ownership acquire — **cheap-disproof 2026-12-03 seed hunt seed-only pass-39:** shared outer \`catch\` records \`RunFailed\`; \`does_not_acquire_ownership_when_run_deleted_immediately_before_acquire\`.
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunOwnedCoreAsync\` — delete prep may run when live forced-task list empties after acquire — **cheap-disproof 2026-12-03 seed hunt seed-only pass-39:** schedule-clear guards before acquire; owned-core \`ResolveLiveForcedTasksOrThrow\`.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseRenewalScope.RunRenewalLoopAsync\` — quiet \`ConflictException\` from \`RenewAsync\` — **cheap-disproof 2026-12-03 seed hunt seed-only pass-39:** intentional TB-943 cancel contract.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — nested fault during drain-initiated rollback — **cheap-disproof 2026-12-03 seed hunt seed-only pass-39:** unified \`catch\` + drain rollback regressions (hunt **293**).
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — non-Guid \`runId\` bypasses ownership shell — **cheap-disproof 2026-12-03 seed hunt seed-only pass-39:** intentional no-lease path when guid parse fails; eligibility gates still run.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteRunAsync\` — duplicate \`EnsureExecuteRunEligibleBeforeOwnershipAcquireAsync\` may hide eligibility drift between back-to-back checks — locus: lines 102–103; input: run deleted between duplicate awaits; wrong outcome: acquire after stale validation; reachability: full execute ownership (pass-39 reseed).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — repeated eligibility/forced-task guards before acquire may still race schedule mutation — locus: pre-acquire block; input: task delete after final guard; wrong outcome: acquire with stale forced set; reachability: selective rerun (pass-39 reseed).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — post-SQL \`IsDraining\` re-check throws after successful admit — locus: drain flip; input: rolling deploy during slow acquire; wrong outcome: rollback vs admitted execute race; reachability: host drain (pass-39 reseed).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.ReleaseAsync\` — holder id fallback when registry pin evicted — locus: \`ResolveHolderInstanceId\`; input: drain mid-release; wrong outcome: SQL release targets wrong holder; reachability: orchestrator \`finally\` (pass-39 reseed).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteRunCoreAsync\` — ownership disabled multi-replica execute without lease — locus: \`IsEnabled\` false; input: in-memory demo hosts; wrong outcome: duplicate agent work; reachability: dev/demo (pass-39 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** run-execute-ownership\n- **status:** open\n- **impact:** high\n- **aliases:** run execute lease; execute ownership; orchestration ownership\n- **paths:** ArchLucid.Application/Runs/Orchestration/ArchitectureRunExecuteOrchestrator.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseService.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseRenewalScope.cs\n- **test-filter:** FullyQualifiedName~RunExecuteOwnership|FullyQualifiedName~ArchitectureRunExecuteOrchestrator\n- **hunts:** 1\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-11-22\n- **last-bug:** 2026-11-22";
const metaNew = "- **id:** run-execute-ownership\n- **status:** open\n- **impact:** high\n- **aliases:** run execute lease; execute ownership; orchestration ownership\n- **paths:** ArchLucid.Application/Runs/Orchestration/ArchitectureRunExecuteOrchestrator.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseService.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseRenewalScope.cs\n- **test-filter:** FullyQualifiedName~RunExecuteOwnership|FullyQualifiedName~ArchitectureRunExecuteOrchestrator\n- **hunts:** 2\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** 2026-11-22";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "seed-only", zoneId: "run-execute-ownership", note: "seed-only pass-39 run-execute-ownership 88/88", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
