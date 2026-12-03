const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-agents\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 4):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 20000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log streak on \`extraction-router\` is **1× seed-only**, not **3×**.). Picker **\`application-agents\`** (\`seedHunt: true\`; five open monitor rows). Cheap-disproof closed all five — **valid-no-repro** null \`selection\` returns execution without stripping execution-carried selection snapshots (intentional early return; TB-2106), **valid-no-repro** \`DerivePromptPackVersion\` dedupes via \`HashSet\` (\`StringComparer.OrdinalIgnoreCase\`), **invalid** unnamed multi-region service gets one consolidated warning (regression \`EnrichAsync_validates_each_request_region_constraint_when_service_region_missing\`), **valid-no-repro** \`TruncatePreview\` adjusts cut for surrogate pairs (regression \`Projection_and_trace_fallback_truncate_at_a_complete_unicode_character\`), **valid-no-repro** isotonic PAV pooling cliffs (regression \`BuildIsotonicKnots_pools_adjacent_violators_instead_of_lifting_them_to_the_block_max\`). Reseeded five pass-4 \`(candidate)\` monitors below. Scoped \`FullyQualifiedName~Application.Tests.Agents\` **192/192** @ \`53ac2d4d05\` (\`RunAnalyzers=false\`). **This dry completes 3/3** consecutive dry on \`application-agents\` (catalog may park on next pick). Private beta: n/a.\n\n`;
const headerFrom = "## Zone: application-agents\n**Hunts:** 3 · **Bugs found:** 1 · **Consecutive dry hunts:** 2\n";
const headerTo = "## Zone: application-agents\n**Hunts:** 4 · **Bugs found:** 1 · **Consecutive dry hunts:** 3\n";
if (!text.includes(headerFrom)) throw new Error("header missing");
text = text.replace(headerFrom, headerTo);
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 2):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `ReviewRunEngineProvenanceMerger.MergeSelectionWithExecution` — null `selection` returns execution";
const endNeedle = "2026-11-17 seed hunt (seed→hit):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds");
const closed = `- [x] (valid-no-repro) \`ReviewRunEngineProvenanceMerger.MergeSelectionWithExecution\` — null selection preserves execution snapshots — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** TB-2106 early return.
- [x] (valid-no-repro) \`ReviewRunEngineProvenanceAggregator.DerivePromptPackVersion\` — mixed label styles inflate version chrome — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** \`HashSet\` dedupe.
- [x] (invalid) \`AgentResultRegionMismatchEnricher.AppendRegionWarnings\` — duplicate warnings per request region — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** regression \`EnrichAsync_validates_each_request_region_constraint_when_service_region_missing\`.
- [x] (valid-no-repro) \`AgentToolInvocationRecordProjector.TruncatePreview\` — surrogate split at 160 chars — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** regression \`Projection_and_trace_fallback_truncate_at_a_complete_unicode_character\`.
- [x] (invalid) \`AgentConfidenceCalibrator.BuildIsotonicKnots\` — calibration cliffs — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** intentional PAV pooling; regression \`BuildIsotonicKnots_pools_adjacent_violators_instead_of_lifting_them_to_the_block_max\`.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`CrossAgentProposalConsistencyEnricher.EnrichAsync\` — consistency gate order vs topology consensus when Cost-only relationship survives — locus: enricher ordering; input: dual-model Cost/Topology with conflicting service id; wrong outcome: false-negative consistency pass; reachability: dual-model agent batch (pass-4 reseed).
- [ ] (candidate) \`ModelExecutionProfileResolver.ResolveForRunCreateAsync\` — tenant override and workspace override precedence when both set — locus: cascade merge; input: conflicting profile ids; wrong outcome: wrong deployment on run create; reachability: model profile UI (pass-4 reseed).
- [ ] (candidate) \`EvidenceProposalPromoter.PromoteAsync\` — duplicate curator proposal ids skip second promotion silently — locus: idempotency; input: replay same proposal id; wrong outcome: operator sees single row but audit expects bump; reachability: evidence curation replay (pass-4 reseed).
- [ ] (candidate) \`RunToolInvocationForensicsBuilder.Build\` — trace sort when \`CreatedUtc\` ties on millisecond — locus: stable ordering; input: parallel agent traces; wrong outcome: nondeterministic forensics row order; reachability: run forensics export (pass-4 reseed).
- [ ] (candidate) \`ProposedEvidencePayloadValidator.TryParse\` — unknown \`Type\` token fails entire batch when one row invalid — locus: batch parse; input: mixed valid/invalid types in array; wrong outcome: good rows dropped; reachability: curated evidence LLM output (pass-4 reseed).

`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaBlock = "- **id:** application-agents\n- **status:** unseeded\n- **impact:** medium\n- **aliases:** application agents; agent handlers wiring\n- **paths:** ArchLucid.Application/Agents/\n- **test-filter:** FullyQualifiedName~Application.Tests.Agents\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never";
const metaNew = "- **id:** application-agents\n- **status:** open\n- **impact:** medium\n- **aliases:** application agents; agent handlers wiring\n- **paths:** ArchLucid.Application/Agents/\n- **test-filter:** FullyQualifiedName~Application.Tests.Agents\n- **hunts:** 4\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-03\n- **last-bug:** 2026-11-17\n- **code-changed-since:** no";
if (!text.includes(metaBlock)) throw new Error("meta missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "application-agents", note: "application-agents dry hunt 4 192/192 cheap-disproof 5", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
