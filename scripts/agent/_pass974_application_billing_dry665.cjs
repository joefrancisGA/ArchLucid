const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-billing-logic\n\n";
const zidx = text.indexOf(zoneMarker);
const guard = "2026-12-02 thorough hunt (dry #665): no rotation (`shouldRotate: false`";
if (text.indexOf(guard, zidx, 8000) >= 0) { console.log("already patched"); process.exit(0); }
const diary = `${guard}; \`application-billing-logic\` low-yield streak **2/3** before record). Cheap-disproof closed five pass-**664** \`(candidate)\` monitors (all **valid-no-repro**; dry **#663** seed already cited regressions) — whitespace-only checkout URLs (\`IsNullOrWhiteSpace\` + \`validation_failed\`); zero \`ChangeQuantity\` seats (\`Ga_enabled_missing_quantity_defers_without_ledger_mutation\`); reporting \`days\` clamp \`Math.Clamp(days, 1, 90)\`; webhook probe audit on transport failure; portal errors without \`RecordBillingCheckout\` (\`CreatePortalSessionAsync_rejects_incomplete_provider_result\`). Reseeded five pass-**665** monitor rows below (recycled pass-**663** themes). Scoped **47/47** billing filter (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #664):", zidx);
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const start = text.indexOf("- [ ] (candidate) `BillingCheckoutFacade.CreateCheckoutSessionAsync` — whitespace-only checkout URLs", zidx);
const end = text.indexOf("2026-12-02 seed hunt (seed-only dry #663):", start);
const closed = `- [x] (valid-no-repro) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — whitespace-only checkout URLs — **cheap-disproof 2026-12-02 thorough hunt dry #665:** pass-**664** queue; dry **#663** seed.
- [x] (valid-no-repro) \`MarketplaceChangeQuantityWebhookMutationHandler.HandleAsync\` — zero seat quantity — **cheap-disproof 2026-12-02 thorough hunt dry #665:** pass-**664** queue; \`Ga_enabled_missing_quantity_defers_without_ledger_mutation\`.
- [x] (valid-no-repro) \`TenantLlmCostReportingService.BuildDashboardAsync\` — \`days\` clamped to 1–90 — **cheap-disproof 2026-12-02 thorough hunt dry #665:** pass-**664** queue; intentional clamp.
- [x] (valid-no-repro) \`BillingCheckoutFacade.TestMarketplaceWebhookAsync\` — probe audit on failure — **cheap-disproof 2026-12-02 thorough hunt dry #665:** pass-**664** queue; probe audit by design.
- [x] (valid-no-repro) \`BillingCheckoutFacade.CreatePortalSessionAsync\` — portal errors without \`RecordBillingCheckout\` — **cheap-disproof 2026-12-02 thorough hunt dry #665:** pass-**664** queue; checkout metrics checkout-scoped.

`;
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — \`Pending\` subscription blocks retry — locus: \`BlocksNewCheckout\`; input: abandoned \`Pending\` vs active conflict (monitor pass-**665** / dry **#664**).
- [ ] (candidate) \`TenantCostEstimateService.TryGetEstimateAsync\` — blank \`Billing:UnitRates\` currency without USD fallback — locus: currency guard; input: blank configured currency (monitor pass-**665** / dry **#664**).
- [ ] (candidate) \`AdminFleetLlmCogsService.BuildDashboardAsync\` — dual warn paths — locus: warn thresholds; input: pressure between warn and hard-cap (monitor pass-**665** / dry **#664**).
- [ ] (candidate) \`MarketplaceChangePlanWebhookMutationHandler.HandleAsync\` — missing \`planId\` defers without mutation — locus: planId guard; input: GA ChangePlan without \`planId\` (monitor pass-**665** / dry **#664**).
- [ ] (candidate) \`BillingCheckoutFacade.GetSubscriptionStatusAsync\` — \`Pending\` checkout omits \`TierCode\` — locus: status query; input: \`Pending\` ledger row (monitor pass-**665** / dry **#664**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*id:\*\* application-billing-logic\n- \*\*status:\*\* open\n- \*\*impact:\*\* high[\s\S]*?- \*\*hunts:\*\* 2\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 285\n- \*\*last-hunt:\*\* 2026-12-02/,
  (block) =>
    block
      .replace("- **hunts:** 2", "- **hunts:** 3")
      .replace("- **consecutive-dry-hunts:** 285", "- **consecutive-dry-hunts:** 286"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
fs.appendFileSync(jsonl, (useCrlf ? "\r\n" : "\n") + JSON.stringify({
  at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "application-billing-logic",
  note: "thorough dry #665 application-billing-logic",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + (useCrlf ? "\r\n" : "\n"));
console.log("ok");
