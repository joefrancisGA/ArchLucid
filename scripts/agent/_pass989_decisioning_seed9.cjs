const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: decisioning\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only, pass #9):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.*). Picker **\`decisioning\`** (\`seedHunt: true\`; empty candidate queue). Re-read \`FindingsMergeAndGateStage\`, \`FindingSnapshotConfluentMerger\`, declaration baseline/token readers, and scoped golden corpus; no row met hunt-ready bar (boolean-coercion / fail-open-validation saturated 14d). Scoped \`FullyQualifiedName~Decisioning|FullyQualifiedName~FindingsMerge\` **1468/1475** on detached worktree @ \`04013c8112\` (\`RunAnalyzers=false\`; **7** pre-existing failures incl. \`PolicyPackToggleCompareReportTests\` golden markdown). Seeded five pass-#9 \`(candidate)\` monitors below; no production code changed. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 seed hunt #8 (seed→hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const reseed = `- [ ] (candidate) \`FindingSnapshotConfluentMerger.PreserveMuteFromPartition\` — muted non-primary member dropped when payload-equal partition keeps primary only — locus: mute carry; input: two engines same ADR-0063 key, secondary muted; wrong outcome: operator loses mute; reachability: merge stage (pass-9 reseed).
- [ ] (candidate) \`PolicyPackCategoryCoverageValidator.GetMissingEngineTypeViolations\` — withheld-only engine types not counted toward pack coverage — locus: \`SuccessfulEngineTypes\`; input: engine emits only merge-conflict drops; wrong outcome: false pack gap; reachability: merge+gate stage (pass-9 reseed).
- [ ] (candidate) \`DecisioningDeclarationFalsyToken.IsFalsy\` — title-case \`Disabled\` on storage SSL flags not falsy — locus: token list; input: \`sslEnforcement=Disabled\`; wrong outcome: weak transport baseline silent; reachability: declaration baseline (pass-9 reseed).
- [ ] (candidate) \`FindingCorrelationKeyV2.TryBuild\` — canonical rebuild diverges when legacy policy id casing differs from merge key — locus: \`TryRebuildCanonicalKeyFromLegacy\`; input: mixed-case \`PolicyRuleId\`; wrong outcome: cross-review miss; reachability: correlation v2 (pass-9 reseed).
- [ ] (candidate) \`FindingInsightDensityGateApplicator.ApplyToFindings\` — zero-graph snapshot still scores findings without hop budget guard — locus: density gate with empty graph; input: topology-only finding on empty graph; wrong outcome: unintended suppress/boost; reachability: merge gate path (pass-9 reseed).

`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaBlock = "- **id:** decisioning\n- **status:** unseeded\n- **impact:** medium\n- **aliases:** decisioning engine; findings merge; advisory alerts\n- **paths:** ArchLucid.Decisioning/\n- **test-filter:** FullyQualifiedName~Decisioning|FullyQualifiedName~FindingsMerge\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = "- **id:** decisioning\n- **status:** open\n- **impact:** medium\n- **aliases:** decisioning engine; findings merge; advisory alerts\n- **paths:** ArchLucid.Decisioning/\n- **test-filter:** FullyQualifiedName~Decisioning|FullyQualifiedName~FindingsMerge\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "seed-only", zoneId: "decisioning", note: "decisioning seed-only pass 9 reseed 1468/1475", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
