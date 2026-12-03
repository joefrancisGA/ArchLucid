const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass993_run_execute_ownership_seed.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: run-execute-ownership\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log streak on \`application-analysis\` cleared after hit). Picker **\`run-execute-ownership\`** (\`seedHunt: true\`; **0** open picker rows after hunt **2026-11-22** reseed). Cheap-disproof closed five header \`(candidate)\` monitors — **valid-no-repro** outer \`catch (RunNotFoundException)\` already records \`RunFailed\` before acquire (new regressions \`ExecuteSelectiveRunAsync_records_RunFailed_baseline_audit_when_run_missing_on_initial_load\` and \`ExecuteSelectiveRunAsync_records_RunFailed_baseline_audit_when_run_deleted_immediately_before_acquire\`), **valid-no-repro** \`ResolveLiveForcedTasksOrThrow\` before destructive deletes when schedule empties after acquire, **valid-no-repro** renewal \`ConflictException\` quiet cancel (TB-943; hunt **116**), **valid-no-repro** acquire unified rollback on drain/nested faults (hunt **293** pass 10), **valid-no-repro** non-parseable run ids skip ownership shell by design when \`TryParseRunGuid\` fails. Reseeded five follow-on \`(candidate)\` rows. Scoped filter **90/90** on worktree @ \`c6329faa08\` (\`RunAnalyzers=false\`). No production code changed. Private beta: n/a (regression-only audit parity documentation).

`;
const insertAt = text.indexOf("2026-11-22 seed hunt (seed→hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const candOld = `- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — outer \`RunNotFound\` catch should record audit when the run vanishes before ownership acquire (initial eligibility loads only) — locus: selective entry \`catch\`; input: run deleted before \`AcquireAsync\`; wrong outcome: missing \`RunFailed\` row on API not-found; reachability: Operator selective rerun on deleted run id.
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunOwnedCoreAsync\` — delete prep may run when live forced-task list empties after acquire but before \`ExecuteRunCoreAsync\` — locus: \`ResolveLiveForcedTasksOrThrow\` after owned reload; input: schedule cleared mid-selective; wrong outcome: exception after destructive prep; reachability: concurrent task-row delete during selective rerun.
- [ ] (candidate) \`RunExecuteOwnershipLeaseRenewalScope.RunRenewalLoopAsync\` — quiet \`ConflictException\` from \`RenewAsync\` cancels execute without surfacing renewal loss to orchestrator outcome — locus: conflict catch in renew loop; input: peer steals lease; wrong outcome: execute abort without operator-visible renewal reason; reachability: multi-instance agent execute hosts (monitor; hunt **116** TB-943).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — nested fault during drain-initiated rollback may skip SQL release while clearing local pin — locus: rollback catch after \`TryAdmit\`; input: shutdown drain during slow acquire; wrong outcome: orphan SQL holder row; reachability: host drain during agent execute (monitor; hunt **293**).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — non-Guid \`runId\` bypasses ownership shell but still runs owned-core prep when ownership enabled globally — locus: \`TryParseRunGuid\` gate; input: legacy formatted run id selective request; wrong outcome: prep/destructive steps without lease when parse fails; reachability: legacy run id keys in operator selective rerun.`;
const candNew = `- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — outer \`RunNotFound\` catch should record audit when the run vanishes before ownership acquire — **cheap-disproof 2026-12-03 seed hunt:** outer catch records audit; regressions \`ExecuteSelectiveRunAsync_records_RunFailed_baseline_audit_when_run_missing_on_initial_load\` and \`ExecuteSelectiveRunAsync_records_RunFailed_baseline_audit_when_run_deleted_immediately_before_acquire\`.
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunOwnedCoreAsync\` — delete prep when live forced-task list empties after acquire — **cheap-disproof 2026-12-03 seed hunt:** \`ResolveLiveForcedTasksOrThrow\` throws before \`DeleteForRunTaskAsync\` loop.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseRenewalScope.RunRenewalLoopAsync\` — quiet \`ConflictException\` from \`RenewAsync\` — **cheap-disproof 2026-12-03 seed hunt:** intentional TB-943; hunt **116** pass 8.
- [x] (valid-no-repro) \`RunExecuteOwnershipLeaseService.AcquireAsync\` — nested fault during drain-initiated rollback — **cheap-disproof 2026-12-03 seed hunt:** unified \`catch\` releases SQL when \`acquired\`; hunt **293** pass 10.
- [x] (valid-no-repro) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — non-Guid \`runId\` bypasses ownership shell — **cheap-disproof 2026-12-03 seed hunt:** ownership requires parseable \`runGuid\`; non-Guid ids use non-lease path by contract.

- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteRunAsync\` — duplicate \`EnsureExecuteRunEligibleBeforeOwnershipAcquireAsync\` back-to-back before \`AcquireAsync\` — locus: owned entry path; input: full execute with ownership enabled; wrong outcome: redundant eligibility round-trips / TOCTOU ambiguity; reachability: standard agent execute (reseed monitor).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — triple pre-acquire eligibility + forced-task validation pairs — locus: lines before \`AcquireAsync\`; input: selective rerun under contention; wrong outcome: excess DB load or masked missing check; reachability: selective operator rerun (reseed).
- [ ] (candidate) \`ArchitectureRunExecuteOrchestrator.ExecuteSelectiveRunAsync\` — \`ConflictException\` and \`NoScheduledAgentTasksException\` paths lack \`RunFailed\` baseline audit — locus: exceptions outside \`RunNotFound\` catch; input: committed run or empty schedule; wrong outcome: operator-visible failure without audit row; reachability: selective rerun guard failures (reseed).
- [ ] (candidate) \`RunExecuteOwnershipReconciliationService.ReconcileExpiredLeasesAsync\` — expired lease reclaimed while run still \`WaitingForResults\` with partial agent results — locus: status transition after steal; input: worker death mid-batch; wrong outcome: run stuck without active lease; reachability: multi-instance execute + reconciliation timer (reseed).
- [ ] (candidate) \`RunExecuteOwnershipLeaseService.ReleaseAsync\` — SQL \`TryReleaseAsync\` fault after \`ReleaseAllHeldByThisInstanceAsync\` cleared local pin — locus: release ordering; input: shutdown drain with repository fault; wrong outcome: stale SQL holder until TTL; reachability: graceful shutdown (reseed).`;
if (!text.includes(candOld)) throw new Error("candidates missing");
text = text.replace(candOld, candNew);
const metaOld = `- **id:** run-execute-ownership
- **status:** open
- **impact:** high
- **aliases:** run execute lease; execute ownership; orchestration ownership
- **paths:** ArchLucid.Application/Runs/Orchestration/ArchitectureRunExecuteOrchestrator.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseService.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseRenewalScope.cs
- **test-filter:** FullyQualifiedName~RunExecuteOwnership|FullyQualifiedName~ArchitectureRunExecuteOrchestrator
- **hunts:** 1
- **bugs-found:** 1
- **consecutive-dry-hunts:** 0
- **last-hunt:** 2026-11-22
- **last-bug:** 2026-11-22
- **code-changed-since:** no
- **related-pd-tb:** none`;
const metaNew = `- **id:** run-execute-ownership
- **status:** open
- **impact:** high
- **aliases:** run execute lease; execute ownership; orchestration ownership
- **paths:** ArchLucid.Application/Runs/Orchestration/ArchitectureRunExecuteOrchestrator.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseService.cs; ArchLucid.Application/Runs/ExecuteOwnership/RunExecuteOwnershipLeaseRenewalScope.cs
- **test-filter:** FullyQualifiedName~RunExecuteOwnership|FullyQualifiedName~ArchitectureRunExecuteOrchestrator
- **hunts:** 2
- **bugs-found:** 1
- **consecutive-dry-hunts:** 1
- **last-hunt:** 2026-12-03
- **last-bug:** 2026-11-22
- **code-changed-since:** yes
- **related-pd-tb:** none`;
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
const headerOld = "## Zone: run-execute-ownership\n**Hunts:** 1 · **Bugs found:** 1 · **Consecutive dry hunts:** 0";
const headerNew = "## Zone: run-execute-ownership\n**Hunts:** 2 · **Bugs found:** 1 · **Consecutive dry hunts:** 1";
if (text.includes(headerOld)) text = text.replace(headerOld, headerNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "seed-only",
    zoneId: "run-execute-ownership",
    note: "run-execute-ownership seed-only 90/90 audit regressions",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_1.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl",
      "ArchLucid.Application.Tests/Orchestration/ArchitectureRunExecuteOrchestratorSelectiveOwnershipTests.cs",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.writeFileSync(scriptOut, fs.readFileSync(process.argv[1], "utf8"));
console.log("ok");
