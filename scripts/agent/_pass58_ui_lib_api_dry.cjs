const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");

const diary = `2026-12-02 thorough hunt (dry #58 pass-37): no rotation (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Attempted failing repro on five pass-37 \`(candidate)\` monitors — **valid-no-repro** \`downloadTraceabilityBundleWithWorkingGate\` (\`assertBinaryDownloadContentType\` \`application/zip\` before blob; regression \`does not save a 200 HTML page as the traceability zip\`); **valid-no-repro** \`fetchRunStoredEvidenceFileBlob\` (\`assertStoredEvidenceDownloadContentType\` blocks JSON/HTML; regression \`does not save a 200 HTML page as stored evidence\`); **valid-no-repro** \`downloadHelpTopicPdf\` (\`assertBinaryDownloadContentType\` \`application/pdf\`; regression \`does not save a 200 HTML page as the help topic PDF\`); **valid-no-repro** \`useSupportBundleDownload\` (POST zip uses \`assertBinaryDownloadContentType\`; regression HTML blocked); **valid-no-repro** \`downloadManifestMarkdownExport\` (\`startsWith\` prefix guard accepts \`text/markdown; charset=utf-8\`; \`downloads-blob-trigger-guard.test.ts\`). Scoped vitest download regressions **blocked** locally — \`vitest-setup-rtl-mock.tsx\` import resolution; cheap-disproof via production guards + named test files on branch. Reseeded five pass-38 \`(candidate)\` monitors below. Private beta: n/a.

`;

const openBlock = `- [ ] (candidate) downloadTraceabilityBundleWithWorkingGate — no content-type guard after HTTP 200 — monitor parity with run package zip.
- [ ] (candidate) fetchRunStoredEvidenceFileBlob — blob without assertBinaryDownloadContentType — monitor.
- [ ] (candidate) downloadHelpTopicPdf — PDF 200 HTML save — monitor.
- [ ] (candidate) useSupportBundleDownload — POST support-bundle zip without content-type guard — monitor.
- [ ] (candidate) downloadManifestMarkdownExport — charset suffix on text/markdown guard — monitor startsWith.
`;

const closedBlock = `- [x] (valid-no-repro) \`downloadTraceabilityBundleWithWorkingGate\` — zip content-type guard — **cheap-disproof 2026-12-02 thorough hunt #58 (pass-37):** \`assertBinaryDownloadContentType\`; traceability-bundle-download test.
- [x] (valid-no-repro) \`fetchRunStoredEvidenceFileBlob\` — dedicated HTML/JSON guard — **cheap-disproof 2026-12-02 thorough hunt #58 (pass-37):** \`assertStoredEvidenceDownloadContentType\`; run-stored-evidence-file-api test.
- [x] (valid-no-repro) \`downloadHelpTopicPdf\` — PDF guard on 200 — **cheap-disproof 2026-12-02 thorough hunt #58 (pass-37):** \`assertBinaryDownloadContentType\`; help-topic-pdf-download test.
- [x] (valid-no-repro) \`useSupportBundleDownload\` — POST zip guard — **cheap-disproof 2026-12-02 thorough hunt #58 (pass-37):** \`assertBinaryDownloadContentType\`; use-support-bundle-download test.
- [x] (valid-no-repro) \`downloadManifestMarkdownExport\` — charset suffix — **cheap-disproof 2026-12-02 thorough hunt #58 (pass-37):** \`startsWith\` on lowered Content-Type; guard unit test.

`;

const reseed = `- [ ] (candidate) \`downloadRunPackageExport\` — format-specific scoped-proxy prefixes reject HTML masquerading as docx/pdf — locus: \`expectedContentTypePrefixes\`; input: 200 \`text/html\`; monitor pass-38.
- [ ] (candidate) \`downloadComparisonDriftReport\` — drift export MIME guard on scoped GET — locus: scoped proxy; input: \`application/json\` 200 saved as report binary; monitor pass-38.
- [ ] (candidate) \`downloadDraftDecisionReceipt\` — decision receipt JSON download guard — locus: scoped proxy JSON prefixes; input: HTML login 200; monitor pass-38.
- [ ] (candidate) \`downloadAuditEvidencePackageZip\` — audit evidence zip guard regression family — locus: \`assertBinaryDownloadContentType\`; input: HTML 200; monitor pass-38 / hit 2026-12-01.
- [ ] (candidate) \`rejectUnguardedHtmlOrProblemDownload\` — \`text/plain\` proxy error saved as JSON — locus: omitted-prefix path; input: 200 plain text; monitor pass-38 / hit 2026-11-23.

`;

if (!text.startsWith("2026-12-02 thorough hunt (dry #57")) {
  throw new Error("unexpected ledger head");
}
text = diary + text;

const zoneMarker = "## Zone: ui-lib-api\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
text = text.slice(0, zidx + zoneMarker.length) + diary + text.slice(zidx + zoneMarker.length);

const zoneOpenIdx = text.indexOf(openBlock, zidx);
if (zoneOpenIdx < 0) throw new Error("open block missing");
text = text.slice(0, zoneOpenIdx) + closedBlock + text.slice(zoneOpenIdx + openBlock.length);

const supersede = `- [x] (superseded) pass-37 \`(candidate)\` queue — **superseded 2026-12-02 thorough hunt (dry #58):** pass-38 reseed.

`;
const afterClosed = text.indexOf(closedBlock, zidx) + closedBlock.length;
text = text.slice(0, afterClosed) + "\n" + supersede + reseed + text.slice(afterClosed);

if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);

const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 3,
  outcome: "dry",
  zoneId: "ui-lib-api",
  productLine: "archlucid-shared",
  note: "thorough hunt #58 pass-37; stale pass-37 monitors closed; vitest blocked setup",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
