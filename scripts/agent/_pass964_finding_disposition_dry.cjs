const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_2.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: finding-disposition\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = `2026-12-02 thorough hunt (dry #60): no rotation (\`shouldRotate: false\`; \`persistence-migrations\` parked; picker chose \`finding-disposition\`). Cheap-disproof closed five dry-**#59** \`(candidate)\` monitor rows — **valid-no-repro** \`NeedsEvidence\` single-character \`EvidenceRequestText\` (\`Validate_needs_evidence_accepts_single_character_evidence_request_text\`; dry **#58**); **valid-no-repro** invalid base64 row version before repository (\`RecordAsync_rejects_invalid_base64_expected_row_version_before_repository\`; dry **#49**); **valid-no-repro** bulk case-variant duplicate finding ids (\`RecordBulkAsync_rejects_case_variant_duplicate_finding_ids_in_single_batch\`; hit **#2054**); **valid-no-repro** history omits null-disposition trail rows (\`ListHistoryAsync_excludes_review_trail_events_without_disposition\`; dry **#49**); **valid-no-repro** guided-desk \`Remediated\` ignores client \`ImpactPreviewCompleted\` (\`RecordAsync_guided_remediated_ignores_impact_preview_completed_in_notes\`; hit **#1719**). Reseeded five dry-**#60** monitor rows below (recycled dry **#59** / dry **#58** guard themes). Scoped **70/70** \`FullyQualifiedName~FindingDisposition\` (\`RunAnalyzers=false\`, Release). Private beta: n/a.

`;
const insertAt = text.indexOf("2026-12-02 seed hunt (seed-only dry #59):", zidx);
const anchor = insertAt >= 0 ? insertAt : zidx + zoneMarker.length;
text = text.slice(0, anchor) + diary + text.slice(anchor);
const open = `- [ ] (candidate) \`FindingDispositionValidation.Validate\` — \`NeedsEvidence\` accepts single-character substantive \`EvidenceRequestText\` — locus: evidence text gate; input: one-character request text (\`Validate_needs_evidence_accepts_single_character_evidence_request_text\`; monitor dry **#59**).
- [ ] (candidate) \`FindingDispositionService.RecordAsync\` — malformed \`ExpectedCurrentDispositionRowVersionBase64\` rejected before repository — locus: \`TryDecodeRowVersion\`; input: invalid base64 (monitor dry **#59**; \`RecordAsync_rejects_invalid_base64_expected_row_version_before_repository\`).
- [ ] (candidate) \`FindingDispositionService.RecordBulkAsync\` — case-variant duplicate finding ids rejected in one batch — locus: \`OrdinalIgnoreCase\` set; input: \`Finding-A\` + \`finding-a\` (monitor dry **#59**; hit #2054).
- [ ] (candidate) \`FindingDispositionService.ListHistoryAsync\` — review-trail rows without disposition omitted — locus: history filter; input: mixed trail events (monitor dry **#59**; \`ListHistoryAsync_excludes_review_trail_events_without_disposition\`).
- [ ] (candidate) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — guided-desk \`Remediated\` ignores client \`ImpactPreviewCompleted\` — locus: guided desk notes gate; input: client flag in payload (monitor dry **#59**; hit #1719).

`;
const oidx = text.indexOf(open, zidx);
if (oidx < 0) throw new Error("open block missing");
const closed = `- [x] (valid-no-repro) \`FindingDispositionValidation.Validate\` — \`NeedsEvidence\` accepts single-character substantive \`EvidenceRequestText\` — **cheap-disproof 2026-12-02 thorough hunt dry #60:** dry **#59** monitor queue; dry **#58**.
- [x] (valid-no-repro) \`FindingDispositionService.RecordAsync\` — malformed \`ExpectedCurrentDispositionRowVersionBase64\` rejected before repository — **cheap-disproof 2026-12-02 thorough hunt dry #60:** dry **#59** monitor queue; regression above.
- [x] (valid-no-repro) \`FindingDispositionService.RecordBulkAsync\` — case-variant duplicate finding ids rejected in one batch — **cheap-disproof 2026-12-02 thorough hunt dry #60:** dry **#59** monitor queue; hit **#2054**.
- [x] (valid-no-repro) \`FindingDispositionService.ListHistoryAsync\` — review-trail rows without disposition omitted — **cheap-disproof 2026-12-02 thorough hunt dry #60:** dry **#59** monitor queue; regression above.
- [x] (valid-no-repro) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — guided-desk \`Remediated\` ignores client \`ImpactPreviewCompleted\` — **cheap-disproof 2026-12-02 thorough hunt dry #60:** dry **#59** monitor queue; hit **#1719**.

`;
text = text.slice(0, oidx) + closed + text.slice(oidx + open.length);
const reseed = `- [ ] (candidate) \`FindingDispositionService.RecordBulkAsync\` — empty request list rejected before repository — locus: entry guard; input: zero-length batch (\`RecordBulkAsync\` \`requests.Count == 0\`; monitor dry **#60** / dry **#59** / dry **#58**).
- [ ] (candidate) \`FindingDispositionService.RecordAsync\` — whitespace-only \`reviewerUserId\` rejected — locus: reviewer guard; input: blank reviewer id (monitor dry **#60** / dry **#59** / dry **#58**).
- [ ] (candidate) \`FindingDispositionService.ListHistoryAsync\` — \`scope.TenantId == Guid.Empty\` rejected — locus: tenant scope guard; input: empty tenant (monitor dry **#60** / dry **#59** / dry **#58**).
- [ ] (candidate) \`FindingDispositionValidation.Validate\` — optional rationale on \`Deferred\` above \`MaximumRationaleLength\` rejected — locus: optional max length; input: overlong deferred note (\`Validate_deferred_rejects_overlong_optional_rationale\`; monitor dry **#60** / dry **#59**).
- [ ] (candidate) \`FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation\` — working-desk remediated preview override below \`MinimumRationaleLength\` rejected — locus: LP-14 override path; input: short preview reason (\`Validate_working_remediated_rejects_short_preview_override_reason\`; monitor dry **#60** / dry **#59**).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*hunts:\*\* 1\n- \*\*bugs-found:\*\* 0\n- \*\*consecutive-dry-hunts:\*\* 16\n- \*\*last-hunt:\*\* 2026-12-02/,
  "- **hunts:** 2\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 17\n- **last-hunt:** 2026-12-02"
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 2, outcome: "dry", zoneId: "finding-disposition", note: "thorough dry #60 finding-disposition", paths: ["docs/library/AL_BUG_HUNT_LEDGER_2.md", "docs/library/AL_BUG_HUNT_RUN_LOG_2.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
