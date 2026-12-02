const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: finding-disposition\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 seed hunt (seed-only dry #59): no rotation (\`shouldRotate: false\`; \`application-billing-logic\` low-yield streak **1/3** — picker \`seedHunt\` on \`finding-disposition\` with five dry-**#58** monitor rows). Cheap-disproof closed five recycled \`(candidate)\` rows — **valid-no-repro** empty bulk batch (\`RecordBulkAsync\` \`requests.Count == 0\` ~77–78); **valid-no-repro** whitespace-only \`reviewerUserId\` (\`IsNullOrWhiteSpace\` on \`RecordAsync\`/\`RecordBulkAsync\`); **valid-no-repro** \`ListHistoryAsync\` rejects \`scope.TenantId == Guid.Empty\` ~214; **valid-no-repro** optional \`Deferred\` rationale over \`MaximumRationaleLength\` (\`Validate_deferred_rejects_overlong_optional_rationale\`); **valid-no-repro** working-desk remediated preview override under \`MinimumRationaleLength\` (\`Validate_working_remediated_rejects_short_preview_override_reason\`). Reseeded five dry-**#59** monitor rows below. Scoped \`FindingDispositionValidationTests\` filter (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-11-03 thorough hunt (dry #58):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`FindingDispositionService.RecordBulkAsync\` — empty request list rejected before repository — locus: entry guard; input: zero-length batch (\`RecordBulkAsync\` \`requests.Count == 0\`; monitor dry **#58** / dry **#57** / dry **#55**).
- [ ] (candidate) \`FindingDispositionService.RecordAsync\` — whitespace-only \`reviewerUserId\` rejected — locus: reviewer guard; input: blank reviewer id (monitor dry **#58** / dry **#57** / dry **#55**).
- [ ] (candidate) \`FindingDispositionService.ListHistoryAsync\` — \`scope.TenantId == Guid.Empty\` rejected — locus: tenant scope guard; input: empty tenant (monitor dry **#58** / dry **#57** / dry **#55**).
- [ ] (candidate) \`FindingDispositionValidation.Validate\` — optional rationale on \`Deferred\` above \`MaximumRationaleLength\` rejected — locus: optional max length; input: overlong deferred note (\`Validate_deferred_rejects_overlong_optional_rationale\`; monitor dry **#58** / dry **#57**).
- [ ] (candidate) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — working-desk remediated preview override below \`MinimumRationaleLength\` rejected — locus: LP-14 override path; input: short preview reason (\`Validate_working_remediated_rejects_short_preview_override_reason\`; monitor dry **#58** / dry **#57**).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`FindingDispositionService.RecordBulkAsync\` — empty request list rejected before repository — **cheap-disproof 2026-12-02 seed hunt dry #59:** entry guard; duplicate dry #55/#57/#58.
- [x] (valid-no-repro) \`FindingDispositionService.RecordAsync\` — whitespace-only \`reviewerUserId\` rejected — **cheap-disproof 2026-12-02 seed hunt dry #59:** reviewer guard.
- [x] (valid-no-repro) \`FindingDispositionService.ListHistoryAsync\` — \`scope.TenantId == Guid.Empty\` rejected — **cheap-disproof 2026-12-02 seed hunt dry #59:** tenant scope guard.
- [x] (valid-no-repro) \`FindingDispositionValidation.Validate\` — optional rationale on \`Deferred\` above \`MaximumRationaleLength\` rejected — **cheap-disproof 2026-12-02 seed hunt dry #59:** regression cited in monitor.
- [x] (valid-no-repro) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — working-desk remediated preview override below \`MinimumRationaleLength\` rejected — **cheap-disproof 2026-12-02 seed hunt dry #59:** regression cited in monitor.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`FindingDispositionValidation.Validate\` — \`NeedsEvidence\` accepts single-character substantive \`EvidenceRequestText\` — locus: evidence text gate; input: one-character request text (\`Validate_needs_evidence_accepts_single_character_evidence_request_text\`; monitor dry **#59**).
- [ ] (candidate) \`FindingDispositionService.RecordAsync\` — malformed \`ExpectedCurrentDispositionRowVersionBase64\` rejected before repository — locus: \`TryDecodeRowVersion\`; input: invalid base64 (monitor dry **#59**; \`RecordAsync_rejects_invalid_base64_expected_row_version_before_repository\`).
- [ ] (candidate) \`FindingDispositionService.RecordBulkAsync\` — case-variant duplicate finding ids rejected in one batch — locus: \`OrdinalIgnoreCase\` set; input: \`Finding-A\` + \`finding-a\` (monitor dry **#59**; hit #2054).
- [ ] (candidate) \`FindingDispositionService.ListHistoryAsync\` — review-trail rows without disposition omitted — locus: history filter; input: mixed trail events (monitor dry **#59**; \`ListHistoryAsync_excludes_review_trail_events_without_disposition\`).
- [ ] (candidate) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — guided-desk \`Remediated\` ignores client \`ImpactPreviewCompleted\` — locus: guided desk notes gate; input: client flag in payload (monitor dry **#59**; hit #1719).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /(- \*\*id:\*\* finding-disposition[\s\S]*?- \*\*hunts:\*\*) 0(\n- \*\*bugs-found:\*\*) 0(\n- \*\*consecutive-dry-hunts:\*\*) 0(\n- \*\*last-hunt:\*\*) never/,
  "$1 1$20$316$4 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "seed-only", zoneId: "finding-disposition", note: "seed-only dry #59 finding-disposition monitors", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], "C:/archlucid/archlucid/scripts/agent/_pass956_finding_disposition_seed.cjs");
console.log("ok");
