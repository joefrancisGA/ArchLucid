const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = "2026-12-02 seed hunt (seed-only dry #947 pass-946 reseed): rotation (`shouldRotate: true`; reason: 3 consecutive low-yield hunt(s) on `auth-return-path` (seed-only, seed-only, dry); picked `tenant-scoped-analyzer`). Cheap-disproof closed five pass-**946** `(candidate)` monitors — **valid-no-repro** switch + switch `+` (`ResolveSwitchExpression` populates `BranchSqlTexts`; `MergeAdjacentStringParts` cartesian merge after hit **#946**; parity `ARCH006_reports_unscoped_sql_for_switch_expression_when_other_arm_uses_scope_helper_and_sql_is_concatenated_with_static_suffix`), **valid-no-repro** four-or-more `Concat` args (`ResolveStringConcat` sequential `MergeAdjacentStringParts`; **#239** / **#946** suffix regression class), **valid-no-repro** interpolated hole then `Concat` (per-arg `ResolveCore` in `ResolveStringConcat`; **#239** interpolation diary), **invalid** `TryVisitRootCollectionWithoutBodyParameter` (symbol absent from `TenantScopedQueryScopeBindingAnalyzer` / resolver), **valid-no-repro** `QueryUnbufferedAsync` dual-branch concat (method in `DapperQueryMethodNames`; same `AnalyzeInvocation` SQL path as `Query`; static unbuffered regression exists). No hunt-ready promotion. Reseeded five pass-947 `(candidate)` monitors below. Scoped **53/53** `TenantScopedQueryScopeBindingAnalyzerTests` (Release, `RunAnalyzers=false`). Private beta: n/a.\n\n";

const openBlock = `- [ ] (candidate) \`TenantScopedSqlExpressionResolver.MergeAdjacentStringParts\` — \`+\` between two switch expressions with literal arms — locus: dual branch merge; input: switch + switch concatenation (monitor pass-**946**).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.ResolveStringConcat\` — four-or-more \`Concat\` arguments with alternating conditionals — locus: sequential fold; input: extra literal arm buried in third conditional (monitor pass-**946**).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.ResolveInterpolatedString\` — conditional hole plus following \`Concat\` — locus: hole resolve then concat fold; input: \`$"{cond}" + static\` then \`Concat\` (monitor pass-**946**).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.TryVisitRootCollectionWithoutBodyParameter\` — nested list elements each building conditional SQL — locus: element \`VisitObject\`; input: batch of DTOs with per-item ternary SQL (monitor pass-**946**).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`QueryUnbufferedAsync\` with SQL from dual-branch concat — locus: invocation entry vs \`Query\`; input: unbuffered overload with same concat shape (monitor pass-**946**).
`;

const closedBlock = `- [x] (valid-no-repro) \`MergeAdjacentStringParts\` — switch + switch — **cheap-disproof 2026-12-02 seed-only #947:** **#946** cartesian merge; switch+suffix regression.
- [x] (valid-no-repro) \`ResolveStringConcat\` — four-or-more args — **cheap-disproof 2026-12-02 seed-only #947:** sequential fold; **#239** class.
- [x] (valid-no-repro) \`ResolveInterpolatedString\` — hole then Concat — **cheap-disproof 2026-12-02 seed-only #947:** **#239** per-hole resolve.
- [x] (invalid) \`TryVisitRootCollectionWithoutBodyParameter\` — nested list ternary SQL — **cheap-disproof 2026-12-02 seed-only #947:** locus missing.
- [x] (valid-no-repro) \`TenantScopedQueryScopeBindingAnalyzer\` — Unbuffered dual-branch — **cheap-disproof 2026-12-02 seed-only #947:** shared invocation analysis.

`;

const reseed = `- [ ] (candidate) \`MergeAdjacentStringParts\` — conditional plus switch expression both with \`BranchSqlTexts\` inside \`string.Concat\` — locus: binary merge across mixed conditional shapes; input: ternary arg adjacent to switch arg (monitor pass-947).
- [ ] (candidate) \`ResolveStringConcat\` — \`Concat\` with parenthesized ternary then another parenthesized ternary — locus: per-arg unwrap; input: two grouped conditionals plus static middle arg (monitor pass-947).
- [ ] (candidate) \`ResolveNullCoalescing\` — \`??\` between two concatenated branch SQL locals — locus: branch union then concat; input: \`(a ?? b) + suffix\` where a/b carry branches (monitor pass-947).
- [ ] (candidate) \`TenantScopedSqlExpressionResolver.ResolveFromSymbol\` — SQL read through \`out\` parameter reassignment chain — locus: assignment tracking; input: helper assigns scoped SQL then overwrites with literal (monitor pass-947).
- [ ] (candidate) \`TenantScopedQueryScopeBindingAnalyzer\` — \`QueryMultipleAsync\` where SQL built from dual switch concat — locus: multi-result entry; input: same concat as **#946** on multi-query API (monitor pass-947).

`;

const zoneMarker = "## Zone: tenant-scoped-analyzer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const headerDiary = text.indexOf("2026-12-02 seed hunt (seed→hit #946):", zidx);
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
    note: "seed-only dry #947 pass-946; rotation from auth-return-path park",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_2.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
