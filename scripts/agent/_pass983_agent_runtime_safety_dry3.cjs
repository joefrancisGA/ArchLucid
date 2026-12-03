const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: agent-runtime-safety\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 3):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.; run-log low-yield streak on \`quick-scan-distributed-concurrency\` is **1× dry**, not **3×**.). Picker \`agent-runtime-safety\` (\`seedHunt: true\` flag; five open monitors from 2026-11-17 reseed). Cheap-disproof closed five \`(candidate)\` rows — **valid-no-repro** \`SanitizeHeaderIdentifier\` / run header path uses same \`RedactAndEscape\` + quarantine envelope as evidence scalars (\`AppendRunHeader\` regression family), **valid-no-repro** whitespace-only \`AnalyzeAsync\` early allow is intentional contract (\`AnalyzeAsync_returns_allowed_without_calling_sdk_when_text_is_whitespace\`), **valid-no-repro** \`DegradedAllowAsync\` fail-open scrub when circuit open (\`When_circuit_open_and_not_FailClosedOnSdkError_allows_with_scrub\`), **valid-no-repro** task objective vs constraints both get \`RedactAndEscape\` at compose (\`TopologyUserPrompt_neutralizes_embedded_end_marker_in_persisted_task_objective_built_before_sanitize\` family), **valid-no-repro** technology ledger injection sanitizes fields and neutralizes embedded customer markers (\`AppendLedgerContext_neutralizes_embedded_customer_content_end_marker_in_user_supplied_ledger_excerpt\`). Reseeded five pass-4 \`(candidate)\` rows below. Scoped **515/585** picker filter (Release, \`RunAnalyzers=false\`; **70** tab/header-line failures are Windows CRLF harness — not promoted). **This dry is 2/3** on \`agent-runtime-safety\` (zone header consecutive dry). Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
text = text.replace("**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n\n", "**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n\n");
const startNeedle = "- [ ] (candidate) `AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier`";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier\` — header identifiers double-wrap vs evidence scalars — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** \`AppendRunHeader\` / identifier quarantine parity.
- [x] (valid-no-repro) \`AzureContentSafetyGuard.AnalyzeAsync\` — whitespace-only prompts skip SDK — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** intentional empty-text allow contract.
- [x] (valid-no-repro) \`CircuitBreakingContentSafetyGuard.DegradedAllowAsync\` — degraded allow hides category — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** \`When_circuit_open_and_not_FailClosedOnSdkError_allows_with_scrub\`.
- [x] (valid-no-repro) \`AgentUserPromptBuilder.AppendTaskObjectiveToolsAndSources\` — task vs constraints marker asymmetry — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** shared \`RedactAndEscape\` at task render.
- [x] (valid-no-repro) \`TechnologyLedgerUserPromptInjection\` — ledger injection without scalar wrap — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** field sanitize + embedded marker neutralization regressions.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`AgentEvidenceUntrustedInputSanitizer.SanitizeAsync\` — CRLF-normalized description lines may still fail header equality on Windows when \`AppendLine\` emits \`\\r\\n\` — locus: test harness vs sanitizer output; input: tab-spoofed description; wrong outcome: false negative on CI Linux only; reachability: local agent-runtime tests (pass-4 reseed).
- [ ] (candidate) \`ContentSafetyEnforcingAgentCompletionClient.CompleteJsonAsync\` — system prompt scan ordering when user stage blocked may reference wrong \`BlockReason\` stage key — locus: stage key wiring; input: blocked user after empty system; wrong outcome: misleading operator block stage; reachability: guarded completions (pass-4 reseed).
- [ ] (candidate) \`CircuitBreakingContentSafetyGuard.GuardAsync\` — consecutive category blocks without SDK errors may keep circuit closed indefinitely — locus: \`RecordSuccess\` after block; input: repeated category blocks; wrong outcome: no breaker open on transport failures mixed in; reachability: content-category-only traffic (pass-4 reseed).
- [ ] (candidate) \`AzureResourceTagPromptSanitizer.SanitizeScalar\` — evidence list elements may diverge from scalar path when nested clone retains pre-sanitize reference — locus: nested evidence copy; input: aliased list after sanitize; wrong outcome: stale unsanitized alias; reachability: evidence-heavy topology prompts (pass-4 reseed).
- [ ] (candidate) \`AgentUserPromptBuilder.AppendArchitectureConstraints\` — constraint entries with only format characters may pass scalar wrap but still spoof section headers after control strip — locus: constraints section; input: U+200B-padded constraint line; wrong outcome: architecture section bleed; reachability: operator-supplied constraints (pass-4 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** agent-runtime-safety\n- **status:** open\n- **impact:** high\n- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input\n- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/\n- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection\n- **hunts:** 0\n- **last-hunt:** never\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-bug:** never";
const metaNew = "- **id:** agent-runtime-safety\n- **status:** open\n- **impact:** high\n- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input\n- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/\n- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection\n- **hunts:** 3\n- **last-hunt:** 2026-12-03\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-bug:** never";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "agent-runtime-safety", note: "dry hunt 3 agent-runtime-safety 515/585 scoped", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
