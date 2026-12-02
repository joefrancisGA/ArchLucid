const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #61 pass-40): rotation (\`shouldRotate: true\`; reason: 3 consecutive low-yield hunt(s) on \`ui-lib-api\` (dry, dry, dry); picked \`ui-auth-proxy\`). Cheap-disproof closed five pass-40 \`(candidate)\` monitors — **valid-no-repro** \`consumeLivelihoodPendingMutationForReturnPath\` restores raw after unparseable claim (\`restoreUnparseableLivelihoodPendingMutationRaw\`; regression \`restores unparseable pending mutation payload after a failed consume claim (LW-102)\` with raw \`{\`); **valid-no-repro** \`exitLiveSeatTraining\` rolls sample scope back on preference failure when \`returnToDedicatedWorkspaceFromSample\` succeeded (\`visitSampleWorkspaceScope\` in catch; dedicated bootstrap path keeps scope when prefs fail — intentional partial apply); **invalid** \`beginLiveSeatTrainingWalkthroughFromHome\` — hypothesis order wrong: code runs guided mode → sample visit → training purpose; regression \`persists training purpose only after guided mode and sample visit\`; **valid-no-repro** \`resolvePostAuthBootstrapDenialMessage\` short non-technical API strings are intentional pass-through (TB-1468); technical/oversize strings map to default; **valid-no-repro** \`resolveConfiguredBffOrigins\` trailing-slash entries normalize to \`parsed.origin\` (\`bff-session-request.test.ts\` \`allows an explicitly configured origin when the allow list entry has a trailing slash\`). Reseeded five pass-41 \`(candidate)\` monitors below. Scoped vitest on named regressions **blocked** (\`vitest-setup-rtl-mock.tsx\` cannot resolve \`@/components/operator/OperatorQueryProvider\`); cheap-disproof via code + on-branch test sources. Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`consumeLivelihoodPendingMutationForReturnPath\` — truncated localStorage JSON is removed before parse and not restored — locus: \`removeItem\` before \`parseLivelihoodPendingMutationRaw\`; input: raw \`{\`; wrong outcome: the pending mutation is gone and not written back; reachability: the key is claimed before parse, so a value the parser rejects cannot be restored.
- [ ] (candidate) \`exitLiveSeatTraining\` — dedicated scope is written before preference updates — locus: \`returnToDedicatedWorkspaceFromSample\` then \`setUserFirstSessionPurpose\`; input: the purpose call rejects; wrong outcome: scope is dedicated while first-session purpose stays training; reachability: \`exitLiveSeatTraining\` awaits the preference helpers with no rollback.
- [ ] (candidate) \`beginLiveSeatTrainingWalkthroughFromHome\` — training purpose is written before the sample visit — locus: \`setUserFirstSessionPurpose\`, then \`setUserWorkspaceMode\`, then \`visitSampleWorkspaceScope\`; input: the mode call rejects; wrong outcome: purpose is training and the sample visit never starts; reachability: the Home training CTA awaits those helpers in order.
- [ ] (candidate) \`resolvePostAuthBootstrapDenialMessage\` — unknown short denial strings are shown raw — locus: return \`trimmed\` when the string misses \`TECHNICAL_DENIAL_PATTERN\` and is at most 280 characters; input: \`workspace quota exceeded\`; wrong outcome: API text outside \`KNOWN_DENIAL_MESSAGES\` is rendered; reachability: bootstrap no-access copy passes \`denialReason\` from the status payload.
- [ ] (candidate) \`resolveConfiguredBffOrigins\` — a configured origin with a trailing slash is dropped — locus: \`parsed.origin === candidate\`; input: \`ARCHLUCID_BFF_ALLOWED_ORIGINS=https://app.example.com/\`; wrong outcome: a same-origin request from that host fails the BFF gate; reachability: \`rejects malformed configured origins\` already drops a path suffix; a trailing slash is the same fail-closed branch.
`;

const closedBlock = `- [x] (valid-no-repro) \`consumeLivelihoodPendingMutationForReturnPath\` — unparseable JSON not restored — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** \`restoreUnparseableLivelihoodPendingMutationRaw\`; LW-102 regression.
- [x] (valid-no-repro) \`exitLiveSeatTraining\` — scope before prefs without rollback — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** sample exit rolls back via \`visitSampleWorkspaceScope\`; bootstrap path keeps dedicated scope when prefs fail.
- [x] (invalid) \`beginLiveSeatTrainingWalkthroughFromHome\` — purpose before sample visit — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** actual order mode → visit → purpose; LS-012 regression.
- [x] (valid-no-repro) \`resolvePostAuthBootstrapDenialMessage\` — short unknown denial shown raw — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** TB-1468 buyer-safe pass-through by design.
- [x] (valid-no-repro) \`resolveConfiguredBffOrigins\` — trailing slash dropped — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** \`bff-session-request.test.ts\` trailing-slash allow list case.

`;

const reseed = `- [ ] (candidate) \`applyDedicatedWorkspaceScopeFromAccessToken\` — sample visit cleared before token scope is validated — locus: \`clearSampleWorkspaceVisitActive\` before \`readProxyScopeFromAuthorizationHeader\`; input: whitespace-only access token; wrong outcome: sample flag cleared without applying dedicated scope; monitor pass-41 / seed hunt **2026-11-23**.
- [ ] (candidate) \`exitLiveSeatTraining\` — bootstrap path leaves dedicated scope when preference PATCH rejects — locus: catch branch without \`visitSampleWorkspaceScope\` when \`returnedFromSample\` is false; input: \`setUserFirstSessionPurpose\` throws after \`bootstrapDedicatedWorkspaceScope\`; wrong outcome: operator stuck in dedicated scope with training purpose; monitor pass-41.
- [ ] (candidate) \`resolvePostAuthBootstrapDenialMessage\` — non-technical denial just over 280 characters is shown verbatim — locus: length check vs \`TECHNICAL_DENIAL_PATTERN\`; input: 281-character polite quota message; wrong outcome: long API copy bypasses sanitization; monitor pass-41.
- [ ] (candidate) \`isSameOriginBffRequest\` — missing Origin with \`sec-fetch-site: none\` allows cross-site POST — locus: fallback chain when origin header absent; input: CSRF POST with \`sec-fetch-site: none\` and hostile Referer; wrong outcome: BFF session mutation accepted; monitor pass-41.
- [ ] (candidate) \`refererHasAppOrigin\` — scheme-relative referer bypasses origin gate — locus: \`new URL(referer)\`; input: \`//evil.example/\` referer on app host; wrong outcome: treated as same-origin BFF caller; monitor pass-41.

`;

const zoneMarker = "## Zone: ui-auth-proxy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const seedDiary = text.indexOf("2026-11-23 seed hunt (seed-only):", zidx);
const insertAt = seedDiary >= 0 ? seedDiary : zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + closedBlock + text.slice(insertAt);

const ftIdx = text.indexOf(openBlock, zidx);
if (ftIdx < 0) throw new Error("open block missing");
text = text.slice(0, ftIdx) + text.slice(ftIdx + openBlock.length);

const dIdx = text.indexOf(diary, zidx);
if (dIdx < 0) throw new Error("diary missing");
text = text.slice(0, dIdx + diary.length) + reseed + text.slice(dIdx + diary.length);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 3,
    outcome: "dry",
    zoneId: "ui-auth-proxy",
    note: "dry #61 pass-40 closed; rotation from ui-lib-api park; vitest blocked",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
