const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: review-recurrence\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #58): no rotation (\`shouldRotate: false\`; \`finding-disposition\` low-yield streak **1/3** before record). Cheap-disproof closed five dry-**#57** \`(candidate)\` monitor rows — **valid-no-repro** batch preview omits \`isScheduleEnabled\` while single-run honors disable (\`ComputeNextRunsUtc_has_no_disabled_flag_while_single_run_honors_schedule_enabled\`; dry **#936**); **invalid** \`@montly\` typo rejection (\`IsSupportedCronExpression_rejects_montly_typo_alias\`); **invalid** \`@weekley\` typo rejection (\`IsSupportedCronExpression_rejects_weekley_typo_alias\`); **valid-no-repro** thin space U+2009 between cron fields (\`IsSupportedCronExpression_rejects_interior_thin_space_between_cron_fields\`); **valid-no-repro** \`DateTime.MinValue\` + \`@hourly\` advances to future UTC (\`ComputeNextRunUtc_from_min_value_with_hourly_alias_returns_future_instant\`). Reseeded five dry-**#58** monitor rows below (recycled dry **#57** / dry **#56** themes). Scoped **68/68** \`ArchitectureReviewRecurrenceNextRunCalculatorTests\` (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only dry #57):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`ComputeNextRunsUtc\` — batch preview ignores \`isScheduleEnabled\` while single-run honors disabled schedule — locus: preview API; input: disabled schedule + batch count (monitor dry **#57**; \`ComputeNextRunsUtc_has_no_disabled_flag_while_single_run_honors_schedule_enabled\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@montly\` typo alias rejected — locus: Cronos alias allowlist; input: \`@montly\` (monitor dry **#57**; \`IsSupportedCronExpression_rejects_montly_typo_alias\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@weekley\` typo alias rejected — locus: alias allowlist; input: \`@weekley\` (monitor dry **#57**; \`IsSupportedCronExpression_rejects_weekley_typo_alias\`).
- [ ] (candidate) \`IsSupportedCronExpression\` — thin space U+2009 between five-field tokens — locus: interior whitespace; input: thin-space separated fields (monitor dry **#57**; \`IsSupportedCronExpression_rejects_interior_thin_space_between_cron_fields\`).
- [ ] (candidate) \`ComputeNextRunUtc\` — \`DateTime.MinValue\` reference with \`@hourly\` returns future instant — locus: Cronos advance; input: MinValue + \`@hourly\` (monitor dry **#57**; \`ComputeNextRunUtc_from_min_value_with_hourly_alias_returns_future_instant\`).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`ComputeNextRunsUtc\` — batch preview ignores \`isScheduleEnabled\` while single-run honors disabled schedule — **cheap-disproof 2026-12-02 thorough hunt dry #58:** dry **#57** monitor queue; dry **#56** / dry **#936**.
- [x] (invalid) \`IsSupportedCronExpression\` — \`@montly\` typo alias rejected — **cheap-disproof 2026-12-02 thorough hunt dry #58:** dry **#57** monitor queue; regression above.
- [x] (invalid) \`IsSupportedCronExpression\` — \`@weekley\` typo alias rejected — **cheap-disproof 2026-12-02 thorough hunt dry #58:** dry **#57** monitor queue; regression above.
- [x] (valid-no-repro) \`IsSupportedCronExpression\` — thin space U+2009 between five-field tokens — **cheap-disproof 2026-12-02 thorough hunt dry #58:** dry **#57** monitor queue; regression above.
- [x] (valid-no-repro) \`ComputeNextRunUtc\` — \`DateTime.MinValue\` reference with \`@hourly\` returns future instant — **cheap-disproof 2026-12-02 thorough hunt dry #58:** dry **#57** monitor queue; regression above.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`IsSupportedCronExpression\` — typo alias \`@annually\` vs \`@yearly\` Cronos acceptance — locus: Cronos calendar synonyms; input: \`@annually\` (monitor dry **#58** / dry **#57**).
- [ ] (candidate) \`IsSupportedCronExpression\` — mixed-case \`@Monthly\` calendar alias — locus: alias case folding; input: \`@Monthly\` (monitor dry **#58** / dry **#57**).
- [ ] (candidate) \`ComputeNextRunUtc\` — five-field cron at \`DateTime.MaxValue\` reference — locus: Cronos overflow; input: MaxValue + five-field (monitor dry **#58** / dry **#57**).
- [ ] (candidate) \`IsSupportedCronExpression\` — trailing ASCII space on interval alias (\`@hourly \`) — locus: \`Trim()\` boundary; input: \`@hourly \` (monitor dry **#58** / dry **#57**).
- [ ] (candidate) \`ComputeNextRunsUtc\` — \`@yearly\` batch preview at \`DateTime.MaxValue\` throws on first iteration — locus: batch overflow; input: MaxValue + batch (monitor dry **#58** / dry **#57**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*hunts:\*\* 57\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 24\n- \*\*last-hunt:\*\* 2026-12-02/,
  "- **hunts:** 58\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 25\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "review-recurrence", note: "thorough dry #58 review-recurrence", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
