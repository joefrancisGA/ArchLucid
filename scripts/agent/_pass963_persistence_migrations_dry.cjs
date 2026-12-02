const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: persistence-migrations\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #3): no rotation (\`shouldRotate: false\`; \`application-governance-policy\` parked after low-yield **3/3** — picker chose \`persistence-migrations\`). Cheap-disproof closed five pass-**2** \`(candidate)\` monitor rows — **invalid** \`424\` no-op when tenant-scoped PK already exists (DbUp \`SchemaVersions\` journal; manual re-run outside journal is operator-only); **valid-no-repro** \`verify_sentemails_bootstrap_parity.py\` drift (node parity check: exact migration **424** block embedded in \`ArchLucid.sql\`); **valid-no-repro** \`076\` create guard vs \`424\` alter (greenfield baseline + ordered tenant-plane script sequence); **valid-no-repro** \`SplitGoBatches\` on \`GO\` in **424** (\`SplitGoBatches_splits_on_go_lines\`; DbUp applies embedded scripts); **invalid** \`Migrations/Rollback/\` on forward migrate (\`ArchLucid.Persistence.csproj\` embeds \`Migrations\\\\*.sql\` only — \`Rollback/\` not embedded). Reseeded five pass-**3** \`(candidate)\` monitors below. Scoped **10/10** DbUp + \`SplitGoBatches\` unit tests; migration/schema filter **62/82** (\`RunAnalyzers=false\`, Release; **17** skipped integration, **3** pre-existing Docker integration failures). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #2):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`424_SentEmails_TenantScopedIdempotency.sql\` — should no-op when \`PK_SentEmails_TenantId_IdempotencyKey\` already exists — locus: missing target-PK guard before drop; input: manual re-run outside DbUp journal (monitor pass-**2**).
- [ ] (candidate) \`scripts/ci/verify_sentemails_bootstrap_parity.py\` — consolidated \`ArchLucid.sql\` drifts from migration \`424\` block — locus: bootstrap parity; input: edited drop/add SQL in bootstrap only (monitor pass-**2**).
- [ ] (candidate) \`076_SentEmails.sql\` — \`IF OBJECT_ID IS NULL\` create guard vs \`424\` alter on existing table — locus: greenfield vs upgrade; input: fresh DB vs upgraded DB (monitor pass-**2**).
- [ ] (candidate) \`SqlSchemaBootstrapper.SplitGoBatches\` — \`GO\` boundaries inside migration scripts — locus: batch splitter; input: multi-batch \`424\` script (monitor pass-**2**; \`SplitGoBatches_splits_on_go_lines\`).
- [ ] (candidate) \`Migrations/Rollback/\` — orphan rollback SQL invoked by forward migrator — locus: DbUp includes filter; input: \`R424\` on startup migrate (monitor pass-**2**; prior dry #1).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (invalid) \`424_SentEmails_TenantScopedIdempotency.sql\` — should no-op when \`PK_SentEmails_TenantId_IdempotencyKey\` already exists — **cheap-disproof 2026-12-02 thorough hunt dry #3:** pass-**2** monitor queue; DbUp journal contract.
- [x] (valid-no-repro) \`scripts/ci/verify_sentemails_bootstrap_parity.py\` — consolidated \`ArchLucid.sql\` drifts from migration \`424\` block — **cheap-disproof 2026-12-02 thorough hunt dry #3:** pass-**2** monitor queue; parity OK.
- [x] (valid-no-repro) \`076_SentEmails.sql\` — \`IF OBJECT_ID IS NULL\` create guard vs \`424\` alter — **cheap-disproof 2026-12-02 thorough hunt dry #3:** pass-**2** monitor queue; dry **#2**.
- [x] (valid-no-repro) \`SqlSchemaBootstrapper.SplitGoBatches\` — \`GO\` boundaries inside migration scripts — **cheap-disproof 2026-12-02 thorough hunt dry #3:** pass-**2** monitor queue; regression above.
- [x] (invalid) \`Migrations/Rollback/\` — orphan rollback SQL invoked by forward migrator — **cheap-disproof 2026-12-02 thorough hunt dry #3:** pass-**2** monitor queue; csproj embed scope; dry **#1**.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`424_SentEmails_TenantScopedIdempotency.sql\` — drops the current PK then adds composite PK without idempotent guard — locus: drop-then-add; input: DbUp replay outside journal (monitor pass-**3** / dry **#2**).
- [ ] (candidate) \`400_FirstTenantFunnelEvents_LiveSeatScope.sql\` and \`400_OperationalSecurityFindingsScopedNaturalKey.sql\` — shared \`400_\` prefix — locus: filename order; input: lexicographic embed names (monitor pass-**3** / dry **#2**).
- [ ] (candidate) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — \`THROW\` on duplicate \`IdempotencyKey\` — locus: pre-drop duplicate check; input: cross-tenant duplicate keys (monitor pass-**3** / dry **#2**).
- [ ] (candidate) \`076_SentEmails.sql\` — global PK until \`424\` — locus: \`076\` create vs \`424\` alter; input: catalog before **424** (monitor pass-**3** / dry **#2**).
- [ ] (candidate) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — repeated \`ADD CONSTRAINT PK_SentEmails\` — locus: operator rollback replay; input: second rollback (monitor pass-**3** / dry **#2**).

`;
const didx = text.indexOf(diary, zidx);
const hypothesesIdx = text.indexOf("### Hypotheses", zidx);
if (didx >= 0 && hypothesesIdx > didx) {
  text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
}
text = text.replace(
  /- \*\*hunts:\*\* 2\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 2\n- \*\*last-hunt:\*\* 2026-12-02/,
  "- **hunts:** 3\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "persistence-migrations", note: "thorough dry #3 persistence-migrations pass-2 closed", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
