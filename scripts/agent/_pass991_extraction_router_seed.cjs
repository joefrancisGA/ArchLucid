const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: extraction-router\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only, catalog reseed):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log streak on \`architecture-recommendation\` is **1× dry**, not **3×**.). Picker **\`extraction-router\`** (\`seedHunt: true\`; empty candidate queue after hunt **#258** hits). Re-read \`DifficultyBasedExtractionRouter\` partials (marker boundaries, classify, lifecycle helpers); Unicode delimiter / regulatory-marker class saturated at **#258** — no hunt-ready row without repeating probe pattern. Seeded five catalog \`(candidate)\` monitors below. Scoped \`FullyQualifiedName~DifficultyBasedExtractionRouter\` **142/142** on worktree @ \`48f550c646\` (\`RunAnalyzers=false\`). No production code changed. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 thorough hunt #258 (hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const reseed = `- [ ] (candidate) \`FindBoundedOwnershipMarkerIndex\` — French guillemets U+00AB/U+00BB around \`owner\` labels — locus: ownership start/end delimiters; input: \`«owner»\` RACI with \`unowned\` elsewhere; wrong outcome: false ownership gap; reachability: EU audit paste (catalog reseed).
- [ ] (candidate) \`ContainsHumanReviewMarker\` — \`cmmc-level-2\` hyphenated checklist shorthand not in marker needles — locus: regulatory marker list; input: CMMC workbook header; wrong outcome: clear extraction vs human review; reachability: compliance workbook paste (catalog reseed).
- [ ] (candidate) \`MatchesAsciiHyphenNeedle\` — horizontal bar U+2015 inside \`to be\` token header — locus: hyphen needle set; input: PDF \`to―be\` lifecycle heading; wrong outcome: target scope not tagged; reachability: typography export (catalog reseed).
- [ ] (candidate) \`ContainsPhraseMarker\` — medium mathematical space U+205F inside \`data protection\` regulatory phrase — locus: phrase whitespace flex; input: typo-spaced regulatory header; wrong outcome: human-review miss; reachability: spaced phrase family (catalog reseed).
- [ ] (candidate) \`RequiresHumanReview\` — pipe-table row regulatory keyword only on continuation line — locus: structured vs row scan ordering; input: markdown RACI table; wrong outcome: structured path skips human review; reachability: structured ingest (catalog reseed).

`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaBlock = "- **id:** extraction-router\n- **status:** unseeded\n- **impact:** medium\n- **aliases:** extraction router; difficulty router\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Classify.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Extract.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.LifecycleHelpers.cs\n- **test-filter:** FullyQualifiedName~DifficultyBasedExtractionRouterTests\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = "- **id:** extraction-router\n- **status:** open\n- **impact:** medium\n- **aliases:** extraction router; difficulty router\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Classify.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Extract.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.LifecycleHelpers.cs\n- **test-filter:** FullyQualifiedName~DifficultyBasedExtractionRouterTests\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaBlock)) throw new Error("meta missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "seed-only", zoneId: "extraction-router", note: "extraction-router catalog reseed 142/142", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
