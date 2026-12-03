const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass995_agent_runtime_safety_dry2.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: agent-runtime-safety\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (dry, hunt 2):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 8000) {
  console.log("already patched");
  process.exit(0);
}
const diary = "2026-12-03 seed hunt (dry, hunt 2): no rotation (`shouldRotate: false`; streak on `quick-scan-distributed-concurrency` is **1× dry**, not **3×**.). Picker **`agent-runtime-safety`** (`seedHunt: true`; five catalog monitors from **2026-11-17** reseed). Cheap-disproof closed all five — **valid-no-repro** header `RunId`/`TaskId` use the same `SanitizeOutsideQuarantineField` path as allowed-tool rows by design (regression family `AppendRunHeader_task_id_neutralizes_embedded_customer_content_end_marker` / `SanitizeHeaderIdentifier` → `EscapeCustomerMarkersAfterControlStrip` + `SanitizeScalar`), **invalid** whitespace-only stages skip Azure SDK by contract while non-empty stages drive breaker health (hunt **188** invalid whitespace system-prompt ordering; `AzureContentSafetyGuardCancellationTests`), **invalid** degraded circuit-open allow returns category-null `Allowed` while ops visibility is **warning logs + `ContentSafetyCircuitDegradedFallback` audit** (`When_circuit_open_and_not_FailClosedOnSdkError_allows_with_scrub`), **invalid** topology constraints and task objective both collapse markers/line breaks before render — constraints via `SanitizeAsync_constraint_*` at execute sanitize, objective via quarantined `RedactAndEscape` (`TopologyUserPrompt_task_objective_neutralizes_embedded_customer_content_end_marker_inside_quarantine`), **valid-no-repro** ledger block escapes markers on composed body and `SanitizePersistedCustomerProse` on row fields (`TechnologyLedgerUserPromptInjectionTests.AppendLedgerContext_neutralizes_embedded_customer_content_end_marker_in_technology_name`). Reseeded five follow-on `(candidate)` rows. Scoped filter **515/585** @ `99963d2e6c` (`RunAnalyzers=false`; **70** Windows CRLF header-line equality harness failures — not promoted). No production code changed. **This dry is 2/3** on `agent-runtime-safety` in the run log. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const candOld = `- [ ] (candidate) \`AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier\` — header identifiers sanitized with marker escape then scalar wrap may double-wrap quarantined \`RunId\`/\`TaskId\` lines differently from evidence scalars; locus: identifier path vs \`SanitizeScalar\`; input: request id embedding \`CUSTOMER_CONTENT_BEGIN\`; wrong outcome: asymmetric delimiter handling in run header; reachability: malformed architecture request ids on execute.
- [ ] (candidate) \`AzureContentSafetyGuard.AnalyzeAsync\` — whitespace-only prompts return early allowed without invoking Azure SDK, so circuit breaker never observes SDK health for empty stages; locus: whitespace short-circuit; input: blank system prompt with heavy user prompt; wrong outcome: breaker health blind spot; reachability: agent handlers with optional static system prompts.
- [ ] (candidate) \`CircuitBreakingContentSafetyGuard.DegradedAllowAsync\` — fail-open circuit-open path scrubs via deny-list but returns category-null allowed result, so enforcing client cannot distinguish degraded scrub from true Azure allow; locus: \`DegradedAllowed\` static; input: circuit open + injected deny-list token; wrong outcome: operator unaware content safety is degraded; reachability: pilot tenants with \`FailClosedOnSdkError=false\`.
- [ ] (candidate) \`AgentUserPromptBuilder.AppendTaskObjectiveToolsAndSources\` — task objective prose escaped at compose while constraints lists only get scalar wrap at sanitize may leave marker spoof classes asymmetric inside architecture DATA; locus: task section vs architecture section; input: constraint list entry with embedded end marker; wrong outcome: section bleed into task objective; reachability: frozen starter tasks + operator constraints on topology execute.
- [ ] (candidate) \`TechnologyLedgerUserPromptInjection\` — ledger injection path applies \`EscapeEmbeddedMarkers\` without untrusted scalar wrap, diverging from evidence sanitizer envelope for pasted ledger text; locus: technology ledger user prompt; input: operator-supplied ledger snippet with spoofed section header; wrong outcome: injection adjacent to trusted tool list; reachability: technology-ledger agent tasks with user-authored ledger excerpts.`;
const candNew = `- [x] (valid-no-repro) \`AgentRunHeaderPromptSanitizer.SanitizeHeaderIdentifier\` — header identifiers vs evidence scalar envelope asymmetry — **cheap-disproof 2026-12-03 seed hunt (dry 2):** intentional outside-quarantine path; regression family above.
- [x] (invalid) \`AzureContentSafetyGuard.AnalyzeAsync\` — whitespace-only short-circuit skips SDK/breaker health — **cheap-disproof 2026-12-03 seed hunt (dry 2):** contract; hunt **188** + cancellation regressions.
- [x] (invalid) \`CircuitBreakingContentSafetyGuard.DegradedAllowAsync\` — category-null allowed hides degraded scrub — **cheap-disproof 2026-12-03 seed hunt (dry 2):** audit + warning path; regression above.
- [x] (invalid) \`AgentUserPromptBuilder.AppendTaskObjectiveToolsAndSources\` — constraints vs task objective marker asymmetry — **cheap-disproof 2026-12-03 seed hunt (dry 2):** execute-time constraint sanitize + quarantined objective render; regressions above.
- [x] (valid-no-repro) \`TechnologyLedgerUserPromptInjection\` — ledger block without full scalar envelope — **cheap-disproof 2026-12-03 seed hunt (dry 2):** row prose sanitize + block escape; regression above.

- [ ] (candidate) \`NullContentSafetyGuard.CheckInputAsync\` — unconditional allow may compose ahead of circuit wrapper so breaker never records inner SDK failures when mis-registered in DI — locus: guard ordering; input: null guard registered as inner; wrong outcome: breaker stuck closed/open incorrectly; reachability: miswired agent host DI (monitor; reseed).
- [ ] (candidate) \`ContentSafetyEnabledButUnconfiguredGuard.CheckInputAsync\` — throws on missing endpoint before whitespace short-circuit when inner would allow — locus: misconfiguration vs empty stage; input: blank user prompt with safety enabled but no keys; wrong outcome: execute blocked before provider probe; reachability: pilot misconfiguration during enablement flip (reseed).
- [ ] (candidate) \`ContentSafetyEnforcingAgentCompletionClient.CompleteJsonAsync\` — blocked output may reference scrubbed user text length in metrics while exception omits raw prompt — locus: ThrowBlocked telemetry; input: block on output stage; wrong outcome: misleading block attribution; reachability: category block on agent JSON output (reseed; hunt **87** family).
- [ ] (candidate) \`AzureContentSafetyGuard.MapResult\` — severity threshold comparison may treat unset category as zero and allow when blocklist metadata present — locus: category missing analyses; input: Azure returns empty analyses with reasons metadata; wrong outcome: allow on partial response; reachability: Azure SDK version skew (reseed; hunt **77** family).
- [ ] (candidate) \`AgentEvidenceUntrustedInputSanitizer.SanitizeStringList\` — duplicate reference in nested evidence clone may receive in-place sanitize while sibling list untouched — locus: shared list instance; input: nested evidence shares constraints list; wrong outcome: one branch unsanitized; reachability: evidence package clone before sanitize (reseed; hunt **79** family).`;
if (!text.includes(candOld)) throw new Error("candidates missing");
text = text.replace(candOld, candNew);
const headerOld = "## Zone: agent-runtime-safety\n**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1";
const headerNew = "## Zone: agent-runtime-safety\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2";
if (text.includes(headerOld)) text = text.replace(headerOld, headerNew);
const metaOld = `- **id:** agent-runtime-safety
- **status:** open
- **impact:** high
- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input
- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/
- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection
- **hunts:** 0
- **last-hunt:** never
- **bugs-found:** 0
- **consecutive-dry-hunts:** 0
- **last-bug:** never
- **related-pd-tb:** none
- **code-changed-since:** yes`;
const metaNew = `- **id:** agent-runtime-safety
- **status:** open
- **impact:** high
- **aliases:** content safety guard; prompt injection sanitizer; agent evidence untrusted input
- **paths:** ArchLucid.AgentRuntime/Safety/; ArchLucid.AgentRuntime/PromptInjection/
- **test-filter:** FullyQualifiedName~AzureContentSafetyGuard|FullyQualifiedName~AgentEvidenceUntrustedInputSanitizer|FullyQualifiedName~PromptInjection
- **hunts:** 3
- **last-hunt:** 2026-12-03
- **bugs-found:** 0
- **consecutive-dry-hunts:** 2
- **last-bug:** never
- **related-pd-tb:** none
- **code-changed-since:** no`;
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "agent-runtime-safety", note: "agent-runtime-safety dry hunt 2 cheap-disproof 5 515/585", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], scriptOut);
console.log("ok");
