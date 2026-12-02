const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: review-recurrence\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 thorough hunt (dry #59): no rotation (`shouldRotate: false`; `finding-disposition`";
if (text.indexOf(guard, zidx, 5000) >= 0) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} low-yield streak **1/3** before record). Cheap-disproof closed five dry-**#58** \`(candidate)\` monitor rows (all **valid-no-repro** with cited regressions) — \`@annually\` Cronos synonym (\`IsSupportedCronExpression_accepts_annually_as_cronos_calendar_synonym\`; dry **#57**); mixed-case \`@Monthly\` (\`IsSupportedCronExpression_accepts_mixed_case_Monthly_alias\`); five-field cron at \`DateTime.MaxValue\` throws (\`ComputeNextRunUtc_five_field_cron_at_max_value_throws\`); \`@hourly \` trailing ASCII space (\`IsSupportedCronExpression_accepts_hourly_alias_with_trailing_ascii_space\`); \`@yearly\` batch at MaxValue throws (\`ComputeNextRunsUtc_yearly_alias_at_max_value_throws_on_first_iteration\`). Reseeded five dry-**#59** monitor rows below (recycled dry **#58** / dry **#56** distinct themes). Scoped **68/68** \`ArchitectureReviewRecurrenceNextRunCalculatorTests\` (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #58):", zidx);
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const start = text.indexOf("- [ ] (candidate) `IsSupportedCronExpression` — typo alias `@annually`", zidx);
const end = text.indexOf("2026-12-02 seed hunt (seed-only dry #57):", start);
if (start < 0 || end < 0) throw new Error("block bounds missing: " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`IsSupportedCronExpression\` — typo alias \`@annually\` vs \`@yearly\` Cronos acceptance — **cheap-disproof 2026-12-02 thorough hunt dry #59:** dry **#58** queue; regression \`IsSupportedCronExpression_accepts_annually_as_cronos_calendar_synonym\`.
- [x] (valid-no-repro) \`IsSupportedCronExpression\` — mixed-case \`@Monthly\` calendar alias — **cheap-disproof 2026-12-02 thorough hunt dry #59:** dry **#58** queue; regression \`IsSupportedCronExpression_accepts_mixed_case_Monthly_alias\`.
- [x] (valid-no-repro) \`ComputeNextRunUtc\` — five-field cron at \`DateTime.MaxValue\` reference — **cheap-disproof 2026-12-02 thorough hunt dry #59:** dry **#58** queue; regression \`ComputeNextRunUtc_five_field_cron_at_max_value_throws\`.
- [x] (valid-no-repro) \`IsSupportedCronExpression\` — trailing ASCII space on interval alias (\`@hourly \`) — **cheap-disproof 2026-12-02 thorough hunt dry #59:** dry **#58** queue; regression \`IsSupportedCronExpression_accepts_hourly_alias_with_trailing_ascii_space\`.
- [x] (valid-no-repro) \`ComputeNextRunsUtc\` — \`@yearly\` batch preview at \`DateTime.MaxValue\` throws on first iteration — **cheap-disproof 2026-12-02 thorough hunt dry #59:** dry **#58** queue; regression \`ComputeNextRunsUtc_yearly_alias_at_max_value_throws_on_first_iteration\`.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`ComputeNextRunsUtc\` — batch preview ignores \`isScheduleEnabled\` while single-run honors disabled schedule — locus: preview API; input: disabled schedule + batch count (monitor dry **#59** / dry **#58**).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@montly\` typo alias rejected — locus: Cronos alias allowlist; input: \`@montly\` (monitor dry **#59** / dry **#58**).
- [ ] (candidate) \`IsSupportedCronExpression\` — \`@weekley\` typo alias rejected — locus: alias allowlist; input: \`@weekley\` (monitor dry **#59** / dry **#58**).
- [ ] (candidate) \`IsSupportedCronExpression\` — thin space U+2009 between five-field tokens — locus: interior whitespace; input: thin-space separated fields (monitor dry **#59** / dry **#58**).
- [ ] (candidate) \`ComputeNextRunUtc\` — \`DateTime.MinValue\` reference with \`@hourly\` returns future instant — locus: Cronos advance; input: MinValue + \`@hourly\` (monitor dry **#59** / dry **#58**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*id:\*\* review-recurrence\n- \*\*status:\*\* open\n- \*\*impact:\*\* low[\s\S]*?- \*\*hunts:\*\* 58\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 25\n- \*\*last-hunt:\*\* 2026-12-02/,
  (block) =>
    block
      .replace("- **hunts:** 58", "- **hunts:** 59")
      .replace("- **consecutive-dry-hunts:** 25", "- **consecutive-dry-hunts:** 26"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 2,
  outcome: "dry",
  zoneId: "review-recurrence",
  note: "thorough dry #59 review-recurrence",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
