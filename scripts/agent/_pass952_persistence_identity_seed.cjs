const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: persistence-identity\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only #952): no rotation (\`shouldRotate: false\`; \`api-policy-packs\` low-yield streak **2/3** — picker \`seedHunt\` on \`persistence-identity\` with pass-944 monitors). Cheap-disproof closed five pass-944 \`(candidate)\` monitors — **valid-no-repro** disabled identity \`GetByIdAsync\` vs active \`FindByExternalKeyAsync\` split (\`DisableAsync_and_ReEnableAsync_toggle_active_lookup\`); **valid-no-repro** \`GetLatestRequestUtcByEmailAsync\` excludes expired challenges (\`GetLatestRequestUtc_ignores_expired_active_challenges\` / \`GetLatestRequestUtcByEmailAsync_returns_max_created_utc_among_active_unexpired_challenges\`); **valid-no-repro** trial-abuse \`CountDomainClaimsSinceAsync\` uses inclusive \`sinceUtc\` (\`Domain_count_excludes_claims_before_since_boundary\`); **valid-no-repro** sign-in domain cache eviction on soft-remove (\`TenantSignInEmailDomain_FindByNormalizedDomainAsync_returns_null_after_soft_remove_update\`); **valid-no-repro** idempotent grant revoke (\`RevokeAsync_second_call_returns_false_when_grant_already_revoked\`). Reseeded five pass-945 \`(candidate)\` monitors below. Scoped **54/60** \`FullyQualifiedName~ArchLucid.Persistence.Tests.Identity\` (**6** SQL skipped). Private beta: n/a.

`;
const anchor = text.indexOf("2026-12-02 thorough hunt (dry #297):", zidx);
if (anchor < 0) throw new Error("anchor missing");
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`InMemoryAuthenticationIdentityRepository.DisableAsync\` — disabled identity still visible via \`GetByIdAsync\` but omitted from external-key active lookup — locus: \`IsActive\` filter; input: post-disable webhook path (monitor pass-944).
- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.GetLatestRequestUtcByEmailAsync\` — ignores expired unused challenges when picking cooldown anchor — locus: active filter + max \`CreatedUtc\`; input: expired row newer than active (monitor pass-944).
- [ ] (candidate) \`InMemorySelfServiceTrialAbuseRepository.RecordAttemptAsync\` — attempts before caller \`sinceUtc\` excluded from domain count — locus: \`ClaimedUtc >= sinceUtc\`; input: boundary timestamp (monitor pass-944).
- [ ] (candidate) \`CachingTenantSignInEmailDomainRepository.FindByNormalizedDomainAsync\` — soft-removed domain evicts normalized cache entry — locus: cache invalidation; input: tenant remove then sign-in (monitor pass-944).
- [ ] (candidate) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.RevokeAsync\` — second revoke returns false without mutating \`RevokedUtc\` — locus: idempotent revoke; input: double revoke (monitor pass-944 / coverage test).
`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`InMemoryAuthenticationIdentityRepository.DisableAsync\` — disabled identity still visible via \`GetByIdAsync\` but omitted from external-key active lookup — **cheap-disproof 2026-12-02 seed hunt #952 (pass-944):** \`DisableAsync_and_ReEnableAsync_toggle_active_lookup\`.
- [x] (valid-no-repro) \`InMemoryEmailOtpChallengeRepository.GetLatestRequestUtcByEmailAsync\` — ignores expired unused challenges when picking cooldown anchor — **cheap-disproof 2026-12-02 seed hunt #952 (pass-944):** regressions named in diary.
- [x] (valid-no-repro) \`InMemorySelfServiceTrialAbuseRepository.RecordAttemptAsync\` — attempts before caller \`sinceUtc\` excluded from domain count — **cheap-disproof 2026-12-02 seed hunt #952 (pass-944):** \`Domain_count_excludes_claims_before_since_boundary\`.
- [x] (valid-no-repro) \`CachingTenantSignInEmailDomainRepository.FindByNormalizedDomainAsync\` — soft-removed domain evicts normalized cache entry — **cheap-disproof 2026-12-02 seed hunt #952 (pass-944):** \`TenantSignInEmailDomain_FindByNormalizedDomainAsync_returns_null_after_soft_remove_update\`.
- [x] (valid-no-repro) \`InMemoryPlatformTenantAuthRecoveryGrantRepository.RevokeAsync\` — second revoke returns false without mutating \`RevokedUtc\` — **cheap-disproof 2026-12-02 seed hunt #952 (pass-944):** \`RevokeAsync_second_call_returns_false_when_grant_already_revoked\`.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`InMemoryEmailOtpChallengeRepository.TryCompleteAsync\` — second verify on completed challenge returns \`AlreadyCompleted\` without incrementing failures — locus: status guard; input: duplicate code submit (monitor pass-945).
- [ ] (candidate) \`InMemoryAuthenticationIdentityRepository.ReEnableAsync\` — re-enable reclaims external-key slot after disable — locus: \`_activeExternalKeys\`; input: disable then re-enable same subject (monitor pass-945).
- [ ] (candidate) \`InMemoryAuthenticationIdentityLinkProposalRepository.TryUpdateStatusAsync\` — cancel on terminal \`Confirmed\` is no-op — locus: terminal guard; input: cancel after confirm (monitor pass-945).
- [ ] (candidate) \`InMemoryTenantSignInEmailDomainRepository.FindByNormalizedDomainAsync\` — \`RemovedUtc\` set hides row from lookup — locus: \`RemovedUtc is null\`; input: soft-removed domain (monitor pass-945).
- [ ] (candidate) \`InMemoryPlatformUserRepository.GetByNormalizedEmailAsync\` — missing platform user returns null not empty shell — locus: lookup; input: unknown email (monitor pass-945).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "persistence-identity", note: "seed-only #952 pass-944 closed; 54/60 Persistence.Tests.Identity", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass952_persistence_identity_seed.cjs");
console.log("ok");
