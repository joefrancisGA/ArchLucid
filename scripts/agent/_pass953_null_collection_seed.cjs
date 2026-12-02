const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: api-request-null-collection-elements\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const idAnchor = "- **id:** api-request-null-collection-elements";
const idIdx = text.indexOf(idAnchor, zidx);
if (idIdx < 0) throw new Error("id anchor missing");
const diary = `2026-12-02 seed hunt (seed-only #953): no rotation (\`shouldRotate: false\`; \`persistence-identity\` low-yield streak **1/3** seed-only — picker \`seedHunt\` on \`api-request-null-collection-elements\` with empty loaded open rows). Cheap-disproof closed five pass-**946** \`(candidate)\` monitors — **valid-no-repro** \`ClosedLoopReasoningRequest.DeclaredPriorities\` null list slot (\`VisitCollection\` rejects non-nullable string list elements; same path as \`NonNullableStringListRequest\` regressions); **invalid** \`OutboundWebhookDryRunRequest.TargetUrl.Segments\` (\`Uri\` JSON body does not admit attacker-controlled null segment slots; architecture probe skip only); **invalid** \`ArchitectureRequest.IntakeQuestionAnswers\` probe gap (factory limitation; guard still walks deserialized dictionary values on constructed probes); **invalid** \`FindingDeduplicationPreviewRequest.Proposal.LeftCitations\` nested probe gap (nested ctor; not guard bypass); **valid-no-repro** nullable dictionary values on cataloged ingest metadata (\`ContainsNullCollectionElement_allows_null_dictionary_value_when_value_type_is_nullable\`; \`OperationalSecurityFindingIngestRequestItem.Metadata\`). Reseeded five pass-**947** \`(candidate)\` monitors below. Scoped **50/50** filter+guard+architecture (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed→hit #946):", zidx);
const anchor = insertAt >= 0 ? insertAt : idIdx;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`ClosedLoopReasoningRequest.DeclaredPriorities\` — null string slot in declared-priority list — locus: \`VisitCollection\`; input: list with null element on closed-loop POST body (monitor pass-**946**).
- [ ] (candidate) \`OutboundWebhookDryRunRequest.TargetUrl.Segments\` — \`Uri\` segments enumerable not walked as collection leaf — locus: \`IsLeafType\` / nested \`Uri\`; input: dry-run body with crafted \`targetUrl\` (monitor pass-**946**; architecture skip).
- [ ] (candidate) \`ArchitectureRequest.IntakeQuestionAnswers\` — dictionary answers probe omitted — locus: probe factory dictionary paths; input: null value in intake answers map (monitor pass-**946**; architecture skip).
- [ ] (candidate) \`FindingDeduplicationPreviewRequest.Proposal.LeftCitations\` — nested proposal citation list probe gap — locus: nested ctor on \`Proposal\`; input: null citation entry (monitor pass-**946**; architecture skip).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.TryVisitDictionaryEntryValue\` — \`Dictionary<string, string?>\` value nullable on cataloged DTO — locus: \`DictionaryValueAllowsNull\`; input: OpenAPI body map with null value when value annotation is nullable (monitor pass-**946**).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`ClosedLoopReasoningRequest.DeclaredPriorities\` — null string slot in declared-priority list — **cheap-disproof 2026-12-02 seed hunt #953 (pass-946):** \`VisitCollection\` path; diary.
- [x] (invalid) \`OutboundWebhookDryRunRequest.TargetUrl.Segments\` — \`Uri\` segments enumerable not walked as collection leaf — **cheap-disproof 2026-12-02 seed hunt #953 (pass-946):** no reachable null segment input.
- [x] (invalid) \`ArchitectureRequest.IntakeQuestionAnswers\` — dictionary answers probe omitted — **cheap-disproof 2026-12-02 seed hunt #953 (pass-946):** probe factory gap only.
- [x] (invalid) \`FindingDeduplicationPreviewRequest.Proposal.LeftCitations\` — nested proposal citation list probe gap — **cheap-disproof 2026-12-02 seed hunt #953 (pass-946):** probe factory gap only.
- [x] (valid-no-repro) \`ApiRequestNullCollectionElementsGuard.TryVisitDictionaryEntryValue\` — \`Dictionary<string, string?>\` value nullable on cataloged DTO — **cheap-disproof 2026-12-02 seed hunt #953 (pass-946):** ingest metadata regression class.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`ClosedLoopReasoningRequest.SourceTexts\` — explicit regression that null slot still blocked when \`SourceTextsContainedNullElements\` false — locus: special-case ~193; input: JSON with null array element (monitor pass-**947**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsFilter\` — cancels action when first invalid body parameter found — locus: early \`return\` ~53; input: dual-body action if ever introduced (monitor pass-**947**).
- [ ] (candidate) \`ApiRequestNullCollectionProbeFactory\` — \`HashSet<>\` collection property construction — locus: \`CreateCollectionWithNullElement\`; input: HashSet body property (monitor pass-**947**; architecture skip).
- [ ] (candidate) \`ApiRequestBodyTypeCatalog.IsLeafType\` — \`Uri\` treated as non-leaf vs guard \`IsLeafType\` mismatch — locus: catalog vs guard leaf sets; input: body property typed as \`Uri\` (monitor pass-**947**).
- [ ] (candidate) \`RunsController.CreateRunBatch\` — root \`IReadOnlyList\` batch null slot still rejected post-hit #343 — locus: root \`ParameterInfo\` walk; input: \`[null]\` batch array (monitor pass-**947**; regression anchor).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "api-request-null-collection-elements", note: "seed-only #953 pass-946 closed; 50/50 null-collection tests", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass953_null_collection_seed.cjs");
console.log("ok");
