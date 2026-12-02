const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-governance-policy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #67): no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.*; \`application-governance-policy\` low-yield streak **2/3** before record; local sync skipped on dirty checkout — hunted \`origin/bugsmash-2\` @ \`360b30b51b\`). Cheap-disproof closed five dry-**#66** \`(candidate)\` monitor rows — **valid-no-repro** ASCII space after \`policy-pack:\` prefix (\`MatchesAssignment_treats_ascii_space_after_policy_pack_prefix_as_pack_attributed\`; hit **#58** / dry **#65**); **valid-no-repro** numeric \`\"2\"\` threshold metadata (\`DefinedEnum.TryParse\` + \`Enum.IsDefined\` maps ordinal **2** → \`Error\`; hit **#58** / dry **#57**); **valid-no-repro** CR/LF padding on run \`CurrentManifestVersion\` (\`PreviewActivationAsync_loads_manifest_by_version_when_run_current_manifest_version_has_trailing_newline\`; dry **#219**); **valid-no-repro** complete findings snapshot marks \`Evaluated\` without pack signal (\`ApplyOutcomes_marks_evaluated_when_complete_without_pack_signal\`; dry **#933**); **valid-no-repro** trailing whitespace on overlay pack display name (catalog \`Contains\` on canonical pack \`Name\`; dry **#217**). Reseeded five dry-**#67** monitor rows below (recycled dry **#66** / hit **#59** matcher themes). Scoped **1038/1040** Application \`PolicyPack|Governance\` + **1/1** Api preview newline regression (\`RunAnalyzers=false\`, Release; 2 pre-existing unrelated Application VM failures). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #66):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`PolicyPackFindingMatcher.EngineTypeReferencesPack\` — ASCII space after \`policy-pack:\` prefix before pack token — locus: \`PackIdsEquivalent\` suffix trim; input: \`policy-pack: {N}\`; reachability: monitor dry **#66** / dry **#65** / hit **#58**.
- [ ] (candidate) \`PreCommitGateThresholdParser.TryParseMinimumSeverity\` — numeric string \`\"2\"\` maps via enum ordinal not label — locus: \`Enum.TryParse\` + \`IsDefined\`; input: \`\"2\"\` threshold metadata; reachability: monitor dry **#66** / dry **#65** / hit **#58**.
- [ ] (candidate) \`GovernancePreviewService.PreviewActivationAsync\` — CR/LF padding on run \`CurrentManifestVersion\` — locus: version-reader path; input: embedded newline in version label; reachability: monitor dry **#66** / dry **#65** / dry **#219**.
- [ ] (candidate) \`PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes\` — complete findings snapshot marks \`Evaluated\` without pack evaluation signal — locus: complete-snapshot branch; input: complete snapshot + unrelated findings; reachability: monitor dry **#66** / dry **#65** / dry **#933**.
- [ ] (candidate) \`EffectiveGovernanceSnapshotBuilder.ResolveCoverageType\` — trailing whitespace on overlay pack display name — locus: ordinal catalog \`Contains\`; input: padded overlay name; reachability: monitor dry **#66** / dry **#65** / dry **#217**.

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`PolicyPackFindingMatcher.EngineTypeReferencesPack\` — ASCII space after \`policy-pack:\` prefix before pack token — **cheap-disproof 2026-12-02 thorough hunt dry #67:** dry **#66** monitor queue; hit **#58** / dry **#65**.
- [x] (valid-no-repro) \`PreCommitGateThresholdParser.TryParseMinimumSeverity\` — numeric string \`\"2\"\` maps via enum ordinal not label — **cheap-disproof 2026-12-02 thorough hunt dry #67:** dry **#66** monitor queue; \`DefinedEnum\` ordinal contract; hit **#58**.
- [x] (valid-no-repro) \`GovernancePreviewService.PreviewActivationAsync\` — CR/LF padding on run \`CurrentManifestVersion\` — **cheap-disproof 2026-12-02 thorough hunt dry #67:** dry **#66** monitor queue; dry **#219**.
- [x] (valid-no-repro) \`PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes\` — complete findings snapshot marks \`Evaluated\` without pack evaluation signal — **cheap-disproof 2026-12-02 thorough hunt dry #67:** dry **#66** monitor queue; dry **#933**.
- [x] (valid-no-repro) \`EffectiveGovernanceSnapshotBuilder.ResolveCoverageType\` — trailing whitespace on overlay pack display name — **cheap-disproof 2026-12-02 thorough hunt dry #67:** dry **#66** monitor queue; dry **#217**.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — outer whitespace on \`policyPackId\` finding property bypasses assignment match — locus: \`PackIdsEquivalent\` trim; input: padded property pack id (monitor dry **#67** / dry **#66** / hit **#55**).
- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — interior tab embedded in \`PolicyRuleId\` vs exact compliance key — locus: token boundary; input: tab inside rule id (monitor dry **#67** / dry **#66** / hit **#59**).
- [ ] (candidate) \`CommittedGovernancePackAssignmentSnapshot.ComplianceRuleKeys\` — padded rule-key entries on assignment snapshot — locus: catalog-normalized keys; input: leading/trailing spaces on keys (monitor dry **#67** / dry **#66** / hit **#54**).
- [ ] (candidate) \`PreCommitGateEvaluator.Evaluate\` — minimum Critical threshold with Warning-only finding and warn-only \`[\"Critical\"]\` — locus: threshold label contract; input: severity ordinals vs labels (monitor dry **#67** / dry **#66** / dry **#57**).
- [ ] (candidate) \`PolicyPackFindingMatcher.RuleKeyAppearsAsToken\` — compliance key with interior double-space vs finding token — locus: catalog key shape; input: \`key  token\` (monitor dry **#67** / dry **#66** / hit **#54**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  "**Hunts:** 66 · **Bugs found:** 43 · **Consecutive dry hunts:** 7",
  "**Hunts:** 67 · **Bugs found:** 43 · **Consecutive dry hunts:** 8"
);
text = text.replace(
  /(- \*\*id:\*\* application-governance-policy[\s\S]*?- \*\*hunts:\*\*) \d+(\n- \*\*bugs-found:\*\*) \d+(\n- \*\*consecutive-dry-hunts:\*\*) \d+(\n- \*\*last-hunt:\*\*) [^\n]+/,
  "$1 67$243$4 8$4 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "application-governance-policy", note: "thorough dry #67 governance-policy; low-yield streak 2/3", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
