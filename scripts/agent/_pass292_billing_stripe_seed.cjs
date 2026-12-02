const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed-only dry #292): no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.; \`persistence-billing-stripe\` low-yield streak **2→3/3 parks zone** after this record). Cheap-disproof closed five pass-291 \`(candidate)\` monitors — **valid-no-repro** explicit enable + zero cap in same PUT (\`UpdateWalletAsync_rejects_enabling_auto_replenish_when_explicit_monthly_cap_is_zero_in_same_put\`; dry **#20** / dry **#17**); **valid-no-repro** whitespace payment method partial PUT (\`UpdateWalletAsync_treats_whitespace_payment_method_id_like_omitted_for_partial_put\`; dry **#11**); **valid-no-repro** webhook credits skip auto-refill counter (\`TryAutoRefillAsync_succeeds_after_small_webhook_topup_without_counting_toward_monthly_cap\`; hit **2026-10-06**); **valid-no-repro** disable-only PUT preserves cap (\`UpdateWalletAsync_preserves_stripe_identifiers_when_disabling_auto_replenish_without_stripe_fields\`); **valid-no-repro** enable + PM merges linked customer (\`UpdateWalletAsync_enabling_with_payment_method_uses_linked_customer_instead_of_stale_persisted_customer\`; dry **#10**). Reseeded five pass-292 \`(candidate)\` monitors below. Scoped **7/7** \`StripeWalletPaymentIdentifierGuardTests\` + **13/13** named \`LlmTenantWalletServiceTests\` regressions (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const zoneMarker = "## Zone: persistence-billing-stripe\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + text.slice(zidx + zoneMarker.length);

const openBlock = `- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — explicit enable PUT with \`MonthlyCapUsd=0\` rejected before persist — locus: enable pre-check; input: enable + zero cap in same PUT (\`UpdateWalletAsync_rejects_enabling_auto_replenish_when_explicit_monthly_cap_is_zero_in_same_put\`; monitor pass-291 / dry **#20** / dry **#17**).
- [ ] (candidate) \`StripeWalletPaymentIdentifierGuard.AllowsWalletUpdateAsync\` — whitespace payment method id treated as omitted partial PUT — locus: \`NormalizeOptionalStripeId\`; input: whitespace PM id (\`UpdateWalletAsync_treats_whitespace_payment_method_id_like_omitted_for_partial_put\`; monitor pass-291 / dry **#11**).
- [ ] (candidate) \`LlmTenantWalletRefillStage.TryAutoRefillAsync\` — webhook-settled credits omit monthly auto-refill counter increment — locus: webhook credit path; input: small webhook top-up (\`TryAutoRefillAsync_succeeds_after_small_webhook_topup_without_counting_toward_monthly_cap\`; monitor pass-291 / hit **2026-10-06**).
- [ ] (candidate) \`WalletController.PutAsync\` — disable auto-replenish with omitted cap preserves persisted \`MonthlyCapUsd\` — locus: partial PUT / COALESCE; input: disable-only PUT (\`UpdateWalletAsync_preserves_stripe_identifiers_when_disabling_auto_replenish_without_stripe_fields\`; monitor pass-291).
- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — enable with payment method uses linked customer not stale persisted customer — locus: resolver merge before guard; input: enable + PM only (\`UpdateWalletAsync_enabling_with_payment_method_uses_linked_customer_instead_of_stale_persisted_customer\`; monitor pass-291 / dry **#10**).
`;

const closedBlock = `- [x] (valid-no-repro) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — zero cap enable — **cheap-disproof 2026-12-02 seed hunt #292 (pass-291):** regression named above.
- [x] (valid-no-repro) \`StripeWalletPaymentIdentifierGuard.AllowsWalletUpdateAsync\` — whitespace PM id — **cheap-disproof 2026-12-02 seed hunt #292 (pass-291):** regression named above.
- [x] (valid-no-repro) \`LlmTenantWalletRefillStage.TryAutoRefillAsync\` — webhook top-up counter — **cheap-disproof 2026-12-02 seed hunt #292 (pass-291):** regression named above.
- [x] (valid-no-repro) \`WalletController.PutAsync\` — disable preserves cap — **cheap-disproof 2026-12-02 seed hunt #292 (pass-291):** regression named above.
- [x] (valid-no-repro) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — linked customer merge — **cheap-disproof 2026-12-02 seed hunt #292 (pass-291):** regression named above.

`;

const reseed = `- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — padded persisted Stripe ids trimmed before guard — locus: normalize; input: padded customer/PM (\`TryAutoRefillAsync_passes_trimmed_stripe_identifiers_to_charge_when_persisted_values_have_padding\`; monitor pass-292 / dry **#19**).
- [ ] (candidate) \`LlmTenantWalletRefillStage.CanAutoRefill\` — UTC month rollover resets auto-refill count — locus: cap bucket; input: prior month at cap (\`GetWalletAsync_returns_zero_auto_refill_count_after_utc_month_rollover_when_prior_month_at_cap\`; monitor pass-292).
- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — concurrent PUT without \`ExpectedRowVersion\` — locus: optional OCC; input: parallel enable/disable (monitor pass-292 / dry **#7**).
- [ ] (candidate) \`SqlLlmTenantWalletRepository.UpdateSettingsAsync\` — empty-string Stripe id bind — locus: internal bind; input: empty persisted id (monitor pass-292 / dry **#12**).
- [ ] (candidate) \`StripeWalletGateway.ChargeRefillAsync\` — retried charge idempotency key reuse — locus: PaymentIntent; input: failed retry (monitor pass-292 / dry **#12**).

`;

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing");
text = text.slice(0, ftIdx) + closedBlock + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 2,
  outcome: "seed-only",
  zoneId: "persistence-billing-stripe",
  note: "seed-only dry #292; pass-291 monitors; parks zone 3x seed-only; guard 7/7 wallet 13/13",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
