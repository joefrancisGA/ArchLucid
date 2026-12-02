const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 seed hunt (seed-only dry #65 pass-64): no rotation (`shouldRotate: false`; auth-return-path low-yield streak **1→2/3**). Cheap-disproof closed five pass-64 `(candidate)` monitors — **valid-no-repro** NARROW NO-BREAK SPACE U+202F (`/reviews%E2%80%AF/1` → accepted in-path; parity NBSP `/reviews\\u00A0active` regression), **valid-no-repro** encoded `%5c%2e%2e` fused (`/reviews%5c%2e%2e/admin` → null; `\\\\` post-decode rejection), **valid-no-repro** BOM prefix `%EF%BB%BF/reviews` → null; regression `TryNormalize_rejects_when_leading_byte_order_mark_precedes_slash`), **valid-no-repro** matrix-encoded U+2571 (`/reviews;next=%E2%95%B1evil` → null; `TryNormalize_rejects_additional_unicode_slash_homoglyph_protocol_relative_paths`), **valid-no-repro** matrix lone `%` suffix (`/reviews;note=active%` → null; `ContainsTrailingPercentAfterDecodeCap` class). No hunt-ready promotion. Reseeded five pass-65 `(candidate)` monitors below. Scoped **203/203** `AuthSignInReturnPathGuardTests` (`RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`TryNormalize\` — NARROW NO-BREAK SPACE U+202F in path after decode — locus: non-control space; input: \`/reviews%E2%80%AF/1\`; wrong outcome: delimiter smuggling; monitor pass-64.
- [ ] (candidate) \`ContainsDotDotSegment\` — encoded backslash-dot pair \`%5c%2e%2e\` fused in segment — locus: post-decode traversal scans; input: \`/reviews%5c%2e%2e/admin\`; wrong outcome: Windows traversal accepted; monitor pass-64.
- [ ] (candidate) \`ContainsControlCharacter\` — BOM U+FEFF at path start after percent decode — locus: control scan; input: \`%EF%BB%BF/reviews\`; wrong outcome: invisible prefix bypasses relative-path gate; monitor pass-64.
- [ ] (candidate) \`ContainsSlashHomoglyph\` — box drawings slash U+2571 encoded in matrix param — locus: homoglyph scan on full path; input: \`/reviews;next=%E2%95%B1evil\`; wrong outcome: slash homoglyph smuggled via matrix; monitor pass-64.
- [ ] (candidate) \`ContainsTrailingPercentAfterDecodeCap\` — matrix param leaves lone percent after decode cap — locus: residual percent gate; input: \`/reviews;note=active%\`; wrong outcome: malformed escape accepted; monitor pass-64.
`;

const closedBlock = `- [x] (valid-no-repro) \`TryNormalize\` — NARROW NO-BREAK SPACE U+202F — **cheap-disproof 2026-12-02 seed-only #65:** in-path accept; NBSP parity.
- [x] (valid-no-repro) \`ContainsDotDotSegment\` — encoded \`%5c%2e%2e\` — **cheap-disproof 2026-12-02 seed-only #65:** probe null; backslash gate.
- [x] (valid-no-repro) \`ContainsControlCharacter\` — BOM prefix — **cheap-disproof 2026-12-02 seed-only #65:** regression \`TryNormalize_rejects_when_leading_byte_order_mark_precedes_slash\`.
- [x] (valid-no-repro) \`ContainsSlashHomoglyph\` — matrix U+2571 — **cheap-disproof 2026-12-02 seed-only #65:** homoglyph rejection; probe null.
- [x] (valid-no-repro) \`ContainsTrailingPercentAfterDecodeCap\` — matrix trailing percent — **cheap-disproof 2026-12-02 seed-only #65:** residual percent gate; probe null.

`;

const reseed = `- [ ] (candidate) \`TryNormalize\` — WORD JOINER U+2060 in path segment — locus: format char strip; input: \`/reviews%E2%81%A0/1\`; wrong outcome: invisible joiner smuggles segment boundary; monitor pass-65.
- [ ] (candidate) \`ContainsDotDotSegment\` — percent-encoded fused dot-dot without slash after multi-pass decode — locus: \`../\` substring after cap; input: \`/reviews%252e%252e/admin\`; wrong outcome: double-encoded traversal survives cap; monitor pass-65.
- [ ] (candidate) \`ContainsProtocolRelativeTraversal\` — interior tab between slashes masquerades as segment — locus: conservative \`//\` scan; input: \`/reviews/%09//evil\`; wrong outcome: tab hides protocol-relative shape; monitor pass-65.
- [ ] (candidate) \`ContainsSlashHomoglyph\` — BIG SOLIDUS U+29F8 encoded only in fragment — locus: fragment conservative scan; input: \`/reviews#%E2%A7%B8tail\`; wrong outcome: homoglyph slash bypass; monitor pass-65.
- [ ] (candidate) \`TryNormalizeRelativePath\` — plus sign decoded as space in matrix value — locus: no form-style \`+\` decode; input: \`/reviews;region=east+west\`; wrong outcome: space injection breaks return path; monitor pass-65.

`;

const zoneMarker = "## Zone: auth-return-path\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 thorough hunt (dry #64 pass-63 reseed):", zidx);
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
    outcome: "seed-only",
    zoneId: "auth-return-path",
    note: "seed-only dry #65 pass-64 closed; 203 tests; streak 2/3",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
