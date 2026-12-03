const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: architecture-recommendation\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 5):";
if (text.indexOf(guard, zidx) >= 0) { console.log("already patched"); process.exit(0); }
const diary =
  guard +
  " no rotation (`shouldRotate: false`; streak on `topology-proposal-merge` is **1× dry**, not **3×**.). Picker **`architecture-recommendation`** (`seedHunt: true`; **5** open pass-#4 reseed monitors). Cheap-disproof closed all five — **valid-no-repro** `IsNegatedDimensionMention` Unicode hyphen in `no‑cost` negation (`CreateNegatedDimensionPattern` ASCII `[-\\s]?` gap; dual-prefer still balances like ASCII `no-cost` regression family), **valid-no-repro** `TryAddTradeOff` Pass Cost + Fail Reliability (`IsActionableForTradeOff` excludes Pass; regression `BuildRecommendations_skips_security_cost_trade_off_when_cost_finding_is_pass` / Reliability–Cost `not-cost` family), **invalid** `BuildConsequence` vs trade-off tone (consequence card copy vs `RecommendedResolution` are intentionally separate surfaces), **invalid** `DeclaredPriorityPrefersDimension` NBSP double-match (no brief whitespace collapse; no failing repro), **valid-no-repro** Insufficient-evidence Fail + verified Cost trade-off gate (regression `BuildRecommendations_skips_security_cost_trade_off_when_cost_fail_is_evidence_only`). Reseeded five pass-#5 monitors. Scoped recommendation filter **140/140** @ `2995e901cf` (`RunAnalyzers=false`). Zone consecutive dry **3/3** (park eligible). No production code changed. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-12-03 thorough hunt (dry, hunt 4):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `ArchitectureRecommendationTradeOffBuilder.IsNegatedDimensionMention` — negation phrase with Unicode hyphen — **cheap-disproof 2026-12-03 thorough hunt (dry 5):** balanced outcome; ASCII `no-cost` family.\n" +
  "- [x] (valid-no-repro) `ArchitectureRecommendationTradeOffBuilder.TryAddTradeOff` — Reliability/Cost pair when Cost finding is Pass — **cheap-disproof 2026-12-03 thorough hunt (dry 5):** Pass not trade-off actionable.\n" +
  "- [x] (invalid) `ArchitectureRecommendationProposedChange.BuildConsequence` — Reliability fail copy vs trade-off tone — **cheap-disproof 2026-12-03 thorough hunt (dry 5):** separate contracts.\n" +
  "- [x] (invalid) `ArchitectureRecommendationTradeOffBuilder.DeclaredPriorityPrefersDimension` — NBSP between dimension tokens — **cheap-disproof 2026-12-03 thorough hunt (dry 5):** no repro.\n" +
  "- [x] (valid-no-repro) `ArchitectureRecommendationEngine.BuildRecommendations` — insufficient-evidence Fail + verified Cost — **cheap-disproof 2026-12-03 thorough hunt (dry 5):** evidence-only regression.\n\n";
const reseed =
  "- [ ] (candidate) `CreateNegatedDimensionPattern` — Unicode hyphen between `no` and Cost may skip negation while `Cost` token still matches — locus: negation regex; input: `no\\u2011cost` priority; wrong outcome: Cost-first mispick when Security-only intent; reachability: pasted priority brief (pass-5 reseed).\n" +
  "- [ ] (candidate) `ArchitectureRecommendationTradeOffBuilder.TryAddTradeOff` — Security/Reliability trade-off when Reliability is Pass — locus: second-dimension actionable gate; input: Pass Reliability + Fail Security; wrong outcome: spurious trade-off; reachability: mixed conclusions (pass-5 reseed).\n" +
  "- [ ] (candidate) `ArchitectureRecommendationStableId.FromFinding` — proposed-change rewrite may desync trade-off attachment — locus: stable id; input: evidence-only proposed-change path; wrong outcome: missing trade-off target; reachability: Insufficient findings (pass-5 reseed).\n" +
  "- [ ] (candidate) `PriorityListPrefersDimension` — duplicate declared priority bullets may flip prefers flags — locus: `.Any` scan; input: repeated `Security-first` lines; wrong outcome: unstable resolution; reachability: operator brief paste (pass-5 reseed).\n" +
  "- [ ] (candidate) `ArchitectureRecommendationAlternatives.Build` — trust-boundary alternative may duplicate proposed-change path text — locus: alternatives builder; input: security fail with thin evidence; wrong outcome: operator sees identical paths; reachability: recommendation card (pass-5 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `ArchitectureRecommendationTradeOffBuilder.IsNegatedDimensionMention`", zidx);
const openEnd = text.indexOf("2026-11-17 thorough hunt (dry):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open block " + openStart);
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd);
const hdrOld = "**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2";
const hdrNew = "**Hunts:** 5 · **Bugs found:** 0 · **Consecutive dry hunts:** 3";
if (!text.slice(zidx, zidx + 8000).includes(hdrOld)) throw new Error("header");
text = text.replace(hdrOld, hdrNew);
const metaOld =
  "- **test-filter:** FullyQualifiedName~ArchitectureRecommendationAlternativesTests|FullyQualifiedName~ArchitectureRecommendationProposedChangeTests\n- **hunts:** 4\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew = metaOld
  .replace("- **hunts:** 4\n", "- **hunts:** 5\n")
  .replace("- **consecutive-dry-hunts:** 3\n", "- **consecutive-dry-hunts:** 3\n");
if (!text.includes(metaOld)) throw new Error("meta");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "architecture-recommendation", note: "architecture-recommendation dry hunt 5 140/140", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
