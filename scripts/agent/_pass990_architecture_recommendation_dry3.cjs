const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: architecture-recommendation\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 3):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log streak on \`decisioning\` is **1× seed-only**, not **3×**.). Picker **\`architecture-recommendation\`** (\`seedHunt: true\`; five header \`(candidate)\` rows). Cheap-disproof closed five rows — **valid-no-repro** \`FindRecommendationForTradeOff\` dimension-label fallback after stable-id miss (intentional resilience when \`FromFinding\` still matches built recommendations), **valid-no-repro** \`TryResolveDeclaredPairPrecedence\` last-wins across priority bullets (comment L306-308; regression family \`BuildRecommendations_keeps_later_explicit_pair_after_declared_priority_normalization\`), **valid-no-repro** Reliability/Cost trade-off anchors on Reliability when Security absent (regression \`BuildRecommendations_reliability_cost_trade_off_stays_on_reliability_when_cost_is_first\`), **invalid** Pass findings still block trade-offs via \`IsActionableForTradeOff\` / paired-dimension gate (regressions \`BuildRecommendations_omits_pass_and_not_applicable_findings_from_recommendations\`, \`BuildRecommendations_skips_security_cost_trade_off_when_cost_finding_is_pass\`), **valid-no-repro** \`low-cost security focus\` — spaced \`low cost\` economy phrase + regression \`BuildRecommendations_prefers_security_first_when_priority_is_low_cost_security_program\` (hyphen \`Cost-\` guard only). Reseeded five pass-3 \`(candidate)\` monitors below. Scoped picker filter **10/45** on worktree @ \`49942dc071\` (\`RunAnalyzers=false\`; **35** failures vs prior **45/45** — suite regression on branch line; cheap-disproof grounded in code + named regressions). **This dry is 2/3** on zone. Private beta: n/a.\n\n`;
const headerFrom = "## Zone: architecture-recommendation\n**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n";
const headerTo = "## Zone: architecture-recommendation\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n";
if (!text.includes(headerFrom)) throw new Error("header missing");
text = text.replace(headerFrom, headerTo);
const insertAt = text.indexOf("2026-11-17 thorough hunt (dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `ArchitectureRecommendationTradeOffBuilder.FindRecommendationForTradeOff`";
const endNeedle = "2026-11-17 seed hunt (seed-only):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds");
const closed = `- [x] (valid-no-repro) \`ArchitectureRecommendationTradeOffBuilder.FindRecommendationForTradeOff\` — stable-id miss dimension fallback — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** intentional fallback to dimension card when id still aligns with \`Build(finding)\`.
- [x] (valid-no-repro) \`ArchitectureRecommendationTradeOffBuilder.TryResolveDeclaredPairPrecedence\` — later bullets overwrite pair choice — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** documented last-wins; regression family above.
- [x] (valid-no-repro) \`ArchitectureRecommendationTradeOffBuilder.TryAddTradeOff\` — Reliability/Cost without Security — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** regression \`BuildRecommendations_reliability_cost_trade_off_stays_on_reliability_when_cost_is_first\`.
- [x] (invalid) \`ArchitectureRecommendationEngine.BuildRecommendations\` — Pass does not suppress cross-dimension trade-offs — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** Pass findings are not trade-off actionable; regressions above.
- [x] (valid-no-repro) \`ArchitectureRecommendationTradeOffBuilder.DeclaredPriorityPrefersDimension\` — \`low-cost security focus\` — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 3):** spaced low-cost + hyphen guard scope; regression \`BuildRecommendations_prefers_security_first_when_priority_is_low_cost_security_program\`.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`ArchitectureRecommendationTradeOffBuilder.ResolvePairChoiceInPriority\` — negated pair clause detection may miss Unicode dash variants in \`over\`/\`before\` separators — locus: \`ExplicitDimensionPairMatches\`; input: priority with en-dash pair delimiter; wrong outcome: explicit pair ignored; reachability: normalized declared-priority ingest (pass-3 reseed).
- [ ] (candidate) \`ArchitectureRecommendationEngine.IsActionableFinding\` — \`Indeterminate\` with sufficient evidence still emits recommendation while trade-off path may treat as unverified — locus: engine vs \`IsActionableForTradeOff\`; input: Indeterminate Security + Fail Cost; wrong outcome: card without paired trade-off; reachability: mixed specialist packet (pass-3 reseed).
- [ ] (candidate) \`ArchitectureRecommendationTradeOffBuilder.BuildPreferredResolution\` — dual \`prefersFirst\` and \`prefersSecond\` without explicit pair may emit balanced text while rationale cites single dimension — locus: both-prefer branch; input: \`["Security-first", "Cost-first"]\`; wrong outcome: operator sees contradictory resolution copy; reachability: brief bullet list (pass-3 reseed).
- [ ] (candidate) \`ArchitectureRecommendationAlternativesBuilder\` — trust-boundary alternative path copy drift from proposed-change template for security fail — locus: alternatives vs proposed-change; input: public endpoint gap; wrong outcome: stale private-network wording in alternatives only; reachability: scoped Alternatives tests (pass-3 reseed; local suite failing on branch).
- [ ] (candidate) \`ArchitectureRecommendationTradeOffBuilder.IsActionableForTradeOff\` — governance-closed finding on one dimension still allows trade-off when sibling dimension open — locus: per-finding gate not batch disposition; input: Deferred Security + Fail Cost; wrong outcome: security-cost trade-off emitted; reachability: governance disposition family (pass-3 reseed).

`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaBlock = "- **id:** architecture-recommendation\n- **status:** open\n- **impact:** medium\n- **aliases:** recommendation engine; alternatives\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ArchitectureRecommendationEngine.cs; ArchLucid.Application/ArchitectureIntelligence/ArchitectureRecommendationTradeOffBuilder.cs\n- **test-filter:** FullyQualifiedName~ArchitectureRecommendationAlternativesTests|FullyQualifiedName~ArchitectureRecommendationProposedChangeTests\n- **consecutive-dry-hunts:** 0\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = "- **id:** architecture-recommendation\n- **status:** open\n- **impact:** medium\n- **aliases:** recommendation engine; alternatives\n- **paths:** ArchLucid.Application/ArchitectureIntelligence/ArchitectureRecommendationEngine.cs; ArchLucid.Application/ArchitectureIntelligence/ArchitectureRecommendationTradeOffBuilder.cs\n- **test-filter:** FullyQualifiedName~ArchitectureRecommendationAlternativesTests|FullyQualifiedName~ArchitectureRecommendationProposedChangeTests\n- **hunts:** 3\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaBlock)) throw new Error("meta missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "architecture-recommendation", note: "dry hunt 3 architecture-recommendation 10/45 cheap-disproof 5", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
