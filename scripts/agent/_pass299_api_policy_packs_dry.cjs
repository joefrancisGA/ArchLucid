const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: api-policy-packs\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #299): no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.*). Cheap-disproof closed five pass-945 \`(candidate)\` monitors — **valid-no-repro** \`CreatePack\` whitespace-only \`Name\` (\`CreatePolicyPackRequestValidator\` \`BeRequiredTextAfterTrim\`; \`Validate_fails_when_name_is_whitespace_only\`); **valid-no-repro** \`Publish\` platform-default republish guard (\`Publish_returns_bad_request_when_platform_default_pack_cannot_be_republished\`; \`PolicyPacksAppServiceTests.PublishVersionAsync_WhenPackIsPlatformDefault_ThrowsBeforeManagement\`); **valid-no-repro** \`Assign\` padded semver trim (\`PolicyPackSemVerVersion.TryParse\` trims; \`Assign_forwards_normalized_version_to_facade\`); **valid-no-repro** \`Validate\` non-object JSON root (\`Validate\` ~212 \`JsonValueKind.Object\` gate returns \`Expected a JSON object\` before facade); **valid-no-repro** \`GetEffectiveContent\` cross-workspace stale cache (\`PolicyPacksControllerOutputCacheTests\` bans \`ImmutableShort\`; etag fingerprint includes tenant/workspace/project in \`Catalog.Read.Effective.cs\` — dry **#393** class). Reseeded five pass-946 \`(candidate)\` monitors below. Scoped **104/104** \`FullyQualifiedName~PolicyPacksController\` (\`RunAnalyzers=false\`). Private beta: n/a.

`;
const anchor = text.indexOf("2026-12-02 thorough hunt (dry #298):", zidx);
if (anchor < 0) throw new Error("anchor missing");
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`PolicyPacksController.CreatePack\` — blank name after trim rejected before facade insert — locus: validate mapper; input: whitespace-only \`Name\` (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.Publish\` — platform default pack blocked from tenant publish — locus: tenant/platform guard; input: platform pack id (monitor pass-945; dry **#376** themes).
- [ ] (candidate) \`PolicyPacksController.Assign\` — assignment version semver trim forwarded — locus: body normalization; input: padded version (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.Validate\` — non-object JSON root rejected before deserialize — locus: \`Validate\` ~212; input: JSON array body (monitor pass-945).
- [ ] (candidate) \`PolicyPacksController.GetEffectiveContent\` — stale output cache not used when workspace scope mismatches — locus: output cache key; input: cross-workspace read (monitor pass-945 / dry **#393** class).
`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`PolicyPacksController.CreatePack\` — blank name after trim rejected before facade insert — **cheap-disproof 2026-12-02 thorough hunt #299 (pass-945):** \`CreatePolicyPackRequestValidator\` + \`Validate_fails_when_name_is_whitespace_only\`.
- [x] (valid-no-repro) \`PolicyPacksController.Publish\` — platform default pack blocked from tenant publish — **cheap-disproof 2026-12-02 thorough hunt #299 (pass-945):** \`Publish_returns_bad_request_when_platform_default_pack_cannot_be_republished\`.
- [x] (valid-no-repro) \`PolicyPacksController.Assign\` — assignment version semver trim forwarded — **cheap-disproof 2026-12-02 thorough hunt #299 (pass-945):** \`PolicyPackSemVerVersion.Parse\` trims; \`Assign_forwards_normalized_version_to_facade\`.
- [x] (valid-no-repro) \`PolicyPacksController.Validate\` — non-object JSON root rejected before deserialize — **cheap-disproof 2026-12-02 thorough hunt #299 (pass-945):** controller \`JsonValueKind.Object\` gate ~212.
- [x] (valid-no-repro) \`PolicyPacksController.GetEffectiveContent\` — stale output cache not used when workspace scope mismatches — **cheap-disproof 2026-12-02 thorough hunt #299 (pass-945):** no \`OutputCache(ImmutableShort)\`; conditional etag fingerprint per scope.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`PolicyPacksController.DuplicatePack\` — sealed-manifest guard before tenant duplicate — locus: \`EnsurePolicyPackMutationSealedManifestAllowedAsync\`; input: duplicate while posture sealed (monitor pass-946).
- [ ] (candidate) \`PolicyPacksController.Simulate\` — trimmed \`RunId\` forwarded to facade — locus: \`Simulate.cs\` normalization; input: padded run id in simulate body (monitor pass-946).
- [ ] (candidate) \`PolicyPacksController.GetVersion\` — bad request when pack version route segment is non-semver — locus: version parse guard; input: padded invalid label (monitor pass-946).
- [ ] (candidate) \`PolicyPacksController.PromoteCatalogEntry\` — optional catalog version semver trim — locus: \`PolicyPacksHttpMapper.ValidatePromoteCatalogEntry\`; input: whitespace-padded optional version (monitor pass-946).
- [ ] (candidate) \`PolicyPacksController.SimulateBulk\` — per-run results preserve ordering after distinct normalization — locus: bulk simulate mapper; input: duplicate padded ids (monitor pass-946).

`;
const didx = text.indexOf(diary, zidx);
if (didx < 0) throw new Error("diary missing");
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "api-policy-packs", note: "dry #299 pass-945 closed; 104/104 PolicyPacksController", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass299_api_policy_packs_dry.cjs");
console.log("ok");
