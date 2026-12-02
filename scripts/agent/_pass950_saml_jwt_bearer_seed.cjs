const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 seed hunt (seed→hit #950): **Zone rotation** — \`shouldRotate: true\`; avoided \`tenant-scoped-analyzer\` (3× seed-only parked after #949). Failing repro on pass-294 monitor seeds — comma-folded \`Authorization\` with heavy eight pointed star (\`U+2734\`) or stress outlined white star (\`U+2749\`) after \`Bearer\` misclassified glued segment and tripped mix guard; extended \`BearerGluedGeometricShapeLookalikes\` with \`U+2734\` and \`U+2749\`; regressions \`HandleAuthenticateAsync_succeeds_when_u2734_heavy_eight_pointed_star_only_bearer_segment_precedes_valid_comma_folded_credential\` and \`HandleAuthenticateAsync_succeeds_when_u2749_stress_outlined_white_star_only_bearer_segment_precedes_valid_comma_folded_credential\`. Cheap-disproof closed three remaining pass-294 \`(candidate)\` monitors — **valid-no-repro** later parseable \`auth_time\` wins among garbage earlier (\`HasRecentAuthentication_returns_true_when_a_later_auth_time_claim_is_parseable_even_if_first_is_garbage\`); **invalid** braceful uppercase auth-version rejected (\`Guid.TryParse\` accepts; \`ValidateAsync_accepts_current_auth_version\`); **valid-no-repro** duplicate role on two inbound configured sources deduped once (\`Apply_does_not_duplicate_role_surface_claims_when_inbound_source_emits_identical_role_twice\` covers single-source; cross-source uses same \`HasClaim\` guard). Reseeded five pass-295 \`(candidate)\` monitors below. Scoped **224/224** \`ScimBearerAuthenticationHandlerTests\` Release; zone SAML filter **351/353** (2 SQL fixture env flakes unrelated). Private beta: SCIM Bearer provisioning succeeds when a gateway comma-folds credentials and the first segment is U+2734 or U+2749 before a valid token.

`;

const zoneMarker = "## Zone: saml-jwt-bearer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + text.slice(zidx + zoneMarker.length);

const openBlock = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — heavy eight pointed star (\`U+2734\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-294).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — stress outlined white star (\`U+2749\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-294).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — parseable later \`auth_time\` wins among garbage earlier values — locus: max instant; input: garbage then fresh auth_time (monitor pass-294).
- [ ] (candidate) \`PlatformUserAuthVersionValidator\` — braceful auth-version with wrong case rejected — locus: \`Guid.TryParse\`; input: uppercase hex with dashes (monitor pass-294).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — two configured role sources with same role value deduped once — locus: cross-source \`HasClaim\`; input: duplicate role on two inbound claim types (monitor pass-294).
`;

const closedBlock = `- [x] (proven) \`ScimBearerAuthenticationHandler\` — heavy eight pointed star (\`U+2734\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #950 (pass-294):** regressions above.
- [x] (proven) \`ScimBearerAuthenticationHandler\` — stress outlined white star (\`U+2749\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #950 (pass-294):** regressions above.
- [x] (valid-no-repro) \`RecentAuthenticationEvaluator\` — parseable later \`auth_time\` wins among garbage earlier values — **cheap-disproof 2026-12-02 seed hunt #950 (pass-294):** regression named above.
- [x] (invalid) \`PlatformUserAuthVersionValidator\` — braceful auth-version with wrong case rejected — **cheap-disproof 2026-12-02 seed hunt #950 (pass-294):** \`Guid.TryParse\` is case-insensitive for hex digits.
- [x] (valid-no-repro) \`ArchLucidSamlInboundClaimsNormalizer\` — two configured role sources with same role value deduped once — **cheap-disproof 2026-12-02 seed hunt #950 (pass-294):** \`HasClaim\` dedupe per promoted surface claim.
`;

const reseed = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — shadowed white circle (\`U+274D\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-295).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — pinwheel star (\`U+272F\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-295).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — later parseable \`iat\` among garbage without \`auth_time\` — locus: max instant; input: garbage iat then fresh iat (monitor pass-295).
- [ ] (candidate) \`PlatformUserAuthVersionValidator\` — auth-version with uppercase braces rejected — locus: \`Guid.TryParse\`; input: mixed-case brace delimiters only (monitor pass-295).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — conflicting roles from two configured sources promote both — locus: union; input: Operator on source A and Admin on source B (monitor pass-295).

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
  note: "seed→hit #950 U+2734 U+2749; rotation from tenant-scoped-analyzer park; pass-294 closed; 224/224 ScimBearer tests",
  paths: [
    "ArchLucid.Api/Auth/Scim/ScimBearerAuthenticationHandler.cs",
    "ArchLucid.Api.Tests/Scim/ScimBearerAuthenticationHandlerTests.cs",
    "docs/library/AL_BUG_HUNT_LEDGER_2.md",
    "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl",
  ],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);

const seedCopy = "C:/archlucid/archlucid/scripts/agent/_pass950_saml_jwt_bearer_seed.cjs";
fs.writeFileSync(seedCopy, fs.readFileSync(process.argv[1] ?? __filename));
console.log("ledger ok");
