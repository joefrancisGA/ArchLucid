const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #298): no rotation (\`shouldRotate: false\`; \`persistence-identity\` low-yield streak **1/3**). Cheap-disproof closed five pass-944 \`(candidate)\` monitors — **valid-no-repro** \`DuplicatePack\` / \`DeletePack\` / \`ArchiveAssignment\` route \`Guid.Empty\` → 400 via shared \`BadRequestWhenRouteIdEmpty\` (\`PolicyPacksHttpMapper.ValidateRouteId\`; parity \`ListVersions_returns_bad_request_when_route_id_empty\`, \`GetCatalogEntry_returns_bad_request_when_route_id_empty\`; no separate Duplicate/Delete tests required); **invalid** ad-hoc \`Simulate\` optional \`ProposedPolicyPackId\` out-of-scope rejection (\`proposedPolicyPackId\` is audit/label input in \`PolicyPackGovernanceDryRunService\`; tenant \`EnsureScopeAsync\` gates the route — \`Simulate_returns_not_found_when_tenant_missing\`; empty guid blocked by validator); **valid-no-repro** \`SimulateBulk\` padded duplicate run ids deduped before evaluation (\`EnumerateDistinctBulkSimulateRunIds\` + \`GovernanceRunIdNormalizer.AreEquivalent\`; \`SimulateBulk_accepts_run_id_with_interior_no_break_space\`). Reseeded five pass-945 \`(candidate)\` monitors below. Scoped **104/104** \`FullyQualifiedName~PolicyPacksController\` (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`PolicyPacksController.DuplicatePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — locus: \`Crud.cs\` \`BadRequestWhenRouteIdEmpty\`; input: zero guid (monitor pass-944; parity with \`ListVersions_returns_bad_request_when_route_id_empty\`; no dedicated DuplicatePack regression).
- [ ] (candidate) \`PolicyPacksController.DeletePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — locus: soft-delete DELETE; input: zero guid (monitor pass-944; same guard as duplicate).
- [ ] (candidate) \`PolicyPacksController.ArchiveAssignment\` — HTTP 400 when route \`assignmentId\` is \`Guid.Empty\` — locus: \`Assignment.cs\` ~87; input: zero guid (monitor pass-944; parity with pack route guards).
- [ ] (candidate) \`PolicyPacksController.Simulate\` — optional \`ProposedPolicyPackId\` out-of-scope pack rejected before dry-run — locus: \`Simulate.cs\` forwards id to facade; input: foreign-workspace pack id in OpenAPI simulate body (monitor pass-944).
- [ ] (candidate) \`PolicyPacksController.SimulateBulk\` — padded duplicate run ids deduped before sealed-manifest preflight — locus: normalization loop ~129-151; input: same run id with distinct padding (monitor pass-944; bulk dedupe regressions).
`;

const closedBlock = `- [x] (valid-no-repro) \`PolicyPacksController.DuplicatePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — **cheap-disproof 2026-12-02 thorough hunt #298 (pass-944):** shared route guard; diary regressions.
- [x] (valid-no-repro) \`PolicyPacksController.DeletePack\` — HTTP 400 when route \`policyPackId\` is \`Guid.Empty\` — **cheap-disproof 2026-12-02 thorough hunt #298 (pass-944):** shared route guard; diary regressions.
- [x] (valid-no-repro) \`PolicyPacksController.ArchiveAssignment\` — HTTP 400 when route \`assignmentId\` is \`Guid.Empty\` — **cheap-disproof 2026-12-02 thorough hunt #298 (pass-944):** shared route guard; diary regressions.
- [x] (invalid) \`PolicyPacksController.Simulate\` — optional \`ProposedPolicyPackId\` out-of-scope pack rejected before dry-run — **cheap-disproof 2026-12-02 thorough hunt #298 (pass-944):** audit label only; scope at tenant; diary.
- [x] (valid-no-repro) \`PolicyPacksController.SimulateBulk\` — padded duplicate run ids deduped before sealed-manifest preflight — **cheap-disproof 2026-12-02 thorough hunt #298 (pass-944):** facade \`EnumerateDistinctBulkSimulateRunIds\`; diary regressions.
`;

const reseed = `- [ ] (candidate) \`PolicyPacksController.CreatePack\` — blank name after trim rejected before facade insert — locus: validate mapper; input: whitespace-only \`Name\` (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.Publish\` — platform default pack blocked from tenant publish — locus: tenant/platform guard; input: platform pack id (monitor pass-945; dry **#376** themes).
- [ ] (candidate) \`PolicyPacksController.Assign\` — assignment version semver trim forwarded — locus: body normalization; input: padded version (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.Validate\` — non-object JSON root rejected before deserialize — locus: \`Validate\` ~212; input: JSON array body (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.GetEffectiveContent\` — stale output cache not used when workspace scope mismatches — locus: output cache key; input: cross-workspace read (monitor pass-945 / dry **#393** class).
`;

const zoneMarker = "## Zone: api-policy-packs\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only #944):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + closedBlock + text.slice(anchor);

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing");
text = text.slice(0, ftIdx) + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 2,
  outcome: "dry",
  zoneId: "api-policy-packs",
  note: "dry #298 pass-944 closed; 104/104 PolicyPacksController",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);

const seedOut = "C:/archlucid/archlucid/scripts/agent/_pass298_api_policy_packs_dry.cjs";
fs.copyFileSync(process.argv[1], seedOut);
console.log("ok");
