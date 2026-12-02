const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #295): no rotation (\`shouldRotate: false\`; \`itsm-inbound-webhooks\` low-yield streak **1→2/3** before park). Cheap-disproof closed five pass-294 \`(candidate)\` monitors — **valid-no-repro** pipeline byte-count over max fails closed with payload-rejected audit (\`Jira_payload_over_byte_limit_is_rejected_with_payload_rejected_audit\`; defense-in-depth when tally disagrees with bounded controller read); **valid-no-repro** \`RequireTenantScopedCredentials\` blocks deployment-wide inbound secrets on unscoped routes by design (\`ItsmTenantConnectorCredentialResolverTests\` / facade outbound gate); **invalid** sealed-manifest \`ConflictException\` surfaces HTTP 200 accepted webhook with \`sealed_manifest_unverified\` audit (vendor retry contract; \`Jira_when_sealed_manifest_unverified_does_not_mutate_human_review_or_claim_replay\`); **valid-no-repro** whole-number scientific status (\`1e2\` → \`100\`) intentional replay dedupe like \`6.0\`/\`06\` family (\`BuildSynthetic_normalizes_whole_number_float_string_status_tokens_for_replay_dedupe\` / \`NormalizeStatusText_canonicalizes_whole_number_float_strings\`); **valid-no-repro** \`RememberAsync\` \`AddOrUpdate\` plus eviction uses \`RemoveClaimIfCurrent\` token equality (\`Delayed_eviction_callback_does_not_remove_a_reclaimed_event\`; dry **#65**). Reseeded five pass-295 \`(candidate)\` monitors below. Scoped **79/79** Application + **11/11** Persistence \`FullyQualifiedName~ItsmInboundWebhook\` (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — \`inboundPayloadUtf8ByteCount\` above \`MaxInboundWebhookPayloadUtf8Bytes\` returns payload-too-large audit after controller already bounded-read body — locus: early guard ~63–68; input: declared count +1 over max; reachability: miscounted byte tally vs stream (monitor pass-294).
- [ ] (candidate) \`ItsmInboundWebhookFacade.ResolveInboundSecretAsync\` — \`RequireTenantScopedCredentials\` blocks deployment-wide inbound secret on unscoped routes — locus: outbound options gate ~130–134; input: global Jira/ServiceNow secret with scoped-credentials flag; reachability: legacy unscoped webhook URLs (monitor pass-294 / \`ItsmTenantConnectorCredentialResolverTests\`).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline\` — sealed-manifest \`ConflictException\` returns accepted webhook with \`sealed_manifest_unverified\` audit (HTTP 200) rather than 4xx — locus: catch ~208–219; input: corrupt golden manifest; monitor pass-294 / \`Jira_when_sealed_manifest_unverified_does_not_mutate_human_review_or_claim_replay\`.
- [ ] (candidate) \`ItsmInboundJsonElementReader.NormalizeStatusText\` — scientific-notation status (\`1e2\`) canonicalizes to \`100\` and collides with literal \`100\` synthetic replay keys — locus: double parse path; input: vendor float status token; reachability: TB-968 synthetic id (monitor pass-294).
- [ ] (candidate) \`MemoryCacheItsmInboundWebhookReplayGuard.RememberAsync\` — \`AddOrUpdate\` replaces in-flight claim token so eviction callback may detach a newer claim — locus: ~88–89 vs post-eviction \`RemoveClaimIfCurrent\`; input: Remember after TryClaim; reachability: duplicate-delivery recovery (monitor pass-294).
`;

const closedBlock = `- [x] (valid-no-repro) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — over-max byte tally — **cheap-disproof 2026-12-02 thorough hunt #295 (pass-294):** regression named in diary.
- [x] (valid-no-repro) \`ItsmInboundWebhookFacade.ResolveInboundSecretAsync\` — scoped-credentials gate — **cheap-disproof 2026-12-02 thorough hunt #295 (pass-294):** regression named in diary.
- [x] (invalid) \`ItsmInboundWebhookProcessPipeline\` — sealed-manifest HTTP 200 — **cheap-disproof 2026-12-02 thorough hunt #295 (pass-294):** regression named in diary.
- [x] (valid-no-repro) \`ItsmInboundJsonElementReader.NormalizeStatusText\` — \`1e2\` replay dedupe — **cheap-disproof 2026-12-02 thorough hunt #295 (pass-294):** regression named in diary.
- [x] (valid-no-repro) \`MemoryCacheItsmInboundWebhookReplayGuard.RememberAsync\` — eviction token race — **cheap-disproof 2026-12-02 thorough hunt #295 (pass-294):** regression named in diary.

`;

const reseed = `- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — missing correlation returns \`Accepted=true\` with null audit (silent vendor ack) — locus: ~136–143; input: unknown external key; reachability: first-time ticket without correlation row (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline\` — unmapped vendor status returns \`Accepted=false\` with rejected audit vs warning-only path — locus: ~103–119; input: unknown Jira status label; reachability: misconfigured status map (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhooksController.ResolveDeliveryId\` — ArchLucid delivery header trim only; mixed-case duplicate delivery ids — locus: \`.Trim()\`; input: \`Delivery-A\` vs \`delivery-a\` when header used (monitor pass-295 / \`BuildCacheKey\` lowercases synthetic path only).
- [ ] (candidate) \`ItsmInboundWebhookFacade.TryVerifyWebhookSecurity\` — shared-secret mismatch returns 401 before JSON parse so malformed body not logged — locus: order ~54–70; input: bad token + invalid JSON; reachability: probe traffic (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — \`ReleaseReplayAsync\` on disposition failure after partial HR update — locus: catch path; input: sync throws post-claim; reachability: TB-968 lease recovery (monitor pass-295 / dry **#54** themes).

`;

const zoneMarker = "## Zone: itsm-inbound-webhooks\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const diaryIdx = text.indexOf("2026-12-02 seed hunt (seed-only dry #294):", zidx);
const insertAt = diaryIdx >= 0 ? diaryIdx : zidx + zoneMarker.length;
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
    outcome: "dry",
    zoneId: "itsm-inbound-webhooks",
    note: "dry #295 pass-294 closed; 79+11 ItsmInboundWebhook; streak 2/3",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
