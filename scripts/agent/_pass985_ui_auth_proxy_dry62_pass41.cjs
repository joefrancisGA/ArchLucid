const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-auth-proxy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry #62 pass-41):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 20000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log low-yield streak on \`ui-lib-api\` is **1× dry**, not **3×**.). Picker \`ui-auth-proxy\` after \`ui-lib-api\` parked at **3/3**. Cheap-disproof closed five pass-41 \`(candidate)\` monitors — **valid-no-repro** \`applyDedicatedWorkspaceScopeFromAccessToken\` clears sample before parse by design on post-auth complete (\`PostAuthBootstrapClient\` passes session token only; invalid JWT returns \`false\` without applying scope; LS-005 regression); **valid-no-repro** \`exitLiveSeatTraining\` bootstrap path keeps dedicated scope when prefs fail (\`returnedFromSample\` rollback only; dry **#61** parity; LS-014 tests); **valid-no-repro** \`resolvePostAuthBootstrapDenialMessage\` truncates oversize copy (\`trimmed.length > 280\` → default; TB-1468); **valid-no-repro** \`isSameOriginBffRequest\` rejects \`sec-fetch-site: none\` without same-origin Referer (\`bff-session-request.test.ts\` empty-headers case); **valid-no-repro** \`refererHasAppOrigin\` uses \`new URL(referer)\` origin equality (lookalike prefix rejected; scheme-relative throws → false). Reseeded five pass-42 \`(candidate)\` monitors below. Scoped vitest named regressions **blocked** locally (\`vitest-setup-rtl-mock.tsx\` → \`@/components/ui/tooltip\`); cheap-disproof via code + on-branch test sources. Private beta: n/a.\n\n`;
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `applyDedicatedWorkspaceScopeFromAccessToken`";
const endNeedle = "- [x] (valid-no-repro) `consumeLivelihoodPendingMutationForReturnPath`";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`applyDedicatedWorkspaceScopeFromAccessToken\` — sample visit cleared before token scope validated — **cheap-disproof 2026-12-03 thorough hunt #62 (pass-41):** intentional sample exit on bootstrap attempt; LS-005.
- [x] (valid-no-repro) \`exitLiveSeatTraining\` — bootstrap path leaves dedicated scope when preference PATCH rejects — **cheap-disproof 2026-12-03 thorough hunt #62 (pass-41):** intentional partial apply when not from sample; LS-014.
- [x] (valid-no-repro) \`resolvePostAuthBootstrapDenialMessage\` — non-technical denial just over 280 characters — **cheap-disproof 2026-12-03 thorough hunt #62 (pass-41):** length gate line 26; TB-1468.
- [x] (valid-no-repro) \`isSameOriginBffRequest\` — missing Origin with \`sec-fetch-site: none\` — **cheap-disproof 2026-12-03 thorough hunt #62 (pass-41):** fails closed without qualifying Referer.
- [x] (valid-no-repro) \`refererHasAppOrigin\` — scheme-relative referer bypass — **cheap-disproof 2026-12-03 thorough hunt #62 (pass-41):** \`new URL(referer)\` strict origin match; lookalike tests.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`applyDedicatedWorkspaceScopeFromAccessToken\` — sample JWT scope record may be treated as dedicated when claims omit project id — locus: \`isSampleWorkspaceScope\`; input: token missing \`project_id\`; wrong outcome: dedicated apply on sample-shaped record; reachability: invite accept (pass-42 reseed).
- [ ] (candidate) \`exitLiveSeatTraining\` — \`setUserWorkspaceMode\` failure after partial pref writes — locus: preference PATCH ordering; input: second PATCH throws; wrong outcome: live purpose without working mode; reachability: Training exit (pass-42 reseed).
- [ ] (candidate) \`resolvePostAuthBootstrapDenialMessage\` — known denial set bypass via padded whitespace — locus: \`KNOWN_DENIAL_MESSAGES\` exact match; input: known message with outer spaces; wrong outcome: technical sanitizer skips; reachability: bootstrap denial UI (pass-42 reseed).
- [ ] (candidate) \`resolveConfiguredBffOrigins\` — comma-only env leaves localhost bypass enabled unintentionally — locus: \`ARCHLUCID_BFF_ALLOWED_ORIGINS\` parse; input: empty tokens between commas; wrong outcome: dev origin list shrinks; reachability: BFF session route (pass-42 reseed).
- [ ] (candidate) \`isSameOriginBffRequest\` — configured allow-list entry with path suffix may widen CSRF window — locus: \`parseConfiguredBffAllowedOrigin\`; input: \`https://app.example/admin\` in env; wrong outcome: null parse vs accidental allow; reachability: multi-origin BFF (pass-42 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** ui-auth-proxy\n- **status:** open\n- **impact:** high\n- **aliases:** UI auth; API proxy; edge proxy\n- **paths:** archlucid-ui/src/lib/auth/; archlucid-ui/src/app/api/proxy/; archlucid-ui/src/proxy.ts\n- **test-filter:** lib/auth|proxy-route|proxy.ts\n- **hunts:** 17\n- **bugs-found:** 12\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-11-23\n- **last-bug:** 2026-11-23";
const metaNew = "- **id:** ui-auth-proxy\n- **status:** open\n- **impact:** high\n- **aliases:** UI auth; API proxy; edge proxy\n- **paths:** archlucid-ui/src/lib/auth/; archlucid-ui/src/app/api/proxy/; archlucid-ui/src/proxy.ts\n- **test-filter:** lib/auth|proxy-route|proxy.ts\n- **hunts:** 18\n- **bugs-found:** 12\n- **consecutive-dry-hunts:** 1\n- **last-hunt:** 2026-12-03\n- **last-bug:** 2026-11-23";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-auth-proxy", note: "dry #62 pass-41 ui-auth-proxy", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
