const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: run-execute-ownership\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 seed hunt (seed-only pass-38):";
if (text.indexOf(guard, zidx, 15000) >= 0) { console.log("already patched"); process.exit(0); }
const diary = `${guard} automatic set-1 picker \`run-execute-ownership\` (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Post–catalog-reset re-read of orchestrator acquire shells and \`RunExecuteOwnershipLeaseService\` admission/renew/release. Cheap-disproof closed five open reseed \`(candidate)\` monitors — **valid-no-repro** selective \`RunNotFoundException\` before \`AcquireAsync\` still records \`RunFailed\` via shared outer \`catch\` (parity with full execute; regressions \`ExecuteSelectiveRunAsync_does_not_acquire_ownership_when_run_deleted_immediately_before_acquire\`); **valid-no-repro** owned-core prep after live schedule clears (\`does_not_acquire_ownership_when_live_schedule_clears_immediately_before_acquire\` family); **valid-no-repro** renewal \`ConflictException\` quiet cancel (TB-943; \`BeginRenewalScope_cancels_linked_execute_token_when_renewal_loses_lease\`); **valid-no-repro** acquire rollback after SQL row + drain re-check (hunt **293** pass 10); **valid-no-repro** non-Guid selective path skips lease by design when \`TryParseRunGuid\` fails while eligibility gates still run on string id (\`ArchitectureRunAuthorityReader\` guid parse). No row promoted hunt-ready; reseeded five pass-38 \`(candidate)\` rows below. Scoped **88/88** filter (Release, \`RunAnalyzers=false\`). Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-22 seed hunt (seed→hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync` — outer `RunNotFound` catch should record audit";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — outer \`RunNotFound\` catch should record audit when the run vanishes before ownership acquire — **cheap-disproof 2026-12-02 seed hunt seed-only pass-38:** shared outer \`catch\` records \`RunFailed\`; regressions above.
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunOwnedCoreAsync\` — delete prep may run when live forced-task list empties after acquire — **cheap-disproof 2026-12-02 seed hunt seed-only pass-38:** immediate-before-acquire schedule guards; owned-core \`ResolveLiveForcedTasksOrThrow\`.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseRenewalScope.RunRenewalLoopAsync\` — quiet \`ConflictException\` from \`RenewAsync\` — **cheap-disproof 2026-12-02 seed hunt seed-only pass-38:** intentional TB-943 cancel contract.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — nested fault during drain-initiated rollback — **cheap-disproof 2026-12-02 seed hunt seed-only pass-38:** unified \`catch\` + SQL release with \`CancellationToken.None\`.
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — non-Guid \`runId\` bypasses ownership shell — **cheap-disproof 2026-12-02 seed hunt seed-only pass-38:** intentional no-lease path when guid parse fails; eligibility still enforced.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteRunAsync\` — duplicate \`EnsureExecuteRunEligibleBeforeOwnershipAcquireAsync\` back-to-back may hide divergent eligibility if first and second load disagree — locus: lines 102–103; input: run deleted between duplicate awaits; wrong outcome: second check skipped on fast path; reachability: full execute ownership acquire (pass-38 reseed).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — triple duplicate \`EnsureSelectiveExecuteStillEligibleAsync\` / \`EnsureSelectiveForcedTasksStillResolvableAsync\` before acquire may mask schedule drift — locus: owned-path gate block; input: task row delete between repeated checks; wrong outcome: acquire after stale validation; reachability: selective rerun with ownership enabled (pass-38 reseed).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — post-SQL \`IsDraining\` re-check throws after successful \`TryAcquireOrRenewAsync\` — locus: lines 91–96; input: drain flips between SQL success and admission complete; wrong outcome: rollback path vs admitted execute race; reachability: rolling deploy during agent execute (pass-38 reseed).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.ReleaseAsync\` — \`ResolveHolderInstanceId\` falls back to current process id when pin evicted mid-\`ReleaseAsync\` — locus: holder resolution; input: \`ReleaseAllHeldByThisInstanceAsync\` during orchestrator \`finally\`; wrong outcome: SQL release targets wrong holder id; reachability: host drain with in-flight execute (pass-38 reseed; hunt **116**).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteRunCoreAsync\` — ownership-disabled Guid run may still execute concurrently across replicas without lease — locus: \`IsEnabled\` false branch; input: in-memory storage or disabled option with multi-tab execute; wrong outcome: duplicate agent work; reachability: dev/demo in-memory hosts (pass-38 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /(\*\*Hunts:\*\* )1( · \*\*Bugs found:\*\* 1 · \*\*Consecutive dry hunts:\*\* 0\n\n)(?=2026-12-02 seed hunt \(seed-only pass-38\):)/,
  "$12 · **Bugs found:** 1 · **Consecutive dry hunts:** 0\n\n",
);
text = text.replace(
  /- \*\*id:\*\* run-execute-ownership\n- \*\*status:\*\* open[\s\S]*?- \*\*hunts:\*\* 1\n/,
  (m) => m.replace("- **hunts:** 1", "- **hunts:** 2"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 1,
  outcome: "seed-only",
  zoneId: "run-execute-ownership",
  note: "seed-only pass-38 run-execute-ownership",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
