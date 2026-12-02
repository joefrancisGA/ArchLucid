const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: review-recurrence\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only dry #57): no rotation (\`shouldRotate: false\`; \`persistence-migrations\` low-yield streak **1/3**). Cheap-disproof closed five dry-**#56** \`(candidate)\` monitors (all **valid-no-repro** with cited regressions) — \`@annually\` Cronos synonym; mixed-case \`@Monthly\`; five-field cron at \`DateTime.MaxValue\` throws; \`@hourly \` trailing ASCII space after \`Trim()\`; \`@yearly\` batch preview at MaxValue throws on first iteration. Reseeded five dry-**#57** monitor rows below. Scoped **68/68** \`ArchitectureReviewRecurrenceNextRunCalculatorTests\` (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-11-03 thorough hunt (dry #56):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`IsSupportedCronExpression\` — typo alias \`@annually\` vs \`@yearly\` Cronos acceptance — locus: Cronos calendar synonyms; input: \`@annually\` (\`IsSupportedCronExpression_accepts_annually_as_cronos_calendar_synonym\`; monitor dry **#56** / dry **#53**).
- [ ] (candidate) \`IsSupportedCronExpression\` — mixed-case \`@Monthly\` calendar alias — locus: alias normalization; input: \`@Monthly\` (\`IsSupportedCronExpression_accepts_mixed_case_Monthly_alias\`; monitor dry **#56** / dry **#53**).
- [ ] (candidate) \`ComputeNextRunUtc\` — five-field cron at \`DateTime.MaxValue\` reference — locus: Cronos overflow; input: MaxValue + five-field cron (\`ComputeNextRunUtc_five_field_cron_at_max_value_throws\`; monitor dry **#56** / dry **#53**).
- [ ] (candidate) \`IsSupportedCronExpression\` — trailing ASCII space on interval alias (\`@hourly \`) — locus: \`Trim()\` boundary; input: \`@hourly \` (\`IsSupportedCronExpression_accepts_hourly_alias_with_trailing_ascii_space\`; monitor dry **#56** / dry **#53** / dry **#47**).
- [ ] (candidate) \`ComputeNextRunsUtc\` — \`@yearly\` batch preview at \`DateTime.MaxValue\` throws on first iteration — locus: batch loop overflow; input: MaxValue reference (\`ComputeNextRunsUtc_yearly_alias_at_max_value_throws_on_first_iteration\`; monitor dry **#56** / dry **#53**).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`IsSupportedCronExpression\` — typo alias \`@annually\` vs \`@yearly\` Cronos acceptance — **cheap-disproof 2026-12-02 seed hunt dry #57:** regression \`IsSupportedCronExpression_accepts_annually_as_cronos_calendar_synonym\`.
- [x] (valid-no-repro) \`IsSupportedCronExpression\` — mixed-case \`@Monthly\` calendar alias — **cheap-disproof 2026-12-02 seed hunt dry #57:** regression \`IsSupportedCronExpression_accepts_mixed_case_Monthly_alias\`.
- [x] (valid-no-repro) \`ComputeNextRunUtc\` — five-field cron at \`DateTime.MaxValue\` reference — **cheap-disproof 2026-12-02 seed hunt dry #57:** regression \`ComputeNextRunUtc_five_field_cron_at_max_value_throws\`.
- [x] (valid-no-repro) \`IsSupportedCronExpression\` — trailing ASCII space on interval alias (\`@hourly \`) — **cheap-disproof 2026-12-02 seed hunt dry #57:** regression \`IsSupportedCronExpression_accepts_hourly_alias_with_trailing_ascii_space\`.
- [x] (valid-no-repro) \`ComputeNextRunsUtc\` — \`@yearly\` batch preview at \`DateTime.MaxValue\` throws on first iteration — **cheap-disproof 2026-12-02 seed hunt dry #57:** regression \`ComputeNextRunsUtc_yearly_alias_at_max_value_throws_on_first_iteration\`.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`ComputeNextRunsUtc\` — batch preview ignores \`isScheduleEnabled\` while single-run honors disabled schedule — locus: preview API; input: disabled schedule + batch count (monitor dry **#57**; \`ComputeNextRunsUtc_has_no_disabled_flag_while_single_run_honors_schedule_enabled\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@montly\` typo alias rejected — locus: Cronos alias allowlist; input: \`@montly\` (monitor dry **#57**; \`IsSupportedCronExpression_rejects_montly_typo_alias\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@weekley\` typo alias rejected — locus: alias allowlist; input: \`@weekley\` (monitor dry **#57**; \`IsSupportedCronExpression_rejects_weekley_typo_alias\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — thin space U+2009 between five-field tokens — locus: interior whitespace; input: thin-space separated fields (monitor dry **#57**; \`IsSupportedCronExpression_rejects_interior_thin_space_between_cron_fields\`).
- [ ] (candidate) \`ComputeNextRunUtc\` — \`DateTime.MinValue\` reference with \`@hourly\` returns future instant — locus: Cronos advance; input: MinValue + \`@hourly\` (monitor dry **#57**; \`ComputeNextRunUtc_from_min_value_with_hourly_alias_returns_future_instant\`).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /(- \*\*id:\*\* review-recurrence[\s\S]*?- \*\*test-filter:\*\* FullyQualifiedName~ArchitectureReviewRecurrenceNextRunCalculatorTests\n)(- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 0\n)/,
  "$1- **hunts:** 57\n$2- **last-hunt:** 2026-12-02\n"
);
if (!text.includes("- **hunts:** 57")) {
  text = text.replace(
    /(- \*\*test-filter:\*\* FullyQualifiedName~ArchitectureReviewRecurrenceNextRunCalculatorTests\n)(- \*\*bugs-found:\*\* 0)/,
    "$1- **hunts:** 57\n$2"
  );
  text = text.replace(/(- \*\*id:\*\* review-recurrence[\s\S]*?- \*\*consecutive-dry-hunts:\*\* )0/, "$121");
}
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "review-recurrence", note: "dry #57 recycled cron monitors", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass960_review_recurrence_seed.cjs");
console.log("ok");
