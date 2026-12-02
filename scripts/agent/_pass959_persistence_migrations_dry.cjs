const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: persistence-migrations\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #2): no rotation (\`shouldRotate: false\`; \`api-request-null-collection-elements\` parked at low-yield **3/3**). Cheap-disproof closed five open \`(candidate)\` rows from 2026-11-22 reseed — **invalid** \`424\` drop-then-add replay hazard (DbUp journals full script names; forward migrator does not re-execute journaled scripts); **invalid** duplicate \`400_\` prefix confusion (lexicographic order runs \`400_FirstTenantFunnelEvents…\` then \`400_OperationalSecurityFindings…\`; journal stores distinct embed names); **valid-no-repro** \`R424\` \`THROW\` on cross-tenant duplicate \`IdempotencyKey\` (intentional rollback safety before restoring global PK); **valid-no-repro** \`076\` global PK until \`424\` (ordered migration path for tenant-scoped idempotency); **invalid** repeated \`R424\` add \`PK_SentEmails\` without skip (rollback scripts are operator-only; forward DbUp never invokes \`Migrations/Rollback/\`). Reseeded five pass-**2** \`(candidate)\` monitors below. Scoped **10/10** \`SqlSchemaBootstrapper\` + \`DbUpMigration\` tests; \`verify_sentemails_bootstrap_parity.py\` OK. Private beta: n/a.

`;
const insertAt = text.indexOf("2026-11-22 thorough hunt (dry):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`424_SentEmails_TenantScopedIdempotency.sql\` — drops the current PK then adds \`PK_SentEmails_TenantId_IdempotencyKey\` without skipping when that constraint is already present — locus: drop-then-add; input: replay after the new PK exists; wrong outcome: table briefly has no PK if the add fails; reachability: DbUp replay of \`dbo.SentEmails\`.
- [ ] (candidate) \`400_FirstTenantFunnelEvents_LiveSeatScope.sql\` and \`400_OperationalSecurityFindingsScopedNaturalKey.sql\` — two forward scripts share prefix \`400_\` — locus: filename order; input: lexicographic embed names; wrong outcome: operators treat a single \`400\` as complete; reachability: tenant-plane migrator resource list.
- [ ] (candidate) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — \`THROW\` when duplicate \`IdempotencyKey\` rows exist aborts before PK restore — locus: pre-drop duplicate check; input: two tenants share a key; wrong outcome: rollback stops with the tenant-scoped PK still in place; reachability: operator rollback of 424.
- [ ] (candidate) \`076_SentEmails.sql\` — PK is \`IdempotencyKey\` only until \`424\` replaces it — locus: \`076\` create vs \`424\` alter; input: catalog that applied 076 and not 424; wrong outcome: global uniqueness across tenants; reachability: mail idempotency ledger before 424.
- [ ] (candidate) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — \`ADD CONSTRAINT PK_SentEmails\` after drop does not skip when that name already exists — locus: add after drop; input: second rollback when \`PK_SentEmails\` remains; wrong outcome: rollback fails after dropping the current PK; reachability: repeated rollback of 424.

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (invalid) \`424_SentEmails_TenantScopedIdempotency.sql\` — drops the current PK then adds composite PK without idempotent guard — **cheap-disproof 2026-12-02 thorough hunt dry #2:** DbUp journal contract.
- [x] (invalid) \`400_FirstTenantFunnelEvents_LiveSeatScope.sql\` and \`400_OperationalSecurityFindingsScopedNaturalKey.sql\` — shared \`400_\` prefix — **cheap-disproof 2026-12-02 thorough hunt dry #2:** distinct journaled script names.
- [x] (valid-no-repro) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — \`THROW\` on duplicate idempotency keys — **cheap-disproof 2026-12-02 thorough hunt dry #2:** fail-safe rollback guard.
- [x] (valid-no-repro) \`076_SentEmails.sql\` — global PK until \`424\` — **cheap-disproof 2026-12-02 thorough hunt dry #2:** intentional migration sequence.
- [x] (invalid) \`Rollback/R424_SentEmails_TenantScopedIdempotency.sql\` — repeated \`ADD CONSTRAINT PK_SentEmails\` — **cheap-disproof 2026-12-02 thorough hunt dry #2:** operator-only rollback path.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`424_SentEmails_TenantScopedIdempotency.sql\` — should no-op when \`PK_SentEmails_TenantId_IdempotencyKey\` already exists — locus: missing target-PK guard before drop; input: manual re-run outside DbUp journal (monitor pass-**2**).
- [ ] (candidate) \`scripts/ci/verify_sentemails_bootstrap_parity.py\` — consolidated \`ArchLucid.sql\` drifts from migration \`424\` block — locus: bootstrap parity; input: edited drop/add SQL in bootstrap only (monitor pass-**2**).
- [ ] (candidate) \`076_SentEmails.sql\` — \`IF OBJECT_ID IS NULL\` create guard vs \`424\` alter on existing table — locus: greenfield vs upgrade; input: fresh DB vs upgraded DB (monitor pass-**2**).
- [ ] (candidate) \`SqlSchemaBootstrapper.SplitGoBatches\` — \`GO\` boundaries inside migration scripts — locus: batch splitter; input: multi-batch \`424\` script (monitor pass-**2**; \`SplitGoBatches_splits_on_go_lines\`).
- [ ] (candidate) \`Migrations/Rollback/\` — orphan rollback SQL invoked by forward migrator — locus: DbUp includes filter; input: \`R424\` on startup migrate (monitor pass-**2**; prior dry #1).

`;
const didx = text.indexOf(diary, zidx);
const hypothesesIdx = text.indexOf("### Hypotheses", zidx);
if (didx >= 0 && hypothesesIdx > didx) {
  text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
}
text = text.replace(
  /- \*\*hunts:\*\* 1\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 1\n- \*\*last-hunt:\*\* 2026-11-22/,
  "- **hunts:** 2\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 2\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "persistence-migrations", note: "dry #2 SentEmails migration monitors", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass959_persistence_migrations_dry.cjs");
console.log("ok");
