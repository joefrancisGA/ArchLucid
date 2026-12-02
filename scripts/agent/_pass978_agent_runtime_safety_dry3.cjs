const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: agent-runtime-safety\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 thorough hunt (dry, hunt 3):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Picker \`agent-runtime-safety\` (\`seedHunt: true\`; five open monitors from 2026-11-17 dry reseed). Cheap-disproof closed five \`(candidate)\` rows — **valid-no-repro** header \`SanitizeHeaderIdentifier\` escape-then-scalar path matches outside-quarantine contract (regression family \`AppendRunHeader_*_neutralizes_embedded_customer_content_*_marker\`), **valid-no-repro** whitespace-only \`AnalyzeAsync\` short-circuit is intentional empty-text allow (non-empty stages still exercise SDK/breaker), **valid-no-repro** \`DegradedAllowAsync\` category-null \`Allowed\` on circuit-open fail-open is contract with audit \`ContentSafetyCircuitDegradedFallback\` (regression \`When_circuit_open_and_not_FailClosedOnSdkError_allows_with_scrub\`), **valid-no-repro** architecture constraints and task objective both use \`RedactAndEscape\` inside TB-949 quarantine sections (regression \`TopologyUserPrompt_neutralizes_embedded_end_marker_in_persisted_task_objective_built_before_sanitize\`), **valid-no-repro** technology ledger block uses field sanitize plus \`EscapeEmbeddedMarkers\` on composed ledger text (regression \`AppendLedgerContext_neutralizes_embedded_customer_content_end_marker_in_technology_name\`). Reseeded five pass-3 monitor rows below. Scoped filter **515/585** (**70** tab/header CRLF line-split harness failures on Windows — not promoted; hunt **189** parity). **This dry is 2/3** on \`agent-runtime-safety\`. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace("**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n\n", "**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n");
const startNeedle = "- [ ] (candidate) `AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier` — header identifiers sanitized";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier\` — header identifiers sanitized with marker escape then scalar wrap may double-wrap quarantined \`RunId\`/\`TaskId\` lines differently from evidence scalars — **cheap-disproof 2026-12-02 thorough hunt (dry, hunt 3):** outside-quarantine contract; \`AppendRunHeader\` regression family.
- [x] (valid-no-repro) \`AzureContentSafetyGuard.AnalyzeAsync\` — whitespace-only prompts return early allowed without invoking Azure SDK, so circuit breaker never observes SDK health for empty stages — **cheap-disproof 2026-12-02 thorough hunt (dry, hunt 3):** intentional empty-text fast path.
- [x] (valid-no-repro) \`CircuitBreakingContentSafetyGuard.DegradedAllowAsync\` — fail-open circuit-open path scrubs via deny-list but returns category-null allowed result — **cheap-disproof 2026-12-02 thorough hunt (dry, hunt 3):** degraded audit + warning contract; \`When_circuit_open_and_not_FailClosedOnSdkError_allows_with_scrub\`.
- [x] (valid-no-repro) \`AgentUserPromptBuilder.AppendTaskObjectiveToolsAndSources\` — task objective prose escaped at compose while constraints lists only get scalar wrap at sanitize may leave marker spoof classes asymmetric — **cheap-disproof 2026-12-02 thorough hunt (dry, hunt 3):** constraints use \`RedactAndEscape\` inside quarantine.
- [x] (valid-no-repro) \`TechnologyLedgerUserPromptInjection\` — ledger injection path applies \`EscapeEmbeddedMarkers\` without untrusted scalar wrap — **cheap-disproof 2026-12-02 thorough hunt (dry, hunt 3):** field sanitize + block escape; ledger regression family.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`AzureResourceTagPromptSanitizer.SanitizeScalar\` — control-strip then wrap may leave U+2028 line separator minting new field headers inside scalars — locus: scalar wrap path; input: technology name with Unicode line separator; wrong outcome: spoofed \`Description:\` inside scalar; reachability: persisted customer prose on topology execute (pass-3 reseed).
- [ ] (candidate) \`ContentSafetyEnforcingAgentCompletionClient.CompleteJsonAsync\` — system-prompt stage skipped when whitespace may still scan user prompt under wrong stage label in metrics — locus: stage ordering; input: blank system + blocked user; wrong outcome: misleading stage attribution; reachability: agents with static system prompts (pass-3 reseed; hunt **187** family).
- [ ] (candidate) \`CircuitBreakingContentSafetyGuard.GuardAsync\` — \`RecordSuccess\` after category block may reset breaker while circuit still open under consecutive SDK errors — locus: success bookkeeping; input: category block then SdkError streak; wrong outcome: circuit never opens; reachability: Azure outage after content block (pass-3 reseed; hunt **188** family).
- [ ] (candidate) \`AgentEvidenceUntrustedInputSanitizer.SanitizeAsync\` — nested evidence package copies may retain unsanitized list aliases after in-place list replace — locus: list mutation; input: shared list reference on clone; wrong outcome: delimiter spoof via alias; reachability: topology/critic handlers cloning evidence (pass-3 reseed; hunt **189** family).
- [ ] (candidate) \`PromptFieldRedactor.RedactForPrompt\` — deny-list replacement ordering may leave adjacent spoof markers when multiple categories hit same substring — locus: redaction pass; input: overlapping secret patterns; wrong outcome: partial marker reconstitution; reachability: ledger + evidence redaction paths (pass-3 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** agent-runtime-safety\n- **status:** open\n- **impact:** high\n- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input\n- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/\n- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection\n- **hunts:** 0\n- **last-hunt:** never\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-bug:** never";
const metaNew = "- **id:** agent-runtime-safety\n- **status:** open\n- **impact:** high\n- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input\n- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/\n- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection\n- **hunts:** 3\n- **last-hunt:** 2026-12-02\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-bug:** never";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "agent-runtime-safety", note: "dry hunt 3 agent-runtime-safety 515/585 scoped", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
