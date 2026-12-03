const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass996_alert_simulation_dry4.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: alert-simulation\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (dry, hunt 4):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary =
  "2026-12-03 seed hunt (dry, hunt 4): no rotation (`shouldRotate: false`; streak on `agent-runtime-safety` is **1× dry**, not **3×**.). Picker **`alert-simulation`** (`seedHunt: true`; five open monitors from hunt **3** reseed). Cheap-disproof closed five `(candidate)` rows — **invalid** historical-window gate vs explicit `runId` (explicit path short-circuits before `ListRunsByProjectAsync`; regressions `GetContextsAsync_explicit_run_path_ignores_recent_run_count_before_listing`, `GetContextsAsync_when_explicit_run_id_set_does_not_list_runs_by_project_slug`, `SimulateAsync_WhenUseHistoricalWindowFalseButRunIdProvided_StillEvaluatesContexts`), **valid-no-repro** `CompareCandidates` exception filter order matches `Simulate` (sealed → `409`, validation → `400`; hunt **3** parity), **invalid** compare-to `GeneratePlanAsync` under batch `skipOnSealedHashFailure` (batch passes `comparedToRunId: null`; explicit compare fail-closed; hunt **#35** / `GetContextsAsync_when_explicit_compare_to_run_has_sealed_hash_failure_throws`), **valid-no-repro** `DistinctBy` after `OrderByDescending(CreatedUtc)` keeps first row per `RunId` (stable newest-first ordering; authority repair outside provider), **invalid** `StampSimulationScope` assigns caller `ScopeContext` tenant/workspace/project over client rule DTOs. Reseeded five follow-on `(candidate)` rows. Scoped **40/40** `AlertSimulationContextProviderTests` @ `8e105c6c17` (`RunAnalyzers=false`). No production code changed. **This dry is 3/3** on `alert-simulation` in the run log. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 3):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace(
  "## Zone: alert-simulation\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n",
  "## Zone: alert-simulation\n**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3\n\n"
);
const startNeedle = "- [ ] (candidate) `RuleSimulationService` — historical-window gate";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (invalid) \`RuleSimulationService\` — historical-window gate may evaluate zero contexts when explicit \`runId\` is outside the recent-run window but still committed — **cheap-disproof 2026-12-03 seed hunt (dry 4):** explicit run bypasses window listing; regressions above.
- [x] (valid-no-repro) \`AlertSimulationController.CompareCandidates\` — validation catch ordering with simulate — **cheap-disproof 2026-12-03 seed hunt (dry 4):** intentional parity with \`Simulate\`.
- [x] (invalid) \`AlertSimulationContextProvider.BuildContextAsync\` — compare-to under batch skip sealed hash — **cheap-disproof 2026-12-03 seed hunt (dry 4):** batch omits compare id; explicit path fail-closed.
- [x] (valid-no-repro) \`AlertSimulationContextProvider.GetContextsAsync\` — \`DistinctBy\` tie on \`CreatedUtc\` — **cheap-disproof 2026-12-03 seed hunt (dry 4):** descending order keeps first row per \`RunId\`.
- [x] (invalid) \`AlertSimulationController.ScopeStamp\` — foreign tenant on rule body — **cheap-disproof 2026-12-03 seed hunt (dry 4):** scope stamp overwrites DTO ids from JWT scope.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`RuleSimulationService.SimulateAsync\` — \`UseHistoricalWindow: false\` with non-null \`RunId\` may still pass \`ComparedToRunId\` into batch-style skip semantics — locus: simulate request wiring; input: explicit run plus compare on archived baseline; wrong outcome: compare dropped silently; reachability: operator simulate with comparison toggle (reseed).
- [ ] (candidate) \`AlertSimulationContextProvider.BuildContextAsync\` — \`FindingsSnapshotMatchesGoldenManifest\` false may return null on primary while compare branch already loaded — locus: findings guard ordering; input: drifted snapshot id on primary only; wrong outcome: throw vs null inconsistency; reachability: catalog repair on simulation (reseed).
- [ ] (candidate) \`FilterRecommendationsForSimulationScope\` — recommendations with matching scope but empty title may still bind to simulation context — locus: recommendation filter; input: placeholder title row; wrong outcome: noisy alert candidates; reachability: learning-assisted simulation (reseed).
- [ ] (candidate) \`AlertSimulationController.Simulate\` — audit \`LogAsync\` failure after successful simulation may leave client with 200 while audit metric missing — locus: audit best-effort path; input: audit store outage; wrong outcome: compliance gap; reachability: simulate happy path (reseed; hunt **3** family).
- [ ] (candidate) \`IImprovementAdvisorService.GeneratePlanAsync\` comparison overload invoked when comparison manifest ordering reversed — locus: comparison service base/target; input: swapped baseline/latest ids; wrong outcome: inverted plan deltas; reachability: compared-to dry runs (reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock =
  "- **id:** alert-simulation\n- **status:** open\n- **impact:** high\n- **aliases:** alert sim; simulation context\n- **paths:** ArchLucid.Api/Controllers/Alerts/AlertSimulationController.cs; ArchLucid.Persistence/Alerts/Simulation/AlertSimulationContextProvider.cs\n- **test-filter:** FullyQualifiedName~AlertSimulationContextProviderTests\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew =
  "- **id:** alert-simulation\n- **status:** open\n- **impact:** high\n- **aliases:** alert sim; simulation context\n- **paths:** ArchLucid.Api/Controllers/Alerts/AlertSimulationController.cs; ArchLucid.Persistence/Alerts/Simulation/AlertSimulationContextProvider.cs\n- **test-filter:** FullyQualifiedName~AlertSimulationContextProviderTests\n- **hunts:** 4\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "dry",
    zoneId: "alert-simulation",
    note: "alert-simulation dry hunt 4 cheap-disproof 40/40",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], scriptOut);
console.log("ok");
