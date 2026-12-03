const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: commit-output-integrity\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const nextZone = text.indexOf("\n## Zone:", zidx + zoneMarker.length);
const zend = nextZone < 0 ? text.length : nextZone;
if (text.slice(zidx, zend).includes("2026-12-03 thorough hunt (dry, hunt 3):")) {
  console.log("already patched in zone");
  process.exit(0);
}
const diary = `2026-12-03 thorough hunt (dry, hunt 3): no rotation (\`shouldRotate: false\`; streak on \`content-safety-admission\` is **3/3 dry** — park eligible on a future pick, not this rotation). Picker **\`commit-output-integrity\`** (catalog **unseeded**; **5** open \`(candidate)\` rows from hunt **2** reseed). Cheap-disproof closed all five — **valid-no-repro** \`TraceId\` \`StringComparer.Ordinal\` final tie-break (deterministic lexicographic pick; regression \`Select_when_same_attempt_created_utc_and_rank_tie_prefers_lexicographically_greater_trace_id\`), **valid-no-repro** \`canonicalRunId\` trace load vs caller \`runId\` pins (hunt **348**/**79**/**302** parity), **valid-no-repro** non-\`Real\` structural mode skips quality gate (intentional guard at evaluator entry), **valid-no-repro** evidence referential integrity when \`runHeader\` null (hunt **306**/**349** guard), **invalid** warned-over-rejected upsert drift ( \`QualityPreferenceRank\` descending; regressions \`Select_when_same_attempt_quality_rejected_rejected_outcome_and_warned_prefers_warned_trace\` / **1612**/**1613** family). Reseeded five pass-#3 \`(candidate)\` monitors. Scoped filter **68/68** Application + **49/49** Core selector @ \`e20d09a3c9\` (\`RunAnalyzers=false\`). Zone consecutive dry **2/3**. No production code changed. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 2):", zidx);
if (insertAt < 0 || insertAt > zend) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed = `- [x] (valid-no-repro) \`AgentExecutionTraceLatestPerTaskSelector.Select\` — \`TraceId\` tie-break uses \`StringComparer.Ordinal\` — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** final deterministic tie-break only; lexicographic regression.\n- [x] (valid-no-repro) \`CommitOutputIntegrityService.EnsurePassOrThrowAsync\` — trace load uses \`canonicalRunId\` while pin evaluators use caller \`runId\` — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** hunt **348**/**79**/**302** orchestrator pairing.\n- [x] (valid-no-repro) \`RealCommitAgentOutputQualityGateEvaluator.GetBlockingReasons\` — non-\`Real\` structural mode bypasses quality gate — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** intentional \`StructuralExecutionMode.Real\` guard.\n- [x] (valid-no-repro) \`CommitOutputIntegrityService.EnsurePassOrThrowAsync\` — evidence referential integrity skipped when \`runHeader\` null — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** hunt **306**/**349** intentional guard.\n- [x] (invalid) \`AgentExecutionTraceLatestPerTaskSelector.Select\` — duplicate rows same attempt prefer warned over rejected when \`QualityRejected\` only on older row — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** \`QualityPreferenceRank\` semantics + regression family **1612**/**1613**.\n\n`;
const reseed = `- [ ] (candidate) \`CommitOutputIntegrityService.EnsurePassOrThrowAsync\` — agent quality gate runs after assumption ack load but before trace repository read — locus: ordering ~188–205; input: rejected traces would block after ack I/O spent; wrong outcome: late fail; reachability: ADR 0099 gate map monitor (pass-3 reseed).\n- [ ] (candidate) \`RealCommitAgentOutputQualityGateEvaluator.GetBlockingReasons\` — \`PilotStrict\` with zero traces returns empty — locus: empty-trace branch; input: Real commit with no persisted traces; wrong outcome: seal without gate; reachability: regression \`GetBlockingReasons_when_real_pilot_strict_has_no_traces_returns_reason\` drift (pass-3 reseed).\n- [ ] (candidate) \`AgentExecutionTraceLatestPerTaskSelector.Select\` — \`GroupBy\` task key \`OrdinalIgnoreCase\` chains unlike-casing tasks — locus: \`GetLatestPerTaskKey\` vs pin keys; input: task ids differing only by casing; wrong outcome: wrong retry chain; reachability: regression \`Select_when_task_id_differs_only_by_casing_chains_retries\` monitor (pass-3 reseed).\n- [ ] (candidate) \`CommitOutputIntegrityService.EnsurePassOrThrowAsync\` — unsupported semantic hold runs before finalize scorecard — locus: judge vs scorecard ordering; input: Unsupported band promotion; wrong outcome: persist before scorecard; reachability: architecture test ordering (pass-3 reseed).\n- [ ] (candidate) \`AgentExecutionTraceLatestPerTaskSelector.Select\` — negative \`AttemptIndex\` wins when newer \`CreatedUtc\` on attempt zero — locus: \`OrderByDescending AttemptIndex\` first; input: negative index upsert drift; wrong outcome: stale attempt wins; reachability: regression \`Select_when_negative_attempt_index_does_not_win_over_attempt_zero\` (pass-3 reseed).\n\n`;
const oldOpenStart = text.indexOf("- [ ] (candidate) `AgentExecutionTraceLatestPerTaskSelector.Select` — `TraceId` tie-break", zidx);
const oldOpenEnd = text.indexOf("2026-11-04 thorough hunt (dry, hunt 349):", oldOpenStart);
if (oldOpenStart < 0 || oldOpenEnd < 0) throw new Error("open rows");
text = text.slice(0, oldOpenStart) + closed + reseed + text.slice(oldOpenEnd);
text = text.replace("**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1", "**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2");
const metaStart = text.indexOf("- **id:** commit-output-integrity\n", zidx);
if (metaStart < 0) throw new Error("meta start");
const metaEnd = text.indexOf("- **code-changed-since:**", metaStart);
const metaBlock = text.slice(metaStart, metaEnd + "- **code-changed-since:** yes\n".length);
const metaNew = metaBlock
  .replace("- **hunts:** 0\n", "- **hunts:** 3\n")
  .replace("- **consecutive-dry-hunts:** 0\n", "- **consecutive-dry-hunts:** 2\n")
  .replace("- **last-hunt:** never\n", "- **last-hunt:** 2026-12-03\n")
  .replace("- **code-changed-since:** yes\n", "- **code-changed-since:** no\n");
text = text.slice(0, metaStart) + metaNew + text.slice(metaStart + metaBlock.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "dry",
    zoneId: "commit-output-integrity",
    note: "commit-output-integrity dry hunt 3 68+49 scoped",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
