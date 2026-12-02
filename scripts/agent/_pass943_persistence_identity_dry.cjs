const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #943): no rotation (\`shouldRotate: false\`; \`itsm-inbound-webhooks\` low-yield streak **2/3** — picker chose \`persistence-identity\`). Cheap-disproof closed five pass-942 \`(candidate)\` monitors — **valid-no-repro** terminal \`Confirmed\` rejects \`Cancelled\` (\`Insert_get_confirm_cancel_and_missing_update_noop\`; dry **#941** / hit **#323**); **valid-no-repro** bulk delete vs verify serialized (\`_completionLock\` / resend; dry **#941** / dry **#934**); **valid-no-repro** trial-abuse window uses caller \`sinceUtc\` (\`Domain_count_excludes_claims_before_since_boundary\`; dry **#941**); **valid-no-repro** SQL lockout \`CASE\` preserves longer \`LockoutEnd\` (\`RecordAccessFailedAsync_parallel_increments_preserve_all_attempts\`; dry **#938**; 2 SQL integration skipped); **invalid** overlapping recovery grants \`GrantedUtc\` tie (hunt **#930** class; dry **#941**). Reseeded five pass-943 \`(candidate)\` monitors below. Scoped **48/48** + **2 skipped** identity filter (\`RunAnalyzers=false\`). Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — terminal \`Confirmed\` proposal rejects later \`Cancelled\` — locus: status transition guard; input: cancel after confirm (monitor dry **#942** / dry **#941** / hit **#323**).
- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.DeleteActiveChallengesForEmailAsync\` — hard delete vs concurrent \`TryCompleteAsync\` on same id — locus: \`_completionLock\` / resend path; input: parallel delete and verify (monitor dry **#942** / dry **#941** / dry **#934**).
- [ ] (candidate) \`InMemorySelfServiceTrialAbuseRepository.RecordAttemptAsync\` — rolling window boundary uses caller \`sinceUtc\` not wall clock — locus: \`CountDomainClaimsSinceAsync\`; input: boundary timestamp (monitor dry **#942** / dry **#941**).
- [ ] (candidate) \`SqlTrialIdentityUserRepository.RecordAccessFailedAsync\` — SQL lockout \`CASE\` vs in-memory parallel increments — locus: preserve longer \`LockoutEnd\`; input: parallel failures (monitor dry **#942** / dry **#941** / dry **#938**).
- [ ] (candidate) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.GetActiveByTenantAndDomainAsync\` — newest \`GrantedUtc\` when multiple non-revoked grants overlap — locus: grant selection; input: overlapping grants (monitor dry **#942** / dry **#941** / hunt **#930**).
`;

const closedBlock = `- [x] (valid-no-repro) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — Confirmed rejects Cancelled — **cheap-disproof 2026-12-02 thorough hunt #943 (pass-942):** \`Insert_get_confirm_cancel_and_missing_update_noop\`.
- [x] (valid-no-repro) \`InMemoryEmailOtpChallengeRepository.DeleteActiveChallengesForEmailAsync\` — delete vs concurrent complete — **cheap-disproof 2026-12-02 thorough hunt #943 (pass-942):** dry **#941** / **#934** class.
- [x] (valid-no-repro) \`InMemorySelfServiceTrialAbuseRepository.RecordAttemptAsync\` — caller \`sinceUtc\` window — **cheap-disproof 2026-12-02 thorough hunt #943 (pass-942):** \`Domain_count_excludes_claims_before_since_boundary\`.
- [x] (valid-no-repro) \`SqlTrialIdentityUserRepository.RecordAccessFailedAsync\` — SQL lockout CASE — **cheap-disproof 2026-12-02 thorough hunt #943 (pass-942):** dry **#938**; parallel SQL integration skipped.
- [x] (invalid) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.GetActiveByTenantAndDomainAsync\` — overlapping grants — **cheap-disproof 2026-12-02 thorough hunt #943 (pass-942):** hunt **#930** class; dry **#941**.

`;

const reseed = `- [ ] (candidate) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — \`Expired\` terminal status cannot return to \`PendingConfirmation\` — locus: transition guard; input: re-open after expiry (monitor pass-943 / \`TryUpdateStatusAsync_allows_pending_to_expired_transition\`).
- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.TryCompleteAsync\` — challenge row missing after \`DeleteActiveChallengesForEmailAsync\` returns \`NotFound\` not \`Completed\` — locus: delete path; input: resend then verify stale id (monitor pass-943).
- [ ] (candidate) \`InMemorySelfServiceTrialAbuseRepository.TryInsertEmailClaimAsync\` — duplicate normalized email is idempotent within window — locus: email claim store; input: repeat insert (monitor pass-943 / coverage tests).
- [ ] (candidate) \`InMemoryNoTrialIdentityUserRepository.RecordAccessFailedAsync\` — non-trial user lockout increments without SQL repository — locus: in-memory parallel path; input: parallel failures (monitor pass-943).
- [ ] (candidate) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.GetActiveByTenantAndDomainAsync\` — expired grant excluded at boundary \`ExpiresUtc\` — locus: active filter; input: now equals expiry (monitor pass-943 / \`Insert_active_lookup_revoke_and_notify_cover_branches\`).

`;

const zoneMarker = "## Zone: persistence-identity\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const insertAt = zidx + zoneMarker.length;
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
    zoneId: "persistence-identity",
    note: "dry #943 pass-942 closed; 48/48 identity tests",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
