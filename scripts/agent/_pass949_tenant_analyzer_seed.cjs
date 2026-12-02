const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 seed hunt (seed-only dry #949 pass-948): no rotation (`shouldRotate: false`; `tenant-scoped-analyzer` low-yield streak **2→3/3** — zone parks on next automatic pick unless hinted). Cheap-disproof closed five pass-948 `(candidate)` monitors — **valid-no-repro** `string.Concat(switch, literal, switch)` three-arg fold (`ResolveStringConcat` sequential `MergeAdjacentStringParts`; **#946** cartesian class), **valid-no-repro** nested `+` inside switch arm (`ResolveSwitchExpression` per-arm `ResolveCore`), **valid-no-repro** switch inside interpolation hole (per-hole `ResolveCore`; runtime hole retains static prefix class from **#235**), **valid-no-repro** `BuildSql(flag)` callee ternary at Dapper call (`TryResolveFromMethodInvocation` with `allowParameterizedCallee`; regression `ARCH006_reports_unscoped_sql_for_ternary_method_return_at_query_argument`), **valid-no-repro** `ExecuteReaderAsync` + dual conditional concat (`ExecuteReaderAsync` in `DapperQueryMethodNames`; shared `AnalyzeInvocation` path; `ExecuteReaderStoredProcRepository` parity probe class). No hunt-ready promotion. Reseeded five pass-949 `(candidate)` monitors below (hint-only while parked). Scoped **53/53** (Release, `RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`MergeAdjacentStringParts\` — \`string.Concat\` of switch then static then switch — locus: three-arg fold; input: switch, literal, switch with \`dbo.Runs\` literal arm (monitor pass-948).
- [ ] (candidate) \`ResolveBinaryAdd\` — nested \`+\` inside switch arm before concat fold — locus: arm \`ResolveCore\`; input: switch arm builds SQL with inner \`+\` (monitor pass-948).
- [ ] (candidate) \`ResolveInterpolatedString\` — switch expression inside interpolation hole — locus: hole resolve; input: \`$\` + switch in hole (monitor pass-948).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.TryResolveFromMethodInvocation\` — callee returns conditional SQL via ternary — locus: allowParameterizedCallee; input: \`BuildSql(flag)\` at Dapper call (monitor pass-948).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`ExecuteReaderAsync\` with SQL from dual conditional concat — locus: reader entry; input: same **#946** concat on reader API (monitor pass-948).
`;

const closedBlock = `- [x] (valid-no-repro) \`MergeAdjacentStringParts\` — switch-literal-switch Concat — **cheap-disproof 2026-12-02 seed-only #949:** sequential fold; **#946** class.
- [x] (valid-no-repro) \`ResolveBinaryAdd\` — nested + in switch arm — **cheap-disproof 2026-12-02 seed-only #949:** per-arm resolve.
- [x] (valid-no-repro) \`ResolveInterpolatedString\` — switch in hole — **cheap-disproof 2026-12-02 seed-only #949:** per-hole ResolveCore; **#235** prefix class.
- [x] (valid-no-repro) \`TryResolveFromMethodInvocation\` — BuildSql ternary — **cheap-disproof 2026-12-02 seed-only #949:** ARCH006_reports_unscoped_sql_for_ternary_method_return_at_query_argument.
- [x] (valid-no-repro) \`TenantScopedQueryScopeBindingAnalyzer\` — ExecuteReader dual concat — **cheap-disproof 2026-12-02 seed-only #949:** shared invocation path.

`;

const reseed = `- [ ] (candidate) \`MergeAdjacentStringParts\` — \`??\` coalesce of two switch SQL locals then static suffix — locus: coalesce union then concat; input: \`(sw1 ?? sw2) + " ORDER BY"\` (monitor pass-949; hint-only if parked).
- [ ] (candidate) \`ResolveStringConcat\` — \`Join\` over per-item conditional SQL fragments — locus: Join handled as Concat; input: multi-segment Join with dbo literal (monitor pass-949; hint-only if parked).
- [ ] (candidate) \`ResolveConditional\` — switch expression as when-arm inside ternary — locus: nested branch merge; input: ternary when-arm is switch with dbo literal (monitor pass-949; hint-only if parked).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`CommandDefinition\` object creation SQL path — locus: TryGetCommandDefinitionSqlExpression; input: new CommandDefinition(unscoped sql) (monitor pass-949; hint-only if parked).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver\` — record \`with\` expression copying SQL field — locus: record copy tracking; input: record with unscoped Sql property at call (monitor pass-949; hint-only if parked).

`;

const zoneMarker = "## Zone: tenant-scoped-analyzer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 seed hunt (seed-only dry #948 pass-947):", zidx);
const insertAt = headerDiary >= 0 ? headerDiary : zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + closedBlock + text.slice(insertAt);

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing");
text = text.slice(0, ftIdx) + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "seed-only",
    zoneId: "tenant-scoped-analyzer",
    note: "seed-only dry #949 pass-948 closed; streak 3/3 park next",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
