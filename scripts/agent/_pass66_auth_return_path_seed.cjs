const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 seed hunt (seed-only dry #66 pass-65): no rotation (`shouldRotate: false`; auth-return-path low-yield streak **2→3/3** — zone parks on next automatic pick unless hinted). Cheap-disproof closed five pass-65 `(candidate)` monitors — **valid-no-repro** WORD JOINER U+2060 (`/reviews%E2%81%A0/1` → accepted; regression `TryNormalize_decodes_percent_encoded_word_joiner_in_path_segment`), **valid-no-repro** double-encoded dots (`/reviews%252e%252e/admin` → null; residual `%2e` + fused `../` class), **valid-no-repro** tab before `//` (`/reviews/%09//evil` → null; regression `/%09//evil.example` family), **valid-no-repro** fragment-encoded U+29F8 (`/reviews#%E2%A7%B8tail` → null; probe), **valid-no-repro** matrix `+` literal (`/reviews;region=east+west` → accepted; regression `TryNormalize_accepts_plus_in_path_without_form_style_space_decoding`). No hunt-ready promotion. Reseeded five pass-66 `(candidate)` monitors below. Scoped **203/203** (`RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`TryNormalize\` — WORD JOINER U+2060 in path segment — locus: format char strip; input: \`/reviews%E2%81%A0/1\`; wrong outcome: invisible joiner smuggles segment boundary; monitor pass-65.
- [ ] (candidate) \`ContainsDotDotSegment\` — percent-encoded fused dot-dot without slash after multi-pass decode — locus: \`../\` substring after cap; input: \`/reviews%252e%252e/admin\`; wrong outcome: double-encoded traversal survives cap; monitor pass-65.
- [ ] (candidate) \`ContainsProtocolRelativeTraversal\` — interior tab between slashes masquerades as segment — locus: conservative \`//\` scan; input: \`/reviews/%09//evil\`; wrong outcome: tab hides protocol-relative shape; monitor pass-65.
- [ ] (candidate) \`ContainsSlashHomoglyph\` — BIG SOLIDUS U+29F8 encoded only in fragment — locus: fragment conservative scan; input: \`/reviews#%E2%A7%B8tail\`; wrong outcome: homoglyph slash bypass; monitor pass-65.
- [ ] (candidate) \`TryNormalizeRelativePath\` — plus sign decoded as space in matrix value — locus: no form-style \`+\` decode; input: \`/reviews;region=east+west\`; wrong outcome: space injection breaks return path; monitor pass-65.
`;

const closedBlock = `- [x] (valid-no-repro) \`TryNormalize\` — WORD JOINER U+2060 — **cheap-disproof 2026-12-02 seed-only #66:** word-joiner regression.
- [x] (valid-no-repro) \`ContainsDotDotSegment\` — double-encoded \`%252e%252e\` — **cheap-disproof 2026-12-02 seed-only #66:** probe null.
- [x] (valid-no-repro) \`ContainsProtocolRelativeTraversal\` — tab before \`//\` — **cheap-disproof 2026-12-02 seed-only #66:** \`/%09//\` regression family.
- [x] (valid-no-repro) \`ContainsSlashHomoglyph\` — fragment U+29F8 — **cheap-disproof 2026-12-02 seed-only #66:** probe null.
- [x] (valid-no-repro) \`TryNormalizeRelativePath\` — matrix plus literal — **cheap-disproof 2026-12-02 seed-only #66:** intentional \`+\` acceptance.

`;

const reseed = `- [ ] (candidate) \`TryNormalize\` — LINE SEPARATOR U+2028 in path after decode — locus: non-control newline class; input: \`/reviews%E2%80%A8/1\`; wrong outcome: smuggled line break opens redirect; monitor pass-66 (hint-only if parked).
- [ ] (candidate) \`ContainsDotDotSegment\` — homoglyph dot pair without ASCII dots in segment — locus: \`IsDotHomoglyph\`; input: \`/signin/%EF%BC%8E%EF%BC%8E/other\`; wrong outcome: fullwidth dots bypass dot-dot gate; monitor pass-66 (hint-only if parked).
- [ ] (candidate) \`ContainsResidualEncodedTraversal\` — triple-encoded slash in path segment — locus: decode cap + residual \`%2f\`; input: \`/reviews%25252f%25252fevil\`; wrong outcome: traversal after cap; monitor pass-66 (hint-only if parked).
- [ ] (candidate) \`ContainsAtSignInPath\` — encoded small commercial at in matrix — locus: path-portion @ scan; input: \`/reviews;user=%EF%B9%ABevil\`; wrong outcome: userinfo-shaped open redirect; monitor pass-66 (hint-only if parked).
- [ ] (candidate) \`TryNormalizeAfterPercentDecoding\` — overlong mixed-case percent chain in path — locus: eight-pass cap; input: deeply nested \`%2525...\` on safe path; wrong outcome: cap returns accepted shape with residual open-redirect bytes; monitor pass-66 (hint-only if parked).

`;

const zoneMarker = "## Zone: auth-return-path\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 seed hunt (seed-only dry #65 pass-64):", zidx);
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
    note: "seed-only dry #66 pass-65 closed; streak 3/3 park next",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
