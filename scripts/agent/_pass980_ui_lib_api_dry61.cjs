const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-lib-api\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 thorough hunt (dry #61 pass-40):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; \`ui-lib-api\` low-yield streak **3/3 parks zone** from automatic picks until hint). Cheap-disproof closed five pass-40 \`(candidate)\` monitors — **valid-no-repro** \`downloadSponsorRoiBoardPack\` PDF mode rejects 200 \`application/json\` via shared \`assertBinaryDownloadContentType\` problem guard (\`downloads-blob-trigger-guard.ts\`); **valid-no-repro** \`downloadComparisonDriftReport\` declares format prefixes and blocks HTML masquerade (\`downloadScopedProxyFileGet\`; pass-38 JSON/HTML family); **invalid** \`downloadFindingInspectPackage\` — no binary inspect-package export in \`findings-api\` (read-model JSON inspect only); **valid-no-repro** \`fetchBrowserDownload\` returns \`correlationId\` and scoped proxy maps \`!response.ok\` through \`buildApiRequestErrorFromParts(..., correlationId)\`; **valid-no-repro** \`openScopedProxyFileGetInNewTab\` shares \`fetchScopedProxyFileGet\` HTML rejection when prefixes omitted (\`downloads-blob-trigger-scoped-proxy.test.ts\` download-path regressions). Reseeded five pass-41 \`(candidate)\` monitors below (hint-only while parked). Scoped vitest \`src/lib/api\` **blocked** locally (\`vitest-setup-rtl-mock.tsx\` → \`@/components/ui/tooltip\`); cheap-disproof via code + on-branch test sources. Private beta: n/a.\n\n`;
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `downloadSponsorRoiBoardPack` — PDF mode rejects";
const endNeedle = "- [x] (valid-no-repro) `downloadSponsorRoiBoardPack` — markdown mode rejects";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`downloadSponsorRoiBoardPack\` — PDF mode rejects \`application/json\` problem body on 200 — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** shared problem JSON guard.
- [x] (valid-no-repro) \`downloadComparisonDriftReport\` — drift HTML login before zip/docx save — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** format \`expectedContentTypePrefixes\`; scoped-proxy guard family.
- [x] (invalid) \`downloadFindingInspectPackage\` — inspect package MIME guard — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** no such download helper; inspect is JSON GET.
- [x] (valid-no-repro) \`fetchBrowserDownload\` — correlation id preserved on download failure path — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** \`correlationId\` on \`!response.ok\` error path.
- [x] (valid-no-repro) \`openScopedProxyFileGetInNewTab\` — rejects HTML when prefixes omitted — **cheap-disproof 2026-12-02 thorough hunt #61 (pass-40):** shared \`rejectUnguardedHtmlOrProblemDownload\`.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`downloadRunPackageExport\` — format-specific prefix may accept \`application/octet-stream\` when docx/pdf prefix declared — locus: \`assertBinaryDownloadContentType\`; input: octet-stream 200; reachability: run package export (pass-41 reseed).
- [ ] (candidate) \`downloadValueReportDocx\` — POST export job download may skip guard when \`Content-Disposition\` missing — locus: filename fallback; input: HTML 200 without disposition; reachability: value report export (pass-41 reseed).
- [ ] (candidate) \`downloadTerraformModuleZip\` — terraform GET may surface HTML before zip guard when prefixes omitted — locus: terraform download trigger; input: login HTML 200; reachability: infra module download (pass-41 reseed).
- [ ] (candidate) \`downloadSponsorRoiCsvExport\` — CSV path may treat \`text/plain\` error as CSV when prefix list empty — locus: sponsor ROI CSV GET; input: plain-text 200; reachability: sponsor ROI export (pass-41 reseed).
- [ ] (candidate) \`postCreateArchitectureRun\` — nested \`constraints\` null elements may bypass create guard — locus: create POST validation client mirror; input: null constraint slot; reachability: architecture create (pass-41 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** ui-lib-api\n- **status:** open\n- **impact:** high\n- **aliases:** UI API client; fetch boundaries\n- **paths:** archlucid-ui/src/lib/api/\n- **test-filter:** lib/api\n- **hunts:** 12\n- **bugs-found:** 12\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-01\n- **last-bug:** 2026-12-01";
const metaNew = "- **id:** ui-lib-api\n- **status:** open\n- **impact:** high\n- **aliases:** UI API client; fetch boundaries\n- **paths:** archlucid-ui/src/lib/api/\n- **test-filter:** lib/api\n- **hunts:** 13\n- **bugs-found:** 12\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-02\n- **last-bug:** 2026-12-01\n- **parked-by-low-yield:** 3/3 dry until hint";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-lib-api", note: "dry #61 pass-40 ui-lib-api parks 3/3", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
