const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const guard = "2026-12-03 seed hunt (seed-only dry #57 pass-11):";
if (text.includes(guard)) {
  console.log("already patched");
  process.exit(0);
}
const diary =
  guard +
  " no rotation (`shouldRotate: false`; streak on `securenow-question-queue` is **1× dry**, not **3×**.; prior **3/3** low-yield park on this zone — picker still returned **`infra-evidence-diagrams`** with **`seedHunt: true`**). Cheap-disproof closed five pass-#10 header `(candidate)` monitors — **valid-no-repro** `parseInfraDiagramsSubscriptionFilterFromSearch` padded subscription (`trim()` on parse + filter href patch); **valid-no-repro** `infraDiagramsFilterHrefFromSearch` `runId` vs snapshot (`changesRun` invokes `applyOperatorUrlSelectionSwitch` / `stripInfraResourceHubRunScopedParams`; snapshot swap clears neighborhood `seedNodeId` regression family); **valid-no-repro** `buildDiagramsWorkbenchHref` bogus mode (`resolveInfraDiagramsMermaidMode` fail-closed deletes unknown mode; `apply-diagram-view-plan-to-search.test` invalid mode); **valid-no-repro** `parseInfraDiagramsCloudResourceIdFromSearch` without dependency mode (`resolveInfraDiagramsSeedNodeIdForMode` drops orphan seeds; `cloudResourceId` is independent scoped param); **valid-no-repro** `parseInfraDiagramsResourceIdDisclosureOpenFromSearch` `no` token (explicit truthy list only — fail-closed false). Reseeded five pass-#11 monitors below. Scoped **15/15** `InfraEvidenceMermaidModeParserTests`; vitest diagram URL suites **blocked** locally (vitest setup import). Private beta: n/a.\n\n";
const scopeEnd = text.indexOf("\n\n2026-12-02 seed hunt (seed-only dry #56");
if (scopeEnd < 0) throw new Error("anchor missing");
text = text.slice(0, scopeEnd + 1) + diary + text.slice(scopeEnd + 1);
const closed =
  "- [x] (valid-no-repro) `parseInfraDiagramsSubscriptionFilterFromSearch` — whitespace subscription filter — **cheap-disproof 2026-12-03 seed hunt #57 (pass-11):** trim on parse.\n" +
  "- [x] (valid-no-repro) `infraDiagramsFilterHrefFromSearch` — `runId` patch vs snapshot switch — **cheap-disproof 2026-12-03 seed hunt #57 (pass-11):** run-scope strip + seed clear on snapshot change.\n" +
  "- [x] (valid-no-repro) `buildDiagramsWorkbenchHref` — omitted snapshot omits invalid mode — **cheap-disproof 2026-12-03 seed hunt #57 (pass-11):** invalid mode leaves search unchanged.\n" +
  "- [x] (valid-no-repro) `parseInfraDiagramsCloudResourceIdFromSearch` — seed alias vs dep neighborhood — **cheap-disproof 2026-12-03 seed hunt #57 (pass-11):** seed reconcile vs mode; cloud resource param standalone.\n" +
  "- [x] (valid-no-repro) `parseInfraDiagramsResourceIdDisclosureOpenFromSearch` — `no` token parity — **cheap-disproof 2026-12-03 seed hunt #57 (pass-11):** fail-closed disclosure parser.\n\n";
const reseed =
  "- [ ] (candidate) `InfraEvidenceInventoryPngExportHonesty` — stale snapshot id on PNG export — locus: export guard; input: render completes after snapshot picker move; wrong outcome: wrong diagram PNG; reachability: diagrams export (pass-11 reseed).\n" +
  "- [ ] (candidate) `InfraEvidenceSnapshotSealedManifestHashGuard` — sealed hash mismatch still renders preview — locus: sealed manifest gate; input: tampered snapshot envelope; wrong outcome: unlabeled stale render; reachability: diagrams API (pass-11 reseed).\n" +
  "- [ ] (candidate) `normalizeInfraEvidenceMermaidDisplay` — interior NBSP in node labels — locus: display normalize; input: pasted label drift; wrong outcome: duplicate node chrome; reachability: mermaid panel (pass-11 reseed).\n" +
  "- [ ] (candidate) `filterInfraEvidenceDiagramOutlineByPathHops` — hop filter with cleared seed — locus: outline path filter; input: dep seed cleared URL; wrong outcome: stale hop scope; reachability: outline panel (pass-11 reseed).\n" +
  "- [ ] (candidate) `DiagramsWorkbenchClient` — `deepLinkedSnapshotMissing` vs run-scoped audit params — locus: missing snapshot SSR; input: deep link missing snap + runId; wrong outcome: stale audit chips; reachability: bookmarked URL (pass-11 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `parseInfraDiagramsSubscriptionFilterFromSearch`");
const openEnd = text.indexOf("\n\n2026-12-02 seed hunt (seed-only dry #56");
if (openStart < 0 || openEnd < 0) throw new Error("open block");
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd + 2);
const metaOld =
  "- **id:** infra-evidence-diagrams\n- **status:** open\n- **impact:** medium\n- **aliases:** infra evidence diagrams; inventory mermaid; diagrams workbench\n- **paths:** archlucid-ui/src/lib/infra-evidence/; archlucid-ui/src/components/infra-evidence/; ArchLucid.Application/InfraEvidence/Mermaid/; ArchLucid.Api/Controllers/InfraEvidence/InfraEvidenceSnapshotsController.cs; archlucid-ui/src/app/(operator)/governance/infrastructure/diagrams/\n- **test-filter:** InfraEvidence\n- **hunts:** 3\n- **bugs-found:** 2\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-11-24\n- **last-bug:** 2026-11-24\n- **related-pd-tb:** none\n- **code-changed-since:** yes";
const metaNew = metaOld
  .replace("- **hunts:** 3\n", "- **hunts:** 4\n")
  .replace("- **consecutive-dry-hunts:** 0\n", "- **consecutive-dry-hunts:** 1\n")
  .replace("- **last-hunt:** 2026-11-24\n", "- **last-hunt:** 2026-12-03\n")
  .replace("- **code-changed-since:** yes", "- **code-changed-since:** no");
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 3,
    outcome: "dry",
    zoneId: "infra-evidence-diagrams",
    note: "infra-evidence-diagrams seed-only dry pass-11 15/15 InfraEvidenceMermaidModeParserTests",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
