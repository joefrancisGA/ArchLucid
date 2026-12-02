const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-governance-policy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #66): no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.*; local sync skipped on dirty checkout — hunted \`origin/bugsmash-2\` @ \`d697e7a163\`). Cheap-disproof closed five dry-**#65** \`(candidate)\` monitor rows — **invalid** outer whitespace on \`policyPackId\` finding property (\`PackIdsEquivalent\` + \`Guid.TryParse\` trim; \`MatchesAssignment_treats_canonical_n_policy_pack_id_property_as_equivalent_to_assignment\`; hit **#55** / dry **#64**); **valid-no-repro** interior tab in \`PolicyRuleId\` vs exact compliance key (outer trim only; token boundary; hit **#59** / dry **#64**); **valid-no-repro** padded \`ComplianceRuleKeys\` on assignment snapshot (\`PolicyPackAssignmentComplianceRuleKeysResolver.NormalizeKeys\` + \`EffectiveGovernanceSnapshotBuilder\` trim; hit **#54** / dry **#64**); **valid-no-repro** minimum Critical with Warning-only finding and warn-only \`[\"Critical\"]\` (threshold label contract; \`Evaluate_blocks_when_warn_only_list_names_finding_severity_but_threshold_label_is_higher\`; dry **#57** / dry **#64**); **valid-no-repro** interior double-space compliance key token (catalog key shape; hit **#54** / dry **#64**). Reseeded five dry-**#66** monitor rows below (recycled dry **#65** / hit **#58** themes). Scoped **1038/1040** \`PolicyPack|Governance\` (\`RunAnalyzers=false\`, Release; 2 pre-existing unrelated VM failures). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only dry #65):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — outer whitespace on \`policyPackId\` finding property bypasses assignment match — locus: \`PackIdsEquivalent\` trim; input: padded property pack id (monitor dry **#65** / dry **#64** / hit **#55**).
- [ ] (candidate) \`PolicyPackFindingMatcher.MatchesAssignment\` — interior tab embedded in \`PolicyRuleId\` vs exact compliance key — locus: token boundary; input: tab inside rule id (monitor dry **#65** / dry **#64** / hit **#59**).
- [ ] (candidate) \`CommittedGovernancePackAssignmentSnapshot.ComplianceRuleKeys\` — padded rule-key entries on assignment snapshot — locus: catalog-normalized keys; input: leading/trailing spaces on keys (monitor dry **#65** / dry **#64** / hit **#54**).
- [ ] (candidate) \`PreCommitGateEvaluator.Evaluate\` — minimum Critical threshold with Warning-only finding and warn-only \`[\"Critical\"]\` — locus: threshold label contract; input: severity ordinals vs labels (monitor dry **#65** / dry **#64** / dry **#57**).
- [ ] (candidate) \`PolicyPackFindingMatcher.RuleKeyAppearsAsToken\` — compliance key with interior double-space vs finding token — locus: catalog key shape; input: \`key  token\` (monitor dry **#65** / dry **#64** / hit **#54**).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (invalid) \`PolicyPackFindingMatcher.MatchesAssignment\` — outer whitespace on \`policyPackId\` finding property bypasses assignment match — **cheap-disproof 2026-12-02 thorough hunt dry #66:** dry **#65** monitor queue; hit **#55** / dry **#64**.
- [x] (valid-no-repro) \`PolicyPackFindingMatcher.MatchesAssignment\` — interior tab embedded in \`PolicyRuleId\` vs exact compliance key — **cheap-disproof 2026-12-02 thorough hunt dry #66:** dry **#65** monitor queue; hit **#59** / dry **#64**.
- [x] (valid-no-repro) \`CommittedGovernancePackAssignmentSnapshot.ComplianceRuleKeys\` — padded rule-key entries on assignment snapshot — **cheap-disproof 2026-12-02 thorough hunt dry #66:** dry **#65** monitor queue; hit **#54** / dry **#64**.
- [x] (valid-no-repro) \`PreCommitGateEvaluator.Evaluate\` — minimum Critical threshold with Warning-only finding and warn-only \`[\"Critical\"]\` — **cheap-disproof 2026-12-02 thorough hunt dry #66:** dry **#65** monitor queue; dry **#57** / dry **#64**.
- [x] (valid-no-repro) \`PolicyPackFindingMatcher.RuleKeyAppearsAsToken\` — compliance key with interior double-space vs finding token — **cheap-disproof 2026-12-02 thorough hunt dry #66:** dry **#65** monitor queue; hit **#54** / dry **#64**.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`PolicyPackFindingMatcher.EngineTypeReferencesPack\` — ASCII space after \`policy-pack:\` prefix before pack token — locus: \`PackIdsEquivalent\` suffix trim; input: \`policy-pack: {N}\`; reachability: monitor dry **#66** / dry **#65** / hit **#58**.
- [ ] (candidate) \`PreCommitGateThresholdParser.TryParseMinimumSeverity\` — numeric string \`\"2\"\` maps via enum ordinal not label — locus: \`Enum.TryParse\` + \`IsDefined\`; input: \`\"2\"\` threshold metadata; reachability: monitor dry **#66** / dry **#65** / hit **#58**.
- [ ] (candidate) \`GovernancePreviewService.PreviewActivationAsync\` — CR/LF padding on run \`CurrentManifestVersion\` — locus: version-reader path; input: embedded newline in version label; reachability: monitor dry **#66** / dry **#65** / dry **#219**.
- [ ] (candidate) \`PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes\` — complete findings snapshot marks \`Evaluated\` without pack evaluation signal — locus: complete-snapshot branch; input: complete snapshot + unrelated findings; reachability: monitor dry **#66** / dry **#65** / dry **#933**.
- [ ] (candidate) \`EffectiveGovernanceSnapshotBuilder.ResolveCoverageType\` — trailing whitespace on overlay pack display name — locus: ordinal catalog \`Contains\`; input: padded overlay name; reachability: monitor dry **#66** / dry **#65** / dry **#217**.

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  "**Hunts:** 65 · **Bugs found:** 43 · **Consecutive dry hunts:** 6",
  "**Hunts:** 66 · **Bugs found:** 43 · **Consecutive dry hunts:** 7"
);
text = text.replace(
  /(- \*\*id:\*\* application-governance-policy[\s\S]*?- \*\*hunts:\*\*) \d+(\n- \*\*bugs-found:\*\*) \d+(\n- \*\*consecutive-dry-hunts:\*\*) \d+(\n- \*\*last-hunt:\*\*) [^\n]+/,
  "$1 66$243$4 7$4 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "application-governance-policy", note: "thorough dry #66 governance-policy", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
