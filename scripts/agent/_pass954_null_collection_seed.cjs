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
const diary = `2026-12-02 seed hunt (seed-only #954): no rotation (\`shouldRotate: false\`; low-yield streak **2/3** on \`api-request-null-collection-elements\` after #953 seed-only — picker \`seedHunt\` with empty loaded open rows). Cheap-disproof closed five pass-**947** \`(candidate)\` monitors — **valid-no-repro** \`ClosedLoopReasoningRequest.SourceTexts\` null slot when \`SourceTextsContainedNullElements\` false (\`ContainsNullCollectionElement_checks_closed_loop_source_entries_before_normalization\` theory); **invalid** dual \`[FromBody]\` early-return semantics (no cataloged action exposes two body parameters; filter iterates all body-bound args when present); **invalid** \`HashSet<>\` probe construction (architecture skip by design; guard walks runtime sets on deserialized DTOs per hunt #347); **invalid** catalog vs guard \`Uri\` leaf mismatch (both treat \`Uri\` as non-leaf and walk properties; not a divergence); **valid-no-repro** \`RunsController.CreateRunBatch\` root batch null slot (filter + guard + root enumerable architecture tests). Reseeded five pass-**948** \`(candidate)\` monitors below. Scoped **50/50** filter+guard+architecture (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only #953):", zidx);
const anchor = insertAt >= 0 ? insertAt : idIdx;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`ClosedLoopReasoningRequest.SourceTexts\` — explicit regression that null slot still blocked when \`SourceTextsContainedNullElements\` false — locus: special-case ~193; input: JSON with null array element (monitor pass-**947**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsFilter\` — cancels action when first invalid body parameter found — locus: early \`return\` ~53; input: dual-body action if ever introduced (monitor pass-**947**).
- [ ] (candidate) \`ApiRequestNullCollectionProbeFactory\` — \`HashSet<>\` collection property construction — locus: \`CreateCollectionWithNullElement\`; input: HashSet body property (monitor pass-**947**; architecture skip).
- [ ] (candidate) \`ApiRequestBodyTypeCatalog.IsLeafType\` — \`Uri\` treated as non-leaf vs guard \`IsLeafType\` mismatch — locus: catalog vs guard leaf sets; input: body property typed as \`Uri\` (monitor pass-**947**).
- [ ] (candidate) \`RunsController.CreateRunBatch\` — root \`IReadOnlyList\` batch null slot still rejected post-hit #343 — locus: root \`ParameterInfo\` walk; input: \`[null]\` batch array (monitor pass-**947**; regression anchor).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`ClosedLoopReasoningRequest.SourceTexts\` — explicit regression that null slot still blocked when \`SourceTextsContainedNullElements\` false — **cheap-disproof 2026-12-02 seed hunt #954 (pass-947):** closed-loop theory coverage.
- [x] (invalid) \`ApiRequestNullCollectionElementsFilter\` — cancels action when first invalid body parameter found — **cheap-disproof 2026-12-02 seed hunt #954 (pass-947):** no dual-body actions.
- [x] (invalid) \`ApiRequestNullCollectionProbeFactory\` — \`HashSet<>\` collection property construction — **cheap-disproof 2026-12-02 seed hunt #954 (pass-947):** architecture skip only.
- [x] (invalid) \`ApiRequestBodyTypeCatalog.IsLeafType\` — \`Uri\` treated as non-leaf vs guard \`IsLeafType\` mismatch — **cheap-disproof 2026-12-02 seed hunt #954 (pass-947):** leaf sets align.
- [x] (valid-no-repro) \`RunsController.CreateRunBatch\` — root \`IReadOnlyList\` batch null slot still rejected post-hit #343 — **cheap-disproof 2026-12-02 seed hunt #954 (pass-947):** regression tests green.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`ClosedLoopReasoningRequest.SourceTextsContainedNullElements\` — client sends \`true\` while every \`sourceText\` entry is non-null — locus: early return ~193; input: honesty flag without null slots (monitor pass-**948**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsArchitectureTests\` — unconstructable collection probe skip budget — locus: \`BeLessThan(30)\`; input: catalog growth past 26 skips (monitor pass-**948**; post-#946).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.TryVisitRootBodyCollection\` — root body typed as \`T[]\` array vs \`List<T>\` — locus: \`IsRootLevelCollectionType\`; input: array root batch parity (monitor pass-**948**).
- [ ] (candidate) \`ApiRequestNullCollectionElementsGuard.VisitCollection\` — \`ConcurrentBag<>\` / \`BlockingCollection<>\` property null element — locus: generic collection defs ~109; input: concurrent collection on cataloged DTO (monitor pass-**948**; architecture skip).
- [ ] (candidate) \`ApiRequestNullCollectionElementsFilter.OnActionExecutionAsync\` — null bound body argument skipped via \`continue\` — locus: \`body is null\` ~37; input: optional/nullable body DTO after bind (monitor pass-**948**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*hunts:\*\* 1\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 0\n- \*\*last-hunt:\*\* 2026-12-02/,
  "- **hunts:** 2\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "seed-only",
    zoneId: "api-request-null-collection-elements",
    note: "seed-only #954 pass-947 closed; reseed pass-948",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
const out = "C:/archlucid/archlucid/scripts/agent/_pass954_null_collection_seed.cjs";
fs.copyFileSync(process.argv[1], out);
console.log("ok");
