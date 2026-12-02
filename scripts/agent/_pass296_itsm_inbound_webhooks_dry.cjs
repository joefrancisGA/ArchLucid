const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #296): no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Cheap-disproof closed five pass-295 \`(candidate)\` monitors — **valid-no-repro** missing correlation acks vendor without audit by contract (\`Jira_when_no_correlation_row_inbound_is_acknowledged_without_audit_or_finding_update\` / ServiceNow twin); **valid-no-repro** unmapped Jira status is fail-closed with warning log plus rejected audit (\`Jira_unknown_status_logs_warning_emits_audit_and_does_not_update_finding\`); **valid-no-repro** explicit delivery ids are case-sensitive replay keys while synthetic ids normalize (\`Resolve_explicit_delivery_id_is_authoritative_over_synthetic_fallback\`; \`BuildCacheKey\` lowercases only cache path); **valid-no-repro** shared-secret/HMAC gate runs before JSON parse by design (\`ProcessAsync_returns_validation_failed_when_body_is_not_json_after_secret_verified\` vs \`ProcessAsync_returns_unauthorized_when_vendor_token_is_empty_string\`); **valid-no-repro** catch path releases replay lease after claimed HR update throws (\`Jira_releases_replay_claim_when_human_review_update_throws_after_claim\`). Reseeded five pass-296 \`(candidate)\` monitors below. Scoped **79/79** Application + **11/11** Persistence \`FullyQualifiedName~ItsmInboundWebhook\` (\`RunAnalyzers=false\`). \`itsm-inbound-webhooks\` low-yield streak **2→3/3** — parks on next automatic pick unless hinted. Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — missing correlation returns \`Accepted=true\` with null audit (silent vendor ack) — locus: ~136–143; input: unknown external key; reachability: first-time ticket without correlation row (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline\` — unmapped vendor status returns \`Accepted=false\` with rejected audit vs warning-only path — locus: ~103–119; input: unknown Jira status label; reachability: misconfigured status map (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhooksController.ResolveDeliveryId\` — ArchLucid delivery header trim only; mixed-case duplicate delivery ids — locus: \`.Trim()\`; input: \`Delivery-A\` vs \`delivery-a\` when header used (monitor pass-295 / \`BuildCacheKey\` lowercases synthetic path only).
- [ ] (candidate) \`ItsmInboundWebhookFacade.TryVerifyWebhookSecurity\` — shared-secret mismatch returns 401 before JSON parse so malformed body not logged — locus: order ~54–70; input: bad token + invalid JSON; reachability: probe traffic (monitor pass-295).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — \`ReleaseReplayAsync\` on disposition failure after partial HR update — locus: catch path; input: sync throws post-claim; reachability: TB-968 lease recovery (monitor pass-295 / dry **#54** themes).
`;

const closedBlock = `- [x] (valid-no-repro) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — missing correlation returns \`Accepted=true\` with null audit (silent vendor ack) — **cheap-disproof 2026-12-02 thorough hunt #296 (pass-295):** intentional vendor ack; regressions named in diary.
- [x] (valid-no-repro) \`ItsmInboundWebhookProcessPipeline\` — unmapped vendor status returns \`Accepted=false\` with rejected audit vs warning-only path — **cheap-disproof 2026-12-02 thorough hunt #296 (pass-295):** warning plus rejected audit; regression named in diary.
- [x] (valid-no-repro) \`ItsmInboundWebhooksController.ResolveDeliveryId\` — ArchLucid delivery header trim only; mixed-case duplicate delivery ids — **cheap-disproof 2026-12-02 thorough hunt #296 (pass-295):** explicit delivery id authoritative; diary.
- [x] (valid-no-repro) \`ItsmInboundWebhookFacade.TryVerifyWebhookSecurity\` — shared-secret mismatch returns 401 before JSON parse so malformed body not logged — **cheap-disproof 2026-12-02 thorough hunt #296 (pass-295):** auth-before-parse ordering; diary.
- [x] (valid-no-repro) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — \`ReleaseReplayAsync\` on disposition failure after partial HR update — **cheap-disproof 2026-12-02 thorough hunt #296 (pass-295):** catch releases replay; regression named in diary.
`;

const reseed = `- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — blank mapped human review returns \`Accepted=false\` with null audit — locus: ~122–124; input: whitespace-only configured HumanReview status; reachability: poisoned tenant map (monitor pass-296).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline\` — alternate Jira status field resolves when primary label unmapped — locus: ~92–100; input: statusCategory name only; reachability: partial Jira payloads (monitor pass-296).
- [ ] (candidate) \`ItsmInboundWebhookReplayEventId.BuildSynthetic\` — status tokens with leading zeros collide with canonical whole numbers — locus: NormalizeStatusToken; input: \`06\` vs \`6\`; reachability: synthetic replay dedupe (monitor pass-296).
- [ ] (candidate) \`ItsmInboundWebhookFacade.ProcessAsync\` — accepted pipeline result with rejected durable audit still maps to HTTP 200 — locus: ~93–106 vs success branch; input: finding-not-found ack; reachability: vendor HTTP semantics (monitor pass-296).
- [ ] (candidate) \`MemoryCacheItsmInboundWebhookReplayGuard.TryClaimAsync\` — duplicate synthetic replay while first claim still live returns duplicate-ignored accepted webhook — locus: TryClaim overlap; input: two concurrent synthetic keys; reachability: TB-968 (monitor pass-296).
`;

const zoneMarker = "## Zone: itsm-inbound-webhooks\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #295):", zidx);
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
  zoneId: "itsm-inbound-webhooks",
  note: "dry #296 pass-295 closed; 79+11 ItsmInboundWebhook; streak 3/3 park next",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);

const seedOut = "C:/archlucid/archlucid/scripts/agent/_pass296_itsm_inbound_webhooks_dry.cjs";
fs.writeFileSync(seedOut, fs.readFileSync(process.argv[1], "utf8"));
console.log("ok");
