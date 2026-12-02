const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-billing-logic\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 thorough hunt (dry #664): no rotation (`shouldRotate: false`";
if (text.indexOf(guard, zidx, 8000) >= 0) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard}; \`review-recurrence\` low-yield streak **1/3** before record). Cheap-disproof closed five pass-**663** \`(candidate)\` monitors (all **valid-no-repro** with cited regressions) — \`Pending\` checkout retry allowed (\`CreateCheckoutSessionAsync_allows_retry_when_prior_checkout_left_pending_subscription\`; dry **#662**); blank estimate currency rejected (\`TryGetEstimateAsync_rejects_blank_configured_currency\`); fleet dual warn paths (warn-threshold regressions); GA ChangePlan missing \`planId\` deferred (\`Ga_enabled_missing_planId_defers_without_ledger_mutation\`); pending status omits \`TierCode\` (\`GetSubscriptionStatusAsync_pending_checkout_reports_no_subscription\`). Reseeded five pass-**664** monitor rows below. Scoped **47/47** billing filter (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only dry #663):", zidx);
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const start = text.indexOf("- [ ] (candidate) `BillingCheckoutFacade.CreateCheckoutSessionAsync` — `Pending` subscription blocks retry", zidx);
const end = text.indexOf("2026-10-30 thorough hunt (dry #662):", start);
if (start < 0 || end < 0) throw new Error("block bounds: " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — \`Pending\` subscription blocks retry — **cheap-disproof 2026-12-02 thorough hunt dry #664:** pass-**663** queue; regression \`CreateCheckoutSessionAsync_allows_retry_when_prior_checkout_left_pending_subscription\` (dry **#662**).
- [x] (valid-no-repro) \`TenantCostEstimateService.TryGetEstimateAsync\` — blank \`Billing:UnitRates\` currency without USD fallback — **cheap-disproof 2026-12-02 thorough hunt dry #664:** pass-**663** queue; regression \`TryGetEstimateAsync_rejects_blank_configured_currency\`.
- [x] (valid-no-repro) \`AdminFleetLlmCogsService.BuildDashboardAsync\` — dual warn paths — **cheap-disproof 2026-12-02 thorough hunt dry #664:** pass-**663** queue; regressions \`BuildDashboardAsync_marks_warn_when_pressure_exceeds_included_warn_threshold_before_hard_cap_utilization\` and \`BuildDashboardAsync_marks_warn_when_pressure_exceeds_included_allowance_threshold\`.
- [x] (valid-no-repro) \`MarketplaceChangePlanWebhookMutationHandler.HandleAsync\` — missing \`planId\` defers without mutation — **cheap-disproof 2026-12-02 thorough hunt dry #664:** pass-**663** queue; regression \`Ga_enabled_missing_planId_defers_without_ledger_mutation\`.
- [x] (valid-no-repro) \`BillingCheckoutFacade.GetSubscriptionStatusAsync\` — \`Pending\` checkout omits \`TierCode\` — **cheap-disproof 2026-12-02 thorough hunt dry #664:** pass-**663** queue; regression \`GetSubscriptionStatusAsync_pending_checkout_reports_no_subscription\`.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`BillingCheckoutFacade.CreateCheckoutSessionAsync\` — whitespace-only checkout URLs — locus: \`ReturnUrl\`/\`CancelUrl\` guard; input: whitespace URLs (monitor pass-**664** / dry **#663**).
- [ ] (candidate) \`MarketplaceChangeQuantityWebhookMutationHandler.HandleAsync\` — zero seat quantity — locus: quantity reader; input: \`wholeNumber < 1\` (monitor pass-**664** / dry **#663**).
- [ ] (candidate) \`TenantLlmCostReportingService.BuildDashboardAsync\` — \`days\` clamped to 1–90 — locus: reporting window; input: out-of-range \`days\` (monitor pass-**664** / dry **#663**).
- [ ] (candidate) \`BillingCheckoutFacade.TestMarketplaceWebhookAsync\` — probe audit on failure — locus: transport failure; input: failing probe (monitor pass-**664** / dry **#663**).
- [ ] (candidate) \`BillingCheckoutFacade.CreatePortalSessionAsync\` — portal errors without \`RecordBillingCheckout\` — locus: checkout metrics scope; input: portal provider error (monitor pass-**664** / dry **#663**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*id:\*\* application-billing-logic\n- \*\*status:\*\* open\n- \*\*impact:\*\* high[\s\S]*?- \*\*hunts:\*\* 1\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 284\n- \*\*last-hunt:\*\* 2026-12-02/,
  (block) =>
    block
      .replace("- **hunts:** 1", "- **hunts:** 2")
      .replace("- **consecutive-dry-hunts:** 284", "- **consecutive-dry-hunts:** 285"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 2,
  outcome: "dry",
  zoneId: "application-billing-logic",
  note: "thorough dry #664 application-billing-logic",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
