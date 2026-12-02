const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 thorough hunt (dry #64 pass-63 reseed): no rotation (`shouldRotate: false`). Cheap-disproof closed five open `(candidate)` monitors from seed→hit **#63** reseed — **valid-no-repro** backslash-delimited `..\\\\` (`TryNormalizeRelativePath` rejects any `\\\\` before dot-dot scans; probe `/reviews..\\\\\\\\admin` → null), **valid-no-repro** FIGURE SPACE U+2007 in path (`/reviews%E2%80%87/1` → benign in-path space class; parity NBSP **#63**), **valid-no-repro** encoded division slash U+2215 (`ContainsSlashHomoglyph`; probe `/reviews%E2%88%95evil` → null), **valid-no-repro** lone `%2e%2e` suffix without slash (`ContainsPercentEncodedPathSeparator` + fused `../` gate; probe `/reviews%2e%2e` → null), **valid-no-repro** matrix param encoded traversal (`/reviews;x=%2f%2e%2e%2fadmin` decodes to `../`; `ContainsDotDotSegment` substring gate; parity `TryNormalize_rejects_matrix_style_path_when_percent_encoded_protocol_relative_slashes_decode_in_segment`). No hunt-ready promotion. Reseeded five pass-64 `(candidate)` monitors below. Scoped **203/203** `AuthSignInReturnPathGuardTests` (`RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`ContainsDotDotSegment\` — backslash-delimited \`..\\\\\` inside path portion — locus: slash-only \`../\` scan; input: \`/reviews..\\\\admin\`; wrong outcome: Windows-style traversal substring missed.
- [ ] (candidate) \`TryNormalize\` — FIGURE SPACE U+2007 in path after decode — locus: non-control space; input: \`/reviews%E2%80%87/1\`; wrong outcome: delimiter confusion.
- [ ] (candidate) \`ContainsSlashHomoglyph\` — percent-encoded division slash U+2215 fused like fused dots — locus: homoglyph scan post-decode; input: \`/reviews%E2%88%95evil\`; wrong outcome: protocol-relative shape without ASCII \`/\`.
- [ ] (candidate) \`ContainsResidualEncodedTraversal\` — lone percent-encoded dot \`%2e\` repeated in path without forming segment — locus: residual \`%2e\` scan; input: \`/reviews%2e%2e\` (no trailing slash); wrong outcome: partial traversal accepted.
- [ ] (candidate) \`TryNormalizeRelativePath\` — semicolon matrix parameter with encoded traversal — locus: \`;\` path vs query split; input: \`/reviews;x=%2f%2e%2e%2fadmin\`; wrong outcome: interior traversal via matrix param.
`;

const closedBlock = `- [x] (valid-no-repro) \`ContainsDotDotSegment\` — backslash-delimited \`..\\\\\` — **cheap-disproof 2026-12-02 dry #64:** \`\\\\\` rejection in \`TryNormalizeRelativePath\`.
- [x] (valid-no-repro) \`TryNormalize\` — FIGURE SPACE U+2007 — **cheap-disproof 2026-12-02 dry #64:** benign in-path whitespace; probe.
- [x] (valid-no-repro) \`ContainsSlashHomoglyph\` — encoded U+2215 — **cheap-disproof 2026-12-02 dry #64:** homoglyph scan post-decode; probe.
- [x] (valid-no-repro) \`ContainsResidualEncodedTraversal\` — \`%2e%2e\` without slash — **cheap-disproof 2026-12-02 dry #64:** residual \`%2e\` + fused \`../\` gate; probe.
- [x] (valid-no-repro) \`TryNormalizeRelativePath\` — matrix encoded traversal — **cheap-disproof 2026-12-02 dry #64:** decode exposes \`../\`; matrix regression family.

`;

const reseed = `- [ ] (candidate) \`TryNormalize\` — NARROW NO-BREAK SPACE U+202F in path after decode — locus: non-control space; input: \`/reviews%E2%80%AF/1\`; wrong outcome: delimiter smuggling; monitor pass-64.
- [ ] (candidate) \`ContainsDotDotSegment\` — encoded backslash-dot pair \`%5c%2e%2e\` fused in segment — locus: post-decode traversal scans; input: \`/reviews%5c%2e%2e/admin\`; wrong outcome: Windows traversal accepted; monitor pass-64.
- [ ] (candidate) \`ContainsControlCharacter\` — BOM U+FEFF at path start after percent decode — locus: control scan; input: \`%EF%BB%BF/reviews\`; wrong outcome: invisible prefix bypasses relative-path gate; monitor pass-64.
- [ ] (candidate) \`ContainsSlashHomoglyph\` — box drawings slash U+2571 encoded in matrix param — locus: homoglyph scan on full path; input: \`/reviews;next=%E2%95%B1evil\`; wrong outcome: slash homoglyph smuggled via matrix; monitor pass-64.
- [ ] (candidate) \`ContainsTrailingPercentAfterDecodeCap\` — matrix param leaves lone percent after decode cap — locus: residual percent gate; input: \`/reviews;note=active%\`; wrong outcome: malformed escape accepted; monitor pass-64.

`;

const zoneMarker = "## Zone: auth-return-path\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 seed hunt (seed→hit #63):", zidx);
const insertAt = headerDiary >= 0 ? headerDiary : zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + closedBlock + text.slice(insertAt);

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing");
text = text.slice(0, ftIdx) + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "dry",
    zoneId: "auth-return-path",
    note: "dry #64 pass-63 reseed closed; 203 tests",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
