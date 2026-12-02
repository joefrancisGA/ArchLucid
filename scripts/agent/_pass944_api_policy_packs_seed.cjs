const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed-only #944): no rotation (\`shouldRotate: false\`; \`persistence-identity\` low-yield streak **1/3** — picker chose unseeded \`api-policy-packs\`). Re-read PolicyPacks controller partials (CRUD, assignment, catalog mutate/read, simulate/validate); cheap-disproof closed five recycled pass-397 \`(candidate)\` monitors; no hunt-ready promotion; reseeded five pass-944 \`(candidate)\` monitors below. Scoped **104/104** \`PolicyPacksController\` filter (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const zoneMarker = "## Zone: api-policy-packs\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const openMatch = text.slice(zidx).match(
  /(- \[ \] \(candidate\) `PolicyPacksController\.SimulateBulk`[\s\S]*?- \[ \] \(candidate\) `PolicyPacksController\.Publish`[^\n]*\n)/,
);
if (!openMatch) throw new Error("open block missing");
const openBlock = openMatch[1];

const closedBlock = `- [x] (valid-no-repro) \`PolicyPacksController.SimulateBulk\` — all-whitespace run id list — **cheap-disproof 2026-12-02 seed hunt #944 (pass-397):** regression \`SimulateBulk_returns_bad_request_when_all_run_ids_are_whitespace\` (\`Simulate.cs\` ~122-127).
- [x] (valid-no-repro) \`PolicyPacksController.Assign\` — ghost tenant preflight — **cheap-disproof 2026-12-02 seed hunt #944 (pass-397):** regression \`Assign_returns_not_found_when_tenant_missing\`.
- [x] (valid-no-repro) \`PolicyPacksController.ArchiveAssignment\` — sealed-manifest before archive — **cheap-disproof 2026-12-02 seed hunt #944 (pass-397):** \`EnsurePolicyPackMutationSealedManifestAllowedAsync\` before facade (dry **#381** class).
- [x] (valid-no-repro) \`PolicyPacksController.ListVersions\` — zero route pack id — **cheap-disproof 2026-12-02 seed hunt #944 (pass-397):** regression \`ListVersions_returns_bad_request_when_route_id_empty\`.
- [x] (invalid) \`PolicyPacksController.Publish\` — trimmed version forward — **cheap-disproof 2026-12-02 seed hunt #944 (pass-397):** proven seed hit; regression \`Publish_forwards_trimmed_version_to_facade\`.

`;

const reseed = `- [ ] (candidate) \`PolicyPacksController.DuplicatePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — locus: \`Crud.cs\` \`BadRequestWhenRouteIdEmpty\`; input: zero guid (monitor pass-944; parity with \`ListVersions_returns_bad_request_when_route_id_empty\`; no dedicated DuplicatePack regression).
- [ ] (candidate) \`PolicyPacksController.DeletePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — locus: soft-delete DELETE; input: zero guid (monitor pass-944; same guard as duplicate).
- [ ] (candidate) \`PolicyPacksController.ArchiveAssignment\` — HTTP 400 when route \`assignmentId\` is \`Guid.Empty\` — locus: \`Assignment.cs\` ~87; input: zero guid (monitor pass-944; parity with pack route guards).
- [ ] (candidate) \`PolicyPacksController.Simulate\` — optional \`ProposedPolicyPackId\` out-of-scope pack rejected before dry-run — locus: \`Simulate.cs\` forwards id to facade; input: foreign-workspace pack id in OpenAPI simulate body (monitor pass-944).
- [ ] (candidate) \`PolicyPacksController.SimulateBulk\` — padded duplicate run ids deduped before sealed-manifest preflight — locus: normalization loop ~129-151; input: same run id with distinct padding (monitor pass-944; bulk dedupe regressions).

`;

const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + closedBlock + text.slice(insertAt);

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing after diary");
text = text.slice(0, ftIdx) + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

text = text.replace(
  /(\n- \*\*id:\*\* api-policy-packs[\s\S]*?- \*\*hunts:\*\* )0(\n)/,
  "$11$2",
);
text = text.replace(
  /(\n- \*\*id:\*\* api-policy-packs[\s\S]*?- \*\*last-hunt:\*\* )never(\n)/,
  "$12026-12-02$2",
);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "seed-only",
    zoneId: "api-policy-packs",
    note: "seed-only #944 pass-944 reseed; 104/104 PolicyPacksController",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
