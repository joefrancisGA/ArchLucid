const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed-only dry #294): no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Zone had **no open \`(candidate)\` rows** after dry **#65** (consecutive dry hunts **13**). Reseeded five pass-294 \`(candidate)\` monitors from \`ItsmInboundWebhookFacade\`, \`ItsmInboundWebhookProcessPipeline\`, \`ItsmInboundJsonElementReader\`, and \`MemoryCacheItsmInboundWebhookReplayGuard\` source review — no hunt-ready promotion in this pass. Scoped **79/79** Application + **11/11** Persistence \`FullyQualifiedName~ItsmInboundWebhook\` (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const reseed = `- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline.TryProcessUpdateAsync\` — \`inboundPayloadUtf8ByteCount\` above \`MaxInboundWebhookPayloadUtf8Bytes\` returns payload-too-large audit after controller already bounded-read body — locus: early guard ~63–68; input: declared count +1 over max; reachability: miscounted byte tally vs stream (monitor pass-294).
- [ ] (candidate) \`ItsmInboundWebhookFacade.ResolveInboundSecretAsync\` — \`RequireTenantScopedCredentials\` blocks deployment-wide inbound secret on unscoped routes — locus: outbound options gate ~130–134; input: global Jira/ServiceNow secret with scoped-credentials flag; reachability: legacy unscoped webhook URLs (monitor pass-294 / \`ItsmTenantConnectorCredentialResolverTests\`).
- [ ] (candidate) \`ItsmInboundWebhookProcessPipeline\` — sealed-manifest \`ConflictException\` returns accepted webhook with \`sealed_manifest_unverified\` audit (HTTP 200) rather than 4xx — locus: catch ~208–219; input: corrupt golden manifest; monitor pass-294 / \`Jira_when_sealed_manifest_unverified_does_not_mutate_human_review_or_claim_replay\`.
- [ ] (candidate) \`ItsmInboundJsonElementReader.NormalizeStatusText\` — scientific-notation status (\`1e2\`) canonicalizes to \`100\` and collides with literal \`100\` synthetic replay keys — locus: double parse path; input: vendor float status token; reachability: TB-968 synthetic id (monitor pass-294).
- [ ] (candidate) \`MemoryCacheItsmInboundWebhookReplayGuard.RememberAsync\` — \`AddOrUpdate\` replaces in-flight claim token so eviction callback may detach a newer claim — locus: ~88–89 vs post-eviction \`RemoveClaimIfCurrent\`; input: Remember after TryClaim; reachability: duplicate-delivery recovery (monitor pass-294).

`;

const zoneMarker = "## Zone: itsm-inbound-webhooks\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + reseed + text.slice(zidx + zoneMarker.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "seed-only",
    zoneId: "itsm-inbound-webhooks",
    note: "seed-only dry #294; reseed pass-294; 79+11 ItsmInboundWebhook tests",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
