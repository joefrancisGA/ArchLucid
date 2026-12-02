const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: api-request-null-collection-elements\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only #955): no rotation (\`shouldRotate: false\`; low-yield streak **2/3** on \`api-request-null-collection-elements\` — picker \`seedHunt\` with empty loaded open rows). Cheap-disproof closed five pass-**948** \`(candidate)\` monitors — **valid-no-repro** \`SourceTextsContainedNullElements\` honesty flag without null slots (early return ~193 rejects client-asserted null containment even when normalized list is clean; theory line with \`sourceTextsContainedNullElements:true\` expects \`false\` only when entries are non-null — intentional contract); **valid-no-repro** architecture collection-probe skip ceiling **30** (post-#946 ratchet; monitors catalog growth only); **valid-no-repro** root \`T[]\` batch body (\`ContainsNullCollectionElement_returns_true_for_null_element_in_root_batch_array_with_body_parameter\`); **invalid** \`ConcurrentBag<>\`/\`BlockingCollection<>\` on cataloged DTO (guard walks runtime concurrent collections; architecture probe skip only); **valid-no-repro** filter skips null bound \`[FromBody]\` argument (\`continue\` when optional body absent after bind — no bypass for non-null instances). Reseeded five pass-**949** \`(candidate)\` monitors below. Scoped **50/50** null-collection filter+guard+architecture (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only #954):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`ClosedLoopReasoningRequest.SourceTextsContainedNullElements\` — client sends \`true\` while every \`sourceText\` entry is non-null — locus: early return ~193; input: honesty flag without null slots (monitor pass-**948**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsArchitectureTests\` — unconstructable collection probe skip budget — locus: \`BeLessThan(30)\`; input: catalog growth past 26 skips (monitor pass-**948**; post-#946).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.TryVisitRootBodyCollection\` — root body typed as \`T[]\` array vs \`List<T>\` — locus: \`IsRootLevelCollectionType\`; input: array root batch parity (monitor pass-**948**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.VisitCollection\` — \`ConcurrentBag<>\` / \`BlockingCollection<>\` property null element — locus: generic collection defs ~109; input: concurrent collection on cataloged DTO (monitor pass-**948**; architecture skip).
- [ ] (candidate) \`ApiRequestNullCollectionElementsFilter.OnActionExecutionAsync\` — null bound body argument skipped via \`continue\` — locus: \`body is null\` ~37; input: optional/nullable body DTO after bind (monitor pass-**948**).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`ClosedLoopReasoningRequest.SourceTextsContainedNullElements\` — client sends \`true\` while every \`sourceText\` entry is non-null — **cheap-disproof 2026-12-02 seed hunt #955 (pass-948):** honesty-flag contract.
- [x] (valid-no-repro) \`ApiRequestNullCollectionElementsArchitectureTests\` — unconstructable collection probe skip budget — **cheap-disproof 2026-12-02 seed hunt #955 (pass-948):** post-#946 ceiling monitor.
- [x] (valid-no-repro) \`ApiRequestNullCollectionElementsGuard.TryVisitRootBodyCollection\` — root body typed as \`T[]\` array vs \`List<T>\` — **cheap-disproof 2026-12-02 seed hunt #955 (pass-948):** array root batch regression.
- [x] (invalid) \`ApiRequestNullCollectionElementsGuard.VisitCollection\` — \`ConcurrentBag<>\` / \`BlockingCollection<>\` property null element — **cheap-disproof 2026-12-02 seed hunt #955 (pass-948):** guard coverage; architecture skip only.
- [x] (valid-no-repro) \`ApiRequestNullCollectionElementsFilter.OnActionExecutionAsync\` — null bound body argument skipped via \`continue\` — **cheap-disproof 2026-12-02 seed hunt #955 (pass-948):** optional body contract.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`ClosedLoopReasoningRequest.DeclaredPriorities\` — null string slot in declared-priority list — locus: \`VisitCollection\`; input: list with null element on closed-loop POST body (monitor pass-**949**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsArchitectureTests\` — null collection property probe skip budget — locus: \`BeLessThan(120)\`; input: catalog growth on null-property probes (monitor pass-**949**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.VisitCollection\` — nested \`List<List<string>>\` null inner slot — locus: nested enumerable walk; input: nested list null element (monitor pass-**949**; regression anchor hit #343).
- [ ] (candidate) \`ApiRequestNullCollectionElementsFilter.OnActionExecutionAsync\` — missing \`ActionArguments\` entry when parameter not bound — locus: \`TryGetValue\` ~36; input: bind failure before filter (monitor pass-**949**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.TryVisitDictionaryEntryValue\` — non-nullable dictionary value with null entry — locus: dictionary walk; input: \`Dictionary<string,string>\` with null value (monitor pass-**949**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*hunts:\*\* 2\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 0\n- \*\*last-hunt:\*\* 2026-12-02/,
  "- **hunts:** 3\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "api-request-null-collection-elements", note: "seed-only #955 pass-948 closed; streak 2/3", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass958_null_collection_seed.cjs");
console.log("ok");
