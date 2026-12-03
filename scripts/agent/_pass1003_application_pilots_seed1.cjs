const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-pilots\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only, pass #1):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.*). Picker **\`application-pilots\`** (\`seedHunt: true\`; catalog **unseeded**, **0** open rows). Re-read \`PilotBuyerSafeEvidenceGateEvaluator\`, \`SponsorSafeProofStatusMarkdownFormatter\`, \`PilotProofPackageCompletenessMapper\`, \`SponsorFirstValuePdfGate\`, and \`FirstValueReportBuilder\` export wiring after \`topology-proposal-merge\` tip — stale-proof vs live-deltas / gate families remain saturated (hunts **249**–**253**); no row met same-run failing-repro without duplicating intentional API-checklist mirrors. Scoped \`FullyQualifiedName~BuyerProofPack|FullyQualifiedName~BoardPack\` **269/269** @ \`55a914cbcc\` (\`RunAnalyzers=false\`). Seeded five pass-#1 \`(candidate)\` monitors below; no production code changed. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-17 thorough hunt (hunt 253, dry):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const reseed = `- [ ] (candidate) \`PilotSponsorSafeSendableAllClearHonestyCopy.FormatProofSendabilityMirrorCell\` — proof-package API mirror all-clear suffix still keys on persisted \`ProofSendability\` string without gate arm — locus: mirror cell helper; input: stale \`Sendable\` proof with live \`SendableWithCaveats\` gate; wrong outcome: contradictory all-clear on checklist row; reachability: proof-package section only (pass-1 reseed).\n- [ ] (candidate) \`SponsorDecisionDeltaNoveltyResolver.BuildConfidenceBasisSummary\` — LLM trace disclosure requires both deltas and proof \`LlmCallCountResolved\` — locus: confidence basis string; input: stale proof unresolved with live deltas resolved; wrong outcome: understates traces; reachability: decision-delta novelty card (pass-1 reseed).\n- [ ] (candidate) \`SponsorFirstValuePdfGate.ResolveBlockReason\` — projected-dollar block uses \`RoiClaimGate\` else stale proof baseline flag when deltas null arm races builder — locus: demo vs non-demo branch; input: stale proof sponsor-safe baselines with live gate blocking; wrong outcome: PDF fail-open; reachability: sponsor PDF export (pass-1 reseed).\n- [ ] (candidate) \`PilotValueReportMarkdownFormatter\` — agent-types partial-sample banner when \`RunDetailsTruncated\` but \`RunDetailSampleLoadedNoRows\` — locus: agent types section; input: cap with zero successful detail loads; wrong outcome: lists types without not-computed disclaimer; reachability: tenant value report markdown (pass-1 reseed).\n- [ ] (candidate) \`PilotProofPackageCompletenessMapper.Build\` — persisted \`ProofSendability\` enum string casing vs markdown gate mirrors ordinal compare — locus: mapper \`ToString()\` on sendability; input: culture-invariant serialization drift; wrong outcome: mirror mismatch; reachability: proof JSON contract (pass-1 reseed).\n\n`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaOld = "- **id:** application-pilots\n- **status:** unseeded\n- **impact:** medium\n- **aliases:** buyer proof pack; board pack; pilot artifacts\n- **paths:** ArchLucid.Application/Pilots/\n- **test-filter:** FullyQualifiedName~BuyerProofPack|FullyQualifiedName~BoardPack\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = "- **id:** application-pilots\n- **status:** open\n- **impact:** medium\n- **aliases:** buyer proof pack; board pack; pilot artifacts\n- **paths:** ArchLucid.Application/Pilots/\n- **test-filter:** FullyQualifiedName~BuyerProofPack|FullyQualifiedName~BoardPack\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaOld)) throw new Error("meta block missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "seed-only", zoneId: "application-pilots", note: "application-pilots seed-only pass 1 reseed 269/269", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);

console.log("ok");
