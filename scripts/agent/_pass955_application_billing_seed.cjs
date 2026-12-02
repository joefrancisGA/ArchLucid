const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-billing-logic\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only dry #663): no rotation (\`shouldRotate: false\`; \`api-request-null-collection-elements\` low-yield streak **2/3** — picker \`seedHunt\` on \`application-billing-logic\` with five open pass-**662** monitors). Cheap-disproof closed five recycled \`(candidate)\` rows — **valid-no-repro** whitespace-only checkout URLs (\`IsNullOrWhiteSpace\` on \`ReturnUrl\`/\`CancelUrl\` + \`validation_failed\` metric ~28–34); **valid-no-repro** zero \`ChangeQuantity\` seats (\`MarketplaceQuantityReader\` rejects \`< 1\`; \`Ga_enabled_missing_quantity_defers_without_ledger_mutation\`); **valid-no-repro** reporting \`days\` clamp \`Math.Clamp(days, 1, 90)\`; **valid-no-repro** marketplace webhook probe audit on transport failure (\`TestMarketplaceWebhookAsync\` logs \`OutboundWebhookDryRunProbeExecuted\` with transport outcome); **valid-no-repro** portal \`ProviderError\` without \`RecordBillingCheckout\` (checkout metrics checkout-scoped; \`CreatePortalSessionAsync_rejects_incomplete_provider_result\`). Reseeded five pass-**663** \`(candidate)\` monitors below. Scoped Marketplace/BillingCheckout/TenantLlmCostReporting filter (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-10-30 thorough hunt (dry #662):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — whitespace-only checkout URLs — locus: URL guard; input: whitespace \`ReturnUrl\`/\`CancelUrl\` (reachability: checkout session creation).
- [ ] (candidate) \`MarketplaceChangeQuantityWebhookMutationHandler.HandleAsync\` — zero seat quantity — locus: quantity guard; input: GA ChangeQuantity with quantity 0 (reachability: Azure marketplace GA payloads).
- [ ] (candidate) \`TenantLlmCostReportingService.BuildDashboardAsync\` — \`days\` clamped to 1–90 — locus: window clamp; input: \`days\` outside 1–90 (reachability: tenant LLM cost dashboard).
- [ ] (candidate) \`BillingCheckoutFacade.TestMarketplaceWebhookAsync\` — probe audit on failure — locus: dry-run probe audit; input: transport failure during marketplace webhook probe (reachability: admin billing diagnostics).
- [ ] (candidate) \`BillingCheckoutFacade.CreatePortalSessionAsync\` — portal errors without \`RecordBillingCheckout\` — locus: metrics scope; input: portal \`ProviderError\` path (reachability: billing portal handoff).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — whitespace-only checkout URLs — **cheap-disproof 2026-12-02 seed hunt dry #663:** duplicate of dry #661/#662; URL guard + \`validation_failed\`.
- [x] (valid-no-repro) \`MarketplaceChangeQuantityWebhookMutationHandler.HandleAsync\` — zero seat quantity — **cheap-disproof 2026-12-02 seed hunt dry #663:** \`TryReadQuantity\` rejects \`< 1\`.
- [x] (valid-no-repro) \`TenantLlmCostReportingService.BuildDashboardAsync\` — \`days\` clamped to 1–90 — **cheap-disproof 2026-12-02 seed hunt dry #663:** intentional \`Math.Clamp(days, 1, 90)\`.
- [x] (valid-no-repro) \`BillingCheckoutFacade.TestMarketplaceWebhookAsync\` — probe audit on failure — **cheap-disproof 2026-12-02 seed hunt dry #663:** probe audit records transport outcome.
- [x] (valid-no-repro) \`BillingCheckoutFacade.CreatePortalSessionAsync\` — portal errors without \`RecordBillingCheckout\` — **cheap-disproof 2026-12-02 seed hunt dry #663:** portal path omits checkout metrics by design.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — \`Pending\` subscription blocks retry — locus: \`BlocksNewCheckout\`; input: active subscription conflict vs abandoned \`Pending\` (monitor pass-**663**; reachability: checkout session creation).
- [ ] (candidate) \`TenantCostEstimateService.TryGetEstimateAsync\` — blank \`Billing:UnitRates\` currency without USD fallback — locus: currency guard; input: blank configured currency (monitor pass-**663**; reachability: marketing estimate).
- [ ] (candidate) \`AdminFleetLlmCogsService.BuildDashboardAsync\` — dual warn paths — locus: warn thresholds; input: pressure between warn and hard-cap utilization (monitor pass-**663**; reachability: fleet LLM COGS admin).
- [ ] (candidate) \`MarketplaceChangePlanWebhookMutationHandler.HandleAsync\` — missing \`planId\` defers without mutation — locus: planId guard; input: GA ChangePlan without \`planId\` (monitor pass-**663**; reachability: Azure marketplace GA).
- [ ] (candidate) \`BillingCheckoutFacade.GetSubscriptionStatusAsync\` — \`Pending\` checkout omits \`TierCode\` — locus: \`HasSubscriptionForStatusQuery\`; input: \`Pending\` ledger row (monitor pass-**663**; reachability: subscription status UI).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /(- \*\*id:\*\* application-billing-logic[\s\S]*?- \*\*hunts:\*\*) 0(\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\*) 0(\n- \*\*last-hunt:\*\*) never/,
  "$1 1$2284$3 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 2,
    outcome: "seed-only",
    zoneId: "application-billing-logic",
    note: "seed-only dry #663; recycled billing monitors closed",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
const out = "C:/archlucid/archlucid/scripts/agent/_pass955_application_billing_seed.cjs";
fs.copyFileSync(process.argv[1], out);
console.log("ok");
