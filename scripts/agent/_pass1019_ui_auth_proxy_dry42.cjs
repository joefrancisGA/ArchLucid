const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-auth-proxy\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry #63 pass-42):";
if (text.indexOf(guard, zidx) >= 0) { console.log("already patched"); process.exit(0); }
const diary =
  guard +
  " no rotation (`shouldRotate: false`; streak on `infra-evidence-diagrams` is **1× dry**, not **3×**.). Picker **`ui-auth-proxy`** (**5** open pass-#42 reseed monitors). Cheap-disproof closed all five — **invalid** `applyDedicatedWorkspaceScopeFromAccessToken` missing `project_id` (bootstrap `IssueSession` always supplies scope claims; `isSampleWorkspaceScope` blocks demo/dev sample shape; LS-005), **valid-no-repro** `exitLiveSeatTraining` partial preference PATCH (`catch` returns `false` and restores sample visit only when `returnedFromSample`; no pref rollback by design; LS-014), **valid-no-repro** `resolvePostAuthBootstrapDenialMessage` padded known denial (`trim()` before `KNOWN_DENIAL_MESSAGES.has`; TB-1468 test family), **valid-no-repro** `resolveConfiguredBffOrigins` comma-only env (`split`/`filter` drops empty tokens; malformed entries omitted — fails closed; pass-#40 trailing-slash test), **valid-no-repro** `isSameOriginBffRequest` path suffix allow-list (`parseConfiguredBffAllowedOrigin` rejects non-root pathname; `bff-session-request.test.ts` malformed configured origins). Scoped auth/proxy vitest **blocked** locally (vitest setup import); cheap-disproof via code + named regressions. Reseeded five pass-#43 monitors. Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (invalid) `applyDedicatedWorkspaceScopeFromAccessToken` — sample JWT when claims omit project id — **cheap-disproof 2026-12-03 thorough hunt #63 (pass-42):** no bootstrap reachability; `isSampleWorkspaceScope`.\n" +
  "- [x] (valid-no-repro) `exitLiveSeatTraining` — `setUserWorkspaceMode` failure after partial pref writes — **cheap-disproof 2026-12-03 thorough hunt #63 (pass-42):** sample rollback only; LS-014.\n" +
  "- [x] (valid-no-repro) `resolvePostAuthBootstrapDenialMessage` — known denial padded whitespace — **cheap-disproof 2026-12-03 thorough hunt #63 (pass-42):** trim before known set.\n" +
  "- [x] (valid-no-repro) `resolveConfiguredBffOrigins` — comma-only env localhost bypass — **cheap-disproof 2026-12-03 thorough hunt #63 (pass-42):** empty-token filter; fails closed.\n" +
  "- [x] (valid-no-repro) `isSameOriginBffRequest` — allow-list entry with path suffix — **cheap-disproof 2026-12-03 thorough hunt #63 (pass-42):** pathname gate returns null.\n\n";
const reseed =
  "- [ ] (candidate) `readProxyScopeFromAuthorizationHeader` — JWT with missing `project_id` may still materialize dedicated scope — locus: scope header parse; input: partial payload; wrong outcome: storage write before sample guard; reachability: token refresh (pass-43 reseed).\n" +
  "- [ ] (candidate) `exitLiveSeatTraining` — successful `setUserFirstSessionPurpose` without mode when career PATCH throws — locus: sequential PATCH; input: third call throws; wrong outcome: live purpose + default mode; reachability: Training exit (pass-43 reseed).\n" +
  "- [ ] (candidate) `resolvePostAuthBootstrapDenialMessage` — known denial with interior NBSP may miss set lookup — locus: known message exact match; input: NBSP inside known string; wrong outcome: technical sanitizer; reachability: bootstrap denial UI (pass-43 reseed).\n" +
  "- [ ] (candidate) `resolveConfiguredBffOrigins` — whitespace-only entries between commas may disable explicit allow list — locus: env parse; input: ` , , ` only; wrong outcome: cross-origin dev blocked not bypassed; reachability: BFF session route (pass-43 reseed).\n" +
  "- [ ] (candidate) `refererHasAppOrigin` — referer with port drift vs configured allow list — locus: referer fallback path; input: `:3001` vs `:3000`; wrong outcome: false negative on same-site fetch; reachability: multi-origin BFF (pass-43 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `applyDedicatedWorkspaceScopeFromAccessToken`", zidx);
const openEnd = text.indexOf("\n\n2026-12-02 thorough hunt (dry #61 pass-40):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open " + openStart);
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd + 2);
const metaOld =
  "- **id:** ui-auth-proxy\n- **status:** open\n- **impact:** high\n- **aliases:** UI auth; API proxy; edge proxy\n- **paths:** archlucid-ui/src/lib/auth/; archlucid-ui/src/app/api/proxy/; archlucid-ui/src/proxy.ts\n- **test-filter:** lib/auth|proxy-route|proxy.ts\n- **hunts:** 18\n- **bugs-found:** 12\n- **consecutive-dry-hunts:** 1\n- **last-hunt:** 2026-12-03\n- **last-bug:** 2026-11-23\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = metaOld
  .replace("- **hunts:** 18\n", "- **hunts:** 19\n")
  .replace("- **consecutive-dry-hunts:** 1\n", "- **consecutive-dry-hunts:** 2\n")
  .replace("- **code-changed-since:** yes", "- **code-changed-since:** no");
if (!text.includes(metaOld)) throw new Error("meta");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-auth-proxy", note: "ui-auth-proxy dry pass-42 vitest blocked", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
