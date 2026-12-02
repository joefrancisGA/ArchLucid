const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #297): no rotation (\`shouldRotate: false\`; \`itsm-inbound-webhooks\` parked after **#296**; picker chose \`persistence-identity\`). Cheap-disproof closed five pass-943 \`(candidate)\` monitors — **valid-no-repro** terminal \`Expired\` cannot return to \`PendingConfirmation\` (\`TryUpdateStatusAsync\` pending-only guard; \`TryUpdateStatusAsync_allows_pending_to_expired_transition\` + \`Insert_get_confirm_cancel_and_missing_update_noop\`); **valid-no-repro** missing challenge row after resend/delete returns \`NotFound\` not \`Completed\` (\`TryComplete_covers_not_found_expired_invalid_lockout_and_success\`; dry **#934** resend class); **valid-no-repro** duplicate normalized email claim is idempotent (\`Email_claim_is_idempotent_and_domain_counts_respect_window\`); **invalid** \`InMemoryNoTrialIdentityUserRepository.RecordAccessFailedAsync\` increments lockout (stub no-op by design — SQL-only trial identity); **valid-no-repro** grant inactive when \`ExpiresUtc\` equals \`nowUtc\` (\`IsActive\` strict \`>\`; \`Insert_active_lookup_revoke_and_notify_cover_branches\` / SQL \`ExpiresUtc > @NowUtc\`). Reseeded five pass-944 \`(candidate)\` monitors below. Scoped **54/60** \`FullyQualifiedName~ArchLucid.Persistence.Tests.Identity\` (**6** SQL integration skipped). Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — \`Expired\` terminal status cannot return to \`PendingConfirmation\` — locus: transition guard; input: re-open after expiry (monitor pass-943 / \`TryUpdateStatusAsync_allows_pending_to_expired_transition\`).
- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.TryCompleteAsync\` — challenge row missing after \`DeleteActiveChallengesForEmailAsync\` returns \`NotFound\` not \`Completed\` — locus: delete path; input: resend then verify stale id (monitor pass-943).
- [ ] (candidate) \`InMemorySelfServiceTrialAbuseRepository.TryInsertEmailClaimAsync\` — duplicate normalized email is idempotent within window — locus: email claim store; input: repeat insert (monitor pass-943 / coverage tests).
- [ ] (candidate) \`InMemoryNoTrialIdentityUserRepository.RecordAccessFailedAsync\` — non-trial user lockout increments without SQL repository — locus: in-memory parallel path; input: parallel failures (monitor pass-943).
- [ ] (candidate) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.GetActiveByTenantAndDomainAsync\` — expired grant excluded at boundary \`ExpiresUtc\` — locus: active filter; input: now equals expiry (monitor pass-943 / \`Insert_active_lookup_revoke_and_notify_cover_branches\`).
`;

const closedBlock = `- [x] (valid-no-repro) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — \`Expired\` terminal status cannot return to \`PendingConfirmation\` — **cheap-disproof 2026-12-02 thorough hunt #297 (pass-943):** pending-only guard; regressions named in diary.
- [x] (valid-no-repro) \`InMemoryEmailOtpChallengeRepository.TryCompleteAsync\` — challenge row missing after delete returns \`NotFound\` — **cheap-disproof 2026-12-02 thorough hunt #297 (pass-943):** regression named in diary.
- [x] (valid-no-repro) \`InMemorySelfServiceTrialAbuseRepository.TryInsertEmailClaimAsync\` — duplicate normalized email idempotent — **cheap-disproof 2026-12-02 thorough hunt #297 (pass-943):** \`Email_claim_is_idempotent_and_domain_counts_respect_window\`.
- [x] (invalid) \`InMemoryNoTrialIdentityUserRepository.RecordAccessFailedAsync\` — non-trial lockout increments — **cheap-disproof 2026-12-02 thorough hunt #297 (pass-943):** in-memory stub; SQL path only.
- [x] (valid-no-repro) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.GetActiveByTenantAndDomainAsync\` — expired grant at \`ExpiresUtc\` boundary — **cheap-disproof 2026-12-02 thorough hunt #297 (pass-943):** \`IsActive\` strict inequality; diary regressions.
`;

const reseed = `- [ ] (candidate) \`InMemoryAuthenticationIdentityRepository.DisableAsync\` — disabled identity still visible via \`GetByIdAsync\` but omitted from external-key active lookup — locus: \`IsActive\` filter; input: post-disable webhook path (monitor pass-944).
- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.GetLatestRequestUtcByEmailAsync\` — ignores expired unused challenges when picking cooldown anchor — locus: active filter + max \`CreatedUtc\`; input: expired row newer than active (monitor pass-944).
- [ ] (candidate) \`InMemorySelfServiceTrialAbuseRepository.RecordAttemptAsync\` — attempts before caller \`sinceUtc\` excluded from domain count — locus: \`ClaimedUtc >= sinceUtc\`; input: boundary timestamp (monitor pass-944).
- [ ] (candidate) \`CachingTenantSignInEmailDomainRepository.FindByNormalizedDomainAsync\` — soft-removed domain evicts normalized cache entry — locus: cache invalidation; input: tenant remove then sign-in (monitor pass-944).
- [ ] (candidate) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.RevokeAsync\` — second revoke returns false without mutating \`RevokedUtc\` — locus: idempotent revoke; input: double revoke (monitor pass-944 / coverage test).
`;

const zoneMarker = "## Zone: persistence-identity\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry #943):", zidx);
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
  zoneId: "persistence-identity",
  note: "dry #297 pass-943 closed; 54/60 Persistence.Tests.Identity",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);

const seedOut = "C:/archlucid/archlucid/scripts/agent/_pass297_persistence_identity_dry.cjs";
fs.copyFileSync(process.argv[1], seedOut);
console.log("ok");
