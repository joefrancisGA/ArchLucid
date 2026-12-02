const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed→hit #293): **Zone rotation** — \`shouldRotate: true\`; avoided \`persistence-billing-stripe\` (3× seed-only parked). Failing repro on pass-248 monitor seeds — comma-folded \`Authorization\` with black star (\`U+2605\`) or shadowed white star (\`U+2730\`) after \`Bearer\` misclassified glued segment and tripped mix guard; extended \`BearerGluedGeometricShapeLookalikes\` with \`U+2605\` and \`U+2730\`; regressions \`HandleAuthenticateAsync_succeeds_when_u2605_black_star_only_bearer_segment_precedes_valid_comma_folded_credential\` and \`HandleAuthenticateAsync_succeeds_when_u2730_shadowed_white_star_only_bearer_segment_precedes_valid_comma_folded_credential\`. Cheap-disproof closed three remaining pass-248 \`(candidate)\` monitors — **invalid** garbage \`auth_time\` with fresh \`iat\` does not fall back when auth_time claims exist (\`HasRecentAuthentication_returns_false_when_every_auth_time_claim_is_unparseable_even_with_fresh_iat\`); **invalid** braceless 32-hex auth-version accepted by \`Guid.TryParse\` (hypothesis inverted); **valid-no-repro** duplicate configured role sources deduped via \`HasClaim\` (\`Apply_does_not_duplicate_role_surface_claims_when_inbound_source_emits_identical_role_twice\`). Reseeded five pass-294 \`(candidate)\` monitors below. Scoped **84/84** focused SAML/JWT/SCIM auth filter (\`RunAnalyzers=false\`). Private beta: SCIM Bearer provisioning succeeds when a gateway comma-folds credentials and the first segment is a U+2605 or U+2730 placeholder before a valid token.

`;

const zoneMarker = "## Zone: saml-jwt-bearer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + text.slice(zidx + zoneMarker.length);

const openBlock = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — black star (\`U+2605\`) glued after \`Bearer\` — locus: star symbols; reachability: proxy comma-fold monitor (seed **#248**).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — shadowed white star (\`U+2730\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (seed **#248**).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — garbage \`auth_time\` with fresh \`iat\` falls back to \`iat\` — locus: precedence; input: unparseable auth_time plus fresh iat (monitor seed **#248**).
- [ ] (candidate) \`PlatformUserAuthVersionValidator\` — braceless Guid auth-version rejected — locus: \`Guid.TryParse\`; input: 32-hex without dashes (monitor seed **#248** / seed **#137**).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — two configured role sources with same role value deduped once — locus: \`HasClaim\` guard; input: duplicate sources (monitor seed **#248**).
`;

const closedBlock = `- [x] (proven) \`ScimBearerAuthenticationHandler\` — black star (\`U+2605\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #293 (pass-248):** regressions above.
- [x] (proven) \`ScimBearerAuthenticationHandler\` — shadowed white star (\`U+2730\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #293 (pass-248):** regressions above.
- [x] (invalid) \`RecentAuthenticationEvaluator\` — garbage \`auth_time\` with fresh \`iat\` falls back to \`iat\` — **cheap-disproof 2026-12-02 seed hunt #293 (pass-248):** fail-closed when auth_time claims present; regression named above.
- [x] (invalid) \`PlatformUserAuthVersionValidator\` — braceless Guid auth-version rejected — **cheap-disproof 2026-12-02 seed hunt #293 (pass-248):** \`Guid.TryParse\` accepts 32-hex; hypothesis inverted.
- [x] (valid-no-repro) \`ArchLucidSamlInboundClaimsNormalizer\` — two configured role sources with same role value deduped once — **cheap-disproof 2026-12-02 seed hunt #293 (pass-248):** \`HasClaim\` dedupe; regression per source.

`;

const reseed = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — heavy eight pointed star (\`U+2734\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-294).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — stress outlined white star (\`U+2749\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-294).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — parseable later \`auth_time\` wins among garbage earlier values — locus: max instant; input: garbage then fresh auth_time (monitor pass-294).
- [ ] (candidate) \`PlatformUserAuthVersionValidator\` — braceful auth-version with wrong case rejected — locus: \`Guid.TryParse\`; input: uppercase hex with dashes (monitor pass-294).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — two configured role sources with same role value deduped once — locus: cross-source \`HasClaim\`; input: duplicate role on two inbound claim types (monitor pass-294).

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
  outcome: "hit",
  zoneId: "saml-jwt-bearer",
  note: "seed→hit #293 U+2605 U+2730; rotation avoided billing-stripe; pass-248 closed; 84/84 scoped",
  paths: [
    "ArchLucid.Api/Auth/Scim/ScimBearerAuthenticationHandler.cs",
    "ArchLucid.Api.Tests/Scim/ScimBearerAuthenticationHandlerTests.cs",
    "docs/library/AL_BUG_HUNT_LEDGER_2.md",
    "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
  ],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
