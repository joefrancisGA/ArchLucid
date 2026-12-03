const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: extraction-router\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const nextZone = text.indexOf("\n## Zone:", zidx + zoneMarker.length);
const zend = nextZone < 0 ? text.length : nextZone;
const zoneSlice = text.slice(zidx, zend);
const guard = "2026-12-03 thorough hunt (hit, pass-259):";
if (zoneSlice.includes(guard)) { console.log("already patched"); process.exit(0); }
const diary = guard + " automatic set-1 picker **`extraction-router`** (`shouldRotate: false`; reason: No low-yield streak; keep default picker choice.). Promoted French guillemet U+00AB/U+00BB ownership delimiters; `cmmc-level-2` human-review marker; U+2015 horizontal bar in `MatchesAsciiHyphenNeedle`; pipe-table cell flattening before regulatory scan. Cheap-disproof **valid-no-repro** medium mathematical space U+205F inside `data protection` (flexible phrase whitespace; regression `Classify_returns_human_review_for_data_protection_with_medium_mathematical_space`). Matrix `guillemet-owner`; regressions in `DifficultyBasedExtractionRouterHunt259ProbeTests`. Reseeded five pass-#259 monitors. Scoped `FullyQualifiedName~DifficultyBasedExtractionRouter` **148/148** (`RunAnalyzers=false`). Private beta: EU guillemet RACI paste no longer stamps false ownership gaps; CMMC L2 workbook shorthand routes to human review; PDF horizontal-bar to-be headers tag target lifecycle; markdown pipe tables with SOC phrases split across columns no longer classify as structured-only parse.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (proven) `FindBoundedOwnershipMarkerIndex` — French guillemets U+00AB/U+00BB around `owner` labels — **hit 2026-12-03 thorough hunt pass-259:** guillemet delimiters; matrix `guillemet-owner`; regression `Extract_does_not_emit_ownership_gap_for_guillemet_owner_label_with_unowned`. [class:fail-open-validation]\n" +
  "- [x] (proven) `ContainsHumanReviewMarker` — `cmmc-level-2` hyphenated checklist shorthand not in marker needles — **hit 2026-12-03 thorough hunt pass-259:** marker list; regression `Classify_returns_human_review_for_cmmc_level_2_hyphenated_shorthand`. [class:fail-open-validation]\n" +
  "- [x] (proven) `MatchesAsciiHyphenNeedle` — horizontal bar U+2015 inside `to be` token header — **hit 2026-12-03 thorough hunt pass-259:** U+2015 hyphen needle; regression `Extract_tags_target_lifecycle_scope_after_horizontal_bar_to_be_header`. [class:other]\n" +
  "- [x] (valid-no-repro) `ContainsPhraseMarker` — medium mathematical space U+205F inside `data protection` regulatory phrase — **cheap-disproof 2026-12-03 thorough hunt pass-259:** flexible phrase whitespace; regression above.\n" +
  "- [x] (proven) `RequiresHumanReview` — pipe-table row regulatory keyword only on continuation line — **hit 2026-12-03 thorough hunt pass-259:** `FlattenPipeTableRowsForRegulatoryScan`; regression `Classify_returns_human_review_for_regulatory_keyword_on_pipe_table_continuation_line`. [class:fail-open-validation]\n\n";
const reseed =
  "- [ ] (candidate) `FindBoundedOwnershipMarkerIndex` — single guillemet U+2039/U+203A around `owner` labels — locus: ownership delimiters; input: `‹owner›` RACI with `unowned` elsewhere; wrong outcome: false ownership gap; reachability: EU audit paste (pass-259 reseed).\n" +
  "- [ ] (candidate) `ContainsHumanReviewMarker` — `fedramp-high` hyphenated checklist shorthand not in marker needles — locus: regulatory marker list; input: FedRAMP High workbook header; wrong outcome: clear extraction vs human review; reachability: compliance workbook (pass-259 reseed).\n" +
  "- [ ] (candidate) `MatchesAsciiHyphenNeedle` — two-em dash U+2E3A inside `to be` token header — locus: hyphen needle set; input: typography `to⸺be` lifecycle heading; wrong outcome: target scope not tagged; reachability: PDF export (pass-259 reseed).\n" +
  "- [ ] (candidate) `ContainsPhraseMarker` — punctuation space U+2008 inside `personal data` regulatory phrase — locus: phrase whitespace flex; input: typo-spaced regulatory header; wrong outcome: human-review miss; reachability: spaced phrase family (pass-259 reseed).\n" +
  "- [ ] (candidate) `RequiresHumanReview` — regulatory phrase split across pipe-table rows without column boundary — locus: flatten scan scope; input: `pci` row then `dss` row; wrong outcome: structured path skips human review; reachability: wrapped markdown tables (pass-259 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `FindBoundedOwnershipMarkerIndex` — French guillemets", zidx);
const openEnd = text.indexOf("\n\n2026-11-17 thorough hunt #258 (hit):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open block " + openStart + " " + openEnd);
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd + 2);
const metaOld =
  "- **id:** extraction-router\n- **status:** open\n- **impact:** medium\n- **aliases:** extraction router; difficulty router\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Classify.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Extract.cs; ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.LifecycleHelpers.cs\n- **test-filter:** FullyQualifiedName~DifficultyBasedExtractionRouterTests\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew = metaOld
  .replace("- **hunts:** 1\n", "- **hunts:** 2\n")
  .replace("- **bugs-found:** 0\n", "- **bugs-found:** 4\n")
  .replace("- **last-bug:** never\n", "- **last-bug:** 2026-12-03\n")
  .replace("- **code-changed-since:** no", "- **code-changed-since:** yes");
if (!zoneSlice.includes(metaOld)) throw new Error("meta miss");
const metaIdx = text.indexOf(metaOld, zidx);
if (metaIdx < 0 || metaIdx >= zend) throw new Error("meta bounds");
text = text.slice(0, metaIdx) + metaNew + text.slice(metaIdx + metaOld.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "hit", zoneId: "extraction-router", note: "extraction-router hit pass-259 148/148 scoped", paths: ["ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.Classify.cs", "ArchLucid.Application/ArchitectureIntelligence/DifficultyBasedExtractionRouter.MarkerBoundaries.cs", "docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
