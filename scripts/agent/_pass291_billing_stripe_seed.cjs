const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed-only dry #291): no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.; \`persistence-billing-stripe\` low-yield streak **1→2/3** after this record). Cheap-disproof closed five pass-290 \`(candidate)\` monitors — **valid-no-repro** padded persisted Stripe ids trim before guard/charge (\`TryAutoRefillAsync_passes_trimmed_stripe_identifiers_to_charge_when_persisted_values_have_padding\`; dry **#20** / dry **#19**); **valid-no-repro** UTC month cap bucket rollover (\`GetWalletAsync_returns_zero_auto_refill_count_after_utc_month_rollover_when_prior_month_at_cap\`, \`TryAutoRefillAsync_allows_refill_after_utc_month_rollover_when_prior_month_at_cap\`; dry **#20**); **valid-no-repro** concurrent PUT without \`ExpectedRowVersion\` optional OCC (dry **#7** diary); **invalid** empty-string Stripe id repository bind internal-only — consume stage normalizes (dry **#12**); **invalid** retried charge Stripe idempotency key reuse — fresh PaymentIntent per attempt (dry **#12**). Reseeded five pass-291 \`(candidate)\` monitors below. Scoped **7/7** \`StripeWalletPaymentIdentifierGuardTests\` + **56/56** \`LlmTenantWalletServiceTests\` (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const zoneMarker = "## Zone: persistence-billing-stripe\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + text.slice(zidx + zoneMarker.length);

const openBlock = `- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — padded persisted Stripe ids trimmed before guard — locus: normalize; input: padded customer/PM (\`TryAutoRefillAsync_passes_trimmed_stripe_identifiers_to_charge_when_persisted_values_have_padding\`; monitor pass-290 / dry **#19**).
- [ ] (candidate) \`LlmTenantWalletRefillStage.CanAutoRefill\` — UTC month rollover resets auto-refill count — locus: cap bucket; input: prior month at cap (\`GetWalletAsync_returns_zero_auto_refill_count_after_utc_month_rollover_when_prior_month_at_cap\`; monitor pass-290).
- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — concurrent PUT without \`ExpectedRowVersion\` — locus: optional OCC; input: parallel enable/disable (monitor pass-290 / dry **#7**).
- [ ] (candidate) \`SqlLlmTenantWalletRepository.UpdateSettingsAsync\` — empty-string Stripe id bind — locus: internal bind; input: empty persisted id (monitor pass-290 / dry **#12**).
- [ ] (candidate) \`StripeWalletGateway.ChargeRefillAsync\` — retried charge idempotency key reuse — locus: PaymentIntent; input: failed retry (monitor pass-290 / dry **#12**).
`;

const closedBlock = `- [x] (valid-no-repro) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — padded persisted Stripe ids — **cheap-disproof 2026-12-02 seed hunt #291 (pass-290):** trim regression; dry **#20**.
- [x] (valid-no-repro) \`LlmTenantWalletRefillStage.CanAutoRefill\` — UTC month rollover — **cheap-disproof 2026-12-02 seed hunt #291 (pass-290):** rollover regressions; dry **#20**.
- [x] (valid-no-repro) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — concurrent PUT without OCC — **cheap-disproof 2026-12-02 seed hunt #291 (pass-290):** optional OCC; dry **#7**.
- [x] (invalid) \`SqlLlmTenantWalletRepository.UpdateSettingsAsync\` — empty-string Stripe id bind — **cheap-disproof 2026-12-02 seed hunt #291 (pass-290):** consume-stage normalize; dry **#12**.
- [x] (invalid) \`StripeWalletGateway.ChargeRefillAsync\` — idempotency key reuse — **cheap-disproof 2026-12-02 seed hunt #291 (pass-290):** fresh PaymentIntent; dry **#12**.

`;

const reseed = `- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — explicit enable PUT with \`MonthlyCapUsd=0\` rejected before persist — locus: enable pre-check; input: enable + zero cap in same PUT (\`UpdateWalletAsync_rejects_enabling_auto_replenish_when_explicit_monthly_cap_is_zero_in_same_put\`; monitor pass-291 / dry **#20** / dry **#17**).
- [ ] (candidate) \`StripeWalletPaymentIdentifierGuard.AllowsWalletUpdateAsync\` — whitespace payment method id treated as omitted partial PUT — locus: \`NormalizeOptionalStripeId\`; input: whitespace PM id (\`UpdateWalletAsync_treats_whitespace_payment_method_id_like_omitted_for_partial_put\`; monitor pass-291 / dry **#11**).
- [ ] (candidate) \`LlmTenantWalletRefillStage.TryAutoRefillAsync\` — webhook-settled credits omit monthly auto-refill counter increment — locus: webhook credit path; input: small webhook top-up (\`TryAutoRefillAsync_succeeds_after_small_webhook_topup_without_counting_toward_monthly_cap\`; monitor pass-291 / hit **2026-10-06**).
- [ ] (candidate) \`WalletController.PutAsync\` — disable auto-replenish with omitted cap preserves persisted \`MonthlyCapUsd\` — locus: partial PUT / COALESCE; input: disable-only PUT (\`UpdateWalletAsync_preserves_stripe_identifiers_when_disabling_auto_replenish_without_stripe_fields\`; monitor pass-291).
- [ ] (candidate) \`LlmTenantWalletConsumeStage.UpdateWalletAsync\` — enable with payment method uses linked customer not stale persisted customer — locus: resolver merge before guard; input: enable + PM only (\`UpdateWalletAsync_enabling_with_payment_method_uses_linked_customer_instead_of_stale_persisted_customer\`; monitor pass-291 / dry **#10**).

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
  note: "seed-only dry #291; pass-290 monitors; guard 7/7 wallet 56/56",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
