const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 seed hunt (seed-only dry #948 pass-947): no rotation (`shouldRotate: false`; `tenant-scoped-analyzer` low-yield streak **1→2/3**). Cheap-disproof closed five pass-947 `(candidate)` monitors — **valid-no-repro** ternary adjacent to switch inside `string.Concat` (`ResolveConditional` + `ResolveSwitchExpression` both emit `BranchSqlTexts`; `MergeAdjacentStringParts` cartesian merge after **#946**), **valid-no-repro** parenthesized ternaries with static middle arg (`ResolveCore` parenthesis unwrap; **#239** sequential `ResolveStringConcat` fold), **valid-no-repro** `(a ?? b) + suffix` with branch-carrying locals (`ResolveNullCoalescing` branch union then `ResolveBinaryAdd`; **#237** / nested coalesce regressions), **invalid** `out` parameter reassignment chain (resolver tracks assignments via `TryResolveFromSimpleAssignments`; no `out`-specific SQL propagation locus), **valid-no-repro** `QueryMultipleAsync` with dual-branch concat shape (`QueryMultipleAsync` in `DapperQueryMethodNames`; `ARCH006_reports_unscoped_sql_for_query_multiple_async_with_string_join` entry class). No hunt-ready promotion. Reseeded five pass-948 `(candidate)` monitors below. Scoped **53/53** `TenantScopedQueryScopeBindingAnalyzerTests` (Release, `RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`MergeAdjacentStringParts\` — conditional plus switch expression both with \`BranchSqlTexts\` inside \`string.Concat\` — locus: binary merge across mixed conditional shapes; input: ternary arg adjacent to switch arg (monitor pass-947).
- [ ] (candidate) \`ResolveStringConcat\` — \`Concat\` with parenthesized ternary then another parenthesized ternary — locus: per-arg unwrap; input: two grouped conditionals plus static middle arg (monitor pass-947).
- [ ] (candidate) \`ResolveNullCoalescing\` — \`??\` between two concatenated branch SQL locals — locus: branch union then concat; input: \`(a ?? b) + suffix\` where a/b carry branches (monitor pass-947).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.ResolveFromSymbol\` — SQL read through \`out\` parameter reassignment chain — locus: assignment tracking; input: helper assigns scoped SQL then overwrites with literal (monitor pass-947).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`QueryMultipleAsync\` where SQL built from dual switch concat — locus: multi-result entry; input: same concat as **#946** on multi-query API (monitor pass-947).
`;

const closedBlock = `- [x] (valid-no-repro) \`MergeAdjacentStringParts\` — ternary + switch in Concat — **cheap-disproof 2026-12-02 seed-only #948:** **#946** cartesian merge.
- [x] (valid-no-repro) \`ResolveStringConcat\` — parenthesized ternaries — **cheap-disproof 2026-12-02 seed-only #948:** parenthesis unwrap; **#239** fold.
- [x] (valid-no-repro) \`ResolveNullCoalescing\` — coalesce locals + suffix — **cheap-disproof 2026-12-02 seed-only #948:** branch union + binary add.
- [x] (invalid) \`ResolveFromSymbol\` — out-parameter chain — **cheap-disproof 2026-12-02 seed-only #948:** no out propagation locus.
- [x] (valid-no-repro) \`TenantScopedQueryScopeBindingAnalyzer\` — QueryMultiple dual concat — **cheap-disproof 2026-12-02 seed-only #948:** shared invocation path.

`;

const reseed = `- [ ] (candidate) \`MergeAdjacentStringParts\` — \`string.Concat\` of switch then static then switch — locus: three-arg fold; input: switch, literal, switch with \`dbo.Runs\` literal arm (monitor pass-948).
- [ ] (candidate) \`ResolveBinaryAdd\` — nested \`+\` inside switch arm before concat fold — locus: arm \`ResolveCore\`; input: switch arm builds SQL with inner \`+\` (monitor pass-948).
- [ ] (candidate) \`ResolveInterpolatedString\` — switch expression inside interpolation hole — locus: hole resolve; input: \`$\` + switch in hole (monitor pass-948).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.TryResolveFromMethodInvocation\` — callee returns conditional SQL via ternary — locus: allowParameterizedCallee; input: \`BuildSql(flag)\` at Dapper call (monitor pass-948).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`ExecuteReaderAsync\` with SQL from dual conditional concat — locus: reader entry; input: same **#946** concat on reader API (monitor pass-948).

`;

const zoneMarker = "## Zone: tenant-scoped-analyzer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 seed hunt (seed-only dry #947 pass-946 reseed):", zidx);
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
    note: "seed-only dry #948 pass-947 closed; streak 2/3",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
