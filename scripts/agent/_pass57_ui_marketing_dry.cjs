const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #57 pass-8): rotation (\`shouldRotate: true\`; \`avoidZoneId: infra-evidence-diagrams\`; reason: 3 consecutive low-yield hunt(s) on 'infra-evidence-diagrams' (outcomes: seed-only, seed-only, dry).). Attempted failing repro on five pass-8 \`(candidate)\` monitors — **valid-no-repro** \`buildSelfDemoCtaHref\` / walkthrough booking whitespace (monitor locus matches \`buildWalkthroughCtaHref\`: \`readWalkthroughCtaEnvFromProcess\` + \`bookingUrl.trim()\` treat whitespace-only booking as empty; regression \`falls back to mailto when booking URL is whitespace-only\` in \`build-walkthrough-cta-href.test.ts\`); **valid-no-repro** \`MarketingPricingQuotePanel\` duplicate hash open (\`openForQuoteHash\` + \`hashchange\` idempotently \`setPanelOpen(true)\`; regressions for hash navigation and same-page header link); **valid-no-repro** \`renderInline\` \`tel:\` new-tab (\`target="_blank"\` only on \`isHttpExternal\`; \`tel:\` is not \`safe\` external — renders label without link, no new tab); **valid-no-repro** \`useMarketingEarlyAccessSubmit\` double submit (\`canSubmit\` includes \`!busy\`; second click runs after re-render with updated \`handleSubmit\` closure); **invalid** \`SelfDemoRequestCta\` SSR placeholder origin (client CTA has no no-JS interaction contract; pass-75 family). Scoped vitest marketing suites **blocked** locally — \`vitest-setup-rtl-mock.tsx\` cannot resolve \`@/components/operator/OperatorQueryProvider\` / \`@/components/ui/tooltip\` (files exist); cheap-disproof via named regressions + code review. Reseeded five pass-9 \`(candidate)\` monitors below. Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`buildSelfDemoCtaHref\` — whitespace booking URL may misroute before mailto — locus: env trim; input: padded booking URL; monitor; pass-8 reseed.
- [ ] (candidate) \`MarketingPricingQuotePanel\` — duplicate hash open race on pricing — locus: quote hash handler; input: repeated hash navigation; monitor; pass-8 reseed.
- [ ] (candidate) \`renderInline\` — \`tel:\` link new-tab policy — locus: http-only blank target; input: tel link in markdown; monitor; pass-8 reseed.
- [ ] (candidate) \`useMarketingEarlyAccessSubmit\` — double submit while busy — locus: busy gate; input: rapid double click; monitor; pass-8 reseed.
- [ ] (candidate) \`SelfDemoRequestCta\` — SSR placeholder origin before hydration — locus: localhost origin; input: no-JS contract; monitor; pass-8 reseed.
`;

const closedBlock = `- [x] (valid-no-repro) \`buildSelfDemoCtaHref\` booking whitespace — **cheap-disproof 2026-12-02 thorough hunt #57 (pass-8):** \`buildWalkthroughCtaHref\` trim + mailto fallback regression.
- [x] (valid-no-repro) \`MarketingPricingQuotePanel\` duplicate hash open — **cheap-disproof 2026-12-02 thorough hunt #57 (pass-8):** idempotent hash handlers; quote-panel regressions.
- [x] (valid-no-repro) \`renderInline\` \`tel:\` new-tab — **cheap-disproof 2026-12-02 thorough hunt #57 (pass-8):** http-only \`target\`; \`tel:\` not linkified.
- [x] (valid-no-repro) \`useMarketingEarlyAccessSubmit\` double submit — **cheap-disproof 2026-12-02 thorough hunt #57 (pass-8):** \`canSubmit\` busy gate.
- [x] (invalid) \`SelfDemoRequestCta\` SSR placeholder — **cheap-disproof 2026-12-02 thorough hunt #57 (pass-8):** no no-JS contract (pass-75).

`;

const reseed = `- [ ] (candidate) \`MarketingFaqPageClient\` — \`forceOpen\` disclosure may stay open after hashchange to another category — locus: controlled vs local open state; input: TOC navigate away from open FAQ; monitor; pass-9 reseed.
- [ ] (candidate) \`MarketingPricingQuotePanel\` — whitespace-only work email may pass trim gate — locus: required-field trim; input: spaces-only email; monitor; pass-9 reseed.
- [ ] (candidate) \`PrivacyPolicyTocList\` — mobile disclosure sync on \`hashchange\` vs \`pushState\` without pop — locus: hash listener; input: in-app privacy TOC click; monitor; pass-9 reseed.
- [ ] (candidate) \`WalkthroughRequestCta\` — non-http contact href tab policy — locus: \`CtaButton\`/\`opensNewTab\`; input: \`tel:\` or relative paths; monitor; pass-9 reseed.
- [ ] (candidate) \`MarketingTrustCenterRevisionHistory\` — revision anchor focus without scroll on keyboard — locus: skip/anchor; input: keyboard activate revision link; monitor; pass-9 reseed.

`;

if (!text.startsWith("2026-12-02 seed hunt (seed-only dry #56")) {
  throw new Error("unexpected ledger head");
}
text = diary + text;

const zoneMarker = "## Zone: ui-marketing-surfaces\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const zoneRest = text.slice(zidx + zoneMarker.length);
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + zoneRest;

const zoneOpenIdx = text.indexOf(openBlock, zidx);
if (zoneOpenIdx < 0) throw new Error("open block missing in zone");
text = text.slice(0, zoneOpenIdx) + closedBlock + text.slice(zoneOpenIdx + openBlock.length);

const supersedePass8 = `- [x] (superseded) pass-8 \`(candidate)\` queue — **superseded 2026-12-02 thorough hunt (dry #57):** pass-9 reseed.

`;
const afterClosed = text.indexOf(closedBlock, zidx) + closedBlock.length;
text = text.slice(0, afterClosed) + "\n" + supersedePass8 + reseed + text.slice(afterClosed);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 3,
    outcome: "dry",
    zoneId: "ui-marketing-surfaces",
    productLine: "archlucid-shared",
    note: "thorough hunt #57 pass-8; rotation off infra-evidence-diagrams; vitest blocked setup",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
