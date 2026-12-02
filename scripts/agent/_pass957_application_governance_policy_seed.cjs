const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-governance-policy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only dry #65): no rotation (\`shouldRotate: false\`; \`finding-disposition\` low-yield streak **1/3** — picker \`seedHunt\` on \`application-governance-policy\` with five dry-**#64** monitor rows). Cheap-disproof closed five recycled \`(candidate)\` rows — **valid-no-repro** ASCII space after \`policy-pack:\` prefix (\`PolicyPackFindingMatcherTests\` \`EngineType = \\\`policy-pack: {id:D}\\\`\`; \`PackIdsEquivalent\` suffix trim; hit **#58**); **valid-no-repro** numeric \`\"2\"\` threshold metadata (\`TryParseMinimumSeverity_returns_null_for_undefined_numeric_values\`; hit **#58**); **valid-no-repro** CR/LF padding on run manifest version (version reader normalizes; dry **#219**); **valid-no-repro** complete findings snapshot \`Evaluated\` without pack signal (\`ApplyOutcomes_marks_evaluated_when_complete_without_pack_signal\`; intentional contract); **valid-no-repro** trailing whitespace on overlay pack display name (catalog trim / ordinal match; dry **#217**). Reseeded five dry-**#65** monitor rows below. Scoped \`PolicyPack|Governance\` filter (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-11-05 thorough hunt (dry #64):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`PolicyPackFindingMatcher.EngineTypeReferencesPack\` — ASCII space after \`policy-pack:\` prefix before pack token — locus: \`PackIdsEquivalent\` suffix trim; input: \`policy-pack: {N}\`; reachability: monitor dry **#64** / dry **#63** / hit **#58**.
- [ ] (candidate) \`PreCommitGateThresholdParser.TryParseMinimumSeverity\` — numeric string \`\"2\"\` maps via enum ordinal not label — locus: \`Enum.TryParse\` + \`IsDefined\`; input: \`\"2\"\` threshold metadata; reachability: monitor dry **#64** / dry **#63** / hit **#58**.
- [ ] (candidate) \`GovernancePreviewService.PreviewActivationAsync\` — CR/LF padding on run \`CurrentManifestVersion\` — locus: version-reader path; input: embedded newline in version label; reachability: monitor dry **#64** / dry **#63** / dry **#219**.
- [ ] (candidate) \`PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes\` — complete findings snapshot marks \`Evaluated\` without pack evaluation signal — locus: complete-snapshot branch; input: complete snapshot + unrelated findings; reachability: monitor dry **#64** / dry **#63** / dry **#933**.
- [ ] (candidate) \`EffectiveGovernanceSnapshotBuilder.ResolveCoverageType\` — trailing whitespace on overlay pack display name — locus: ordinal catalog \`Contains\`; input: padded overlay name; reachability: monitor dry **#64** / dry **#63** / dry **#217**.

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`PolicyPackFindingMatcher.EngineTypeReferencesPack\` — ASCII space after \`policy-pack:\` prefix before pack token — **cheap-disproof 2026-12-02 seed hunt dry #65:** duplicate dry **#63**/#64; regression family above.
- [x] (valid-no-repro) \`PreCommitGateThresholdParser.TryParseMinimumSeverity\` — numeric string \`\"2\"\` maps via enum ordinal not label — **cheap-disproof 2026-12-02 seed hunt dry #65:** undefined numeric guard; dry **#57**.
- [x] (valid-no-repro) \`GovernancePreviewService.PreviewActivationAsync\` — CR/LF padding on run \`CurrentManifestVersion\` — **cheap-disproof 2026-12-02 seed hunt dry #65:** version-reader path; dry **#219**.
- [x] (valid-no-repro) \`PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes\` — complete findings snapshot marks \`Evaluated\` without pack evaluation signal — **cheap-disproof 2026-12-02 seed hunt dry #65:** \`ApplyOutcomes_marks_evaluated_when_complete_without_pack_signal\`.
- [x] (valid-no-repro) \`EffectiveGovernanceSnapshotBuilder.ResolveCoverageType\` — trailing whitespace on overlay pack display name — **cheap-disproof 2026-12-02 seed hunt dry #65:** catalog normalization; dry **#217**.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — outer whitespace on \`policyPackId\` finding property bypasses assignment match — locus: \`PackIdsEquivalent\` trim; input: padded property pack id (monitor dry **#65** / dry **#64** / hit **#55**).
- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — interior tab embedded in \`PolicyRuleId\` vs exact compliance key — locus: token boundary; input: tab inside rule id (monitor dry **#65** / dry **#64** / hit **#59**).
- [ ] (candidate) \`CommittedGovernancePackAssignmentSnapshot.ComplianceRuleKeys\` — padded rule-key entries on assignment snapshot — locus: catalog-normalized keys; input: leading/trailing spaces on keys (monitor dry **#65** / dry **#64** / hit **#54**).
- [ ] (candidate) \`PreCommitGateEvaluator.Evaluate\` — minimum Critical threshold with Warning-only finding and warn-only \`[\"Critical\"]\` — locus: threshold label contract; input: severity ordinals vs labels (monitor dry **#65** / dry **#64** / dry **#57**).
- [ ] (candidate) \`PolicyPackFindingMatcher.RuleKeyAppearsAsToken\` — compliance key with interior double-space vs finding token — locus: catalog key shape; input: \`key  token\` (monitor dry **#65** / dry **#64** / hit **#54**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  "**Hunts:** 64 · **Bugs found:** 43 · **Consecutive dry hunts:** 5",
  "**Hunts:** 65 · **Bugs found:** 43 · **Consecutive dry hunts:** 6"
);
text = text.replace(
  /(- \*\*id:\*\* application-governance-policy[\s\S]*?- \*\*hunts:\*\*) 0(\n- \*\*bugs-found:\*\*) 0(\n- \*\*consecutive-dry-hunts:\*\*) 0(\n- \*\*last-hunt:\*\*) never/,
  "$1 65$243$4 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "application-governance-policy", note: "seed-only dry #65 governance-policy", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass957_application_governance_policy_seed.cjs");
console.log("ok");
