const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: saml-jwt-bearer\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed→hit #951): no rotation (\`shouldRotate: false\`; \`api-policy-packs\` low-yield streak **1/3**). Failing repro on pass-295 SCIM monitors — pinwheel star (\`U+272F\`) and shadowed white circle (\`U+274D\`) glued after \`Bearer\` misclassified comma-fold placeholders; extended \`BearerGluedGeometricShapeLookalikes\`; regressions \`HandleAuthenticateAsync_succeeds_when_u272F_pinwheel_star_only_bearer_segment_precedes_valid_comma_folded_credential\` and \`HandleAuthenticateAsync_succeeds_when_u274D_shadowed_white_circle_only_bearer_segment_precedes_valid_comma_folded_credential\`. Cheap-disproof closed three remaining pass-295 monitors — **valid-no-repro** later parseable \`iat\` among garbage without \`auth_time\` (\`HasRecentAuthentication_returns_true_when_a_later_parseable_iat_claim_is_used_even_if_first_is_garbage_without_auth_time\`); **invalid** uppercase brace auth-version rejection (\`Guid.TryParse\` case-insensitive; dry **#950** class); **invalid** conflicting roles from two SAML sources union by design (\`PromoteIncomingRoleValues\` on each configured source). Reseeded five pass-296 \`(candidate)\` monitors below. Scoped **226/226** \`FullyQualifiedName~ScimBearerAuthenticationHandler\` (352/354 broader SAML filter — 2 SQL fixture skips). Private beta: comma-folded SCIM bearer tokens using Dingbats placeholder runes authenticate on the JwtBearer/SCIM path instead of failing when enterprise proxies fold \`Authorization\` headers.

`;
const anchor = text.indexOf("2026-12-02 seed hunt (seed→hit #950):", zidx);
if (anchor < 0) throw new Error("anchor missing");
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — shadowed white circle (\`U+274D\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-295).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — pinwheel star (\`U+272F\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-295).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — later parseable \`iat\` among garbage without \`auth_time\` — locus: max instant; input: garbage iat then fresh iat (monitor pass-295).
- [ ] (candidate) \`PlatformUserAuthVersionValidator\` — auth-version with uppercase braces rejected — locus: \`Guid.TryParse\`; input: mixed-case brace delimiters only (monitor pass-295).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — conflicting roles from two configured sources promote both — locus: union; input: Operator on source A and Admin on source B (monitor pass-295).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (proven) \`ScimBearerAuthenticationHandler\` — shadowed white circle (\`U+274D\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #951 (pass-295):** regression named in diary.
- [x] (proven) \`ScimBearerAuthenticationHandler\` — pinwheel star (\`U+272F\`) glued after \`Bearer\` — **hit 2026-12-02 seed hunt #951 (pass-295):** regression named in diary.
- [x] (valid-no-repro) \`RecentAuthenticationEvaluator\` — later parseable \`iat\` among garbage without \`auth_time\` — **cheap-disproof 2026-12-02 seed hunt #951 (pass-295):** regression named in diary.
- [x] (invalid) \`PlatformUserAuthVersionValidator\` — auth-version with uppercase braces rejected — **cheap-disproof 2026-12-02 seed hunt #951 (pass-295):** \`Guid.TryParse\` case-insensitive; dry **#950** class.
- [x] (invalid) \`ArchLucidSamlInboundClaimsNormalizer\` — conflicting roles from two configured sources promote both — **cheap-disproof 2026-12-02 seed hunt #951 (pass-295):** multi-source role union by design.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — shadowed white Latin cross (\`U+2721\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-296).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — eight spoked asterisk (\`U+2733\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-296).
- [ ] (candidate) \`ScimBearerAuthenticationHandler\` — eight pointed black star (\`U+2748\`) glued after \`Bearer\` — locus: Dingbats; reachability: proxy comma-fold monitor (monitor pass-296).
- [ ] (candidate) \`RecentAuthenticationEvaluator\` — stale \`iat\` ignored when fresh \`auth_time\` present — locus: auth_time precedence; input: stale iat plus fresh auth_time (monitor pass-296).
- [ ] (candidate) \`ArchLucidSamlInboundClaimsNormalizer\` — duplicate role value from same source added twice — locus: \`HasClaim\` dedupe; input: repeated role attribute lines (monitor pass-296).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /(- \*\*id:\*\* saml-jwt-bearer\n[\s\S]*?- \*\*hunts:\*\*) 0(\n- \*\*bugs-found:\*\*) 0(\n- \*\*consecutive-dry-hunts:\*\*) 0(\n- \*\*last-hunt:\*\*) never(\n- \*\*last-bug:\*\*) never/,
  "$1 1$20$31$42$52 2026-12-02$62 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "hit", zoneId: "saml-jwt-bearer", note: "seed→hit #951 U+272F U+274D; pass-295 closed; 226/226 ScimBearer", paths: ["ArchLucid.Api/Auth/Scim/ScimBearerAuthenticationHandler.cs", "ArchLucid.Api.Tests/Scim/ScimBearerAuthenticationHandlerTests.cs", "docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass951_saml_jwt_bearer_hit.cjs");
console.log("ok");
