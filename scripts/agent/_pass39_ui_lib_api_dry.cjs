const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #59 pass-38): no rotation (\`shouldRotate: false\`; \`ui-lib-api\` low-yield streak **1→2/3** before park). Cheap-disproof closed five pass-38 \`(candidate)\` monitors — **valid-no-repro** \`downloadRunPackageExport\` format-specific \`expectedContentTypePrefixes\` reject HTML before blob (\`assertBinaryDownloadContentType\`; same guard family as \`downloadValueReportDocx\` HTML rejection in \`downloads-export-jobs.test.ts\`); **valid-no-repro** \`downloadComparisonDriftReport\` scoped GET uses format prefixes and \`assertBinaryDownloadContentType\` rejects \`application/json\` before save; **valid-no-repro** \`downloadDraftDecisionReceiptJson\` omitted-prefix path blocks HTML login (\`downloadScopedProxyFileGet\` does not save a 200 HTML page when the caller omitted content-type prefixes\`); **valid-no-repro** \`downloadAuditEvidencePackageZip\` zip guard (\`does not save a 200 HTML page as the audit evidence package zip\`); **valid-no-repro** plain-text proxy 200 (\`does not save a 200 text/plain error body when the caller omitted content-type prefixes\`; hit **2026-11-23** octet-stream family). Reseeded five pass-39 \`(candidate)\` monitors below. Scoped vitest on named regressions **blocked** (\`vitest-setup-rtl-mock.tsx\` cannot resolve \`@/components/operator/OperatorQueryProvider\`); cheap-disproof via code + on-branch test sources. Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) \`downloadRunPackageExport\` — format-specific scoped-proxy prefixes reject HTML masquerading as docx/pdf — locus: \`expectedContentTypePrefixes\`; input: 200 \`text/html\`; monitor pass-38.
- [ ] (candidate) \`downloadComparisonDriftReport\` — drift export MIME guard on scoped GET — locus: scoped proxy; input: \`application/json\` 200 saved as report binary; monitor pass-38.
- [ ] (candidate) \`downloadDraftDecisionReceipt\` — decision receipt JSON download guard — locus: scoped proxy JSON prefixes; input: HTML login 200; monitor pass-38.
- [ ] (candidate) \`downloadAuditEvidencePackageZip\` — audit evidence zip guard regression family — locus: \`assertBinaryDownloadContentType\`; input: HTML 200; monitor pass-38 / hit 2026-12-01.
- [ ] (candidate) \`rejectUnguardedHtmlOrProblemDownload\` — \`text/plain\` proxy error saved as JSON — locus: omitted-prefix path; input: 200 plain text; monitor pass-38 / hit 2026-11-23.
`;

const closedBlock = `- [x] (valid-no-repro) \`downloadRunPackageExport\` — HTML masquerading as docx/pdf — **cheap-disproof 2026-12-02 thorough hunt #59 (pass-38):** \`assertBinaryDownloadContentType\`; \`downloads-export-jobs.test.ts\` family.
- [x] (valid-no-repro) \`downloadComparisonDriftReport\` — JSON 200 as drift binary — **cheap-disproof 2026-12-02 thorough hunt #59 (pass-38):** JSON rejected by shared guard before prefix check.
- [x] (valid-no-repro) \`downloadDraftDecisionReceiptJson\` — HTML login as JSON — **cheap-disproof 2026-12-02 thorough hunt #59 (pass-38):** \`downloads-blob-trigger-scoped-proxy.test.ts\` HTML case.
- [x] (valid-no-repro) \`downloadAuditEvidencePackageZip\` — HTML as zip — **cheap-disproof 2026-12-02 thorough hunt #59 (pass-38):** \`audit-evidence-package-api.test.ts\`.
- [x] (valid-no-repro) \`rejectUnguardedHtmlOrProblemDownload\` — text/plain as JSON — **cheap-disproof 2026-12-02 thorough hunt #59 (pass-38):** scoped-proxy plain-text regression.

`;

const reseed = `- [ ] (candidate) \`downloadSponsorRoiBoardPackMarkdown\` — board pack markdown prefix blocks PDF/HTML masquerade — locus: \`expectedContentTypePrefixes\`; input: 200 \`application/pdf\`; monitor pass-39 / \`sponsor-roi-board-pack-api.test.ts\`.
- [ ] (candidate) \`fetchBrowserDownload\` — non-ok response surfaced before blob when proxy returns 401 JSON — locus: \`downloadScopedProxyFileGet\` !ok branch; input: problem+json 401; monitor pass-39.
- [ ] (candidate) \`downloadScopedProxyFileGet\` — \`application/octet-stream\` on markdown export still blocked when prefix declared — locus: \`assertBinaryDownloadContentType\`; input: octet-stream with \`text/markdown\` prefix; monitor pass-39 / hit **2026-11-24\`.
- [ ] (candidate) \`openScopedProxyFileGetInNewTab\` — same content-type guards as download path before \`window.open\` — locus: shared \`fetchScopedProxyFileGet\`; input: HTML 200; monitor pass-39.
- [ ] (candidate) \`architecture-runs-create-guard\` — blocked create reason returned before mutating POST when sealed manifest conflict — locus: guard helper; input: 409 manifest; monitor pass-39.

`;

const zoneMarker = "## Zone: ui-lib-api\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");

const pass38Diary = text.indexOf("2026-12-02 thorough hunt (dry #58 pass-37):", zidx);
const insertAt = pass38Diary >= 0 ? pass38Diary : zidx + zoneMarker.length;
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
    zoneId: "ui-lib-api",
    note: "dry #59 pass-38 closed; vitest blocked; streak 2/3",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
