const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-review-intake-wizards\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-02 thorough hunt (dry pass-37): automatic set-3 picker";
if (text.indexOf(guard, zidx, 12000) >= 0) { console.log("already patched"); process.exit(0); }
const diary = `${guard} \`ui-review-intake-wizards\` (\`shouldRotate: false\`; reason: No low-yield streak; keep default picker choice.). Attempted failing repro on five pass-36 \`(candidate)\` monitors — **valid-no-repro** \`useGuidedIntakeDraftCreate\` create-init latch resets when \`isCreateArchitectureFlow\` is false (hit 2026-12-01 + regression \`initializeArchitectureCreation\` called twice after toggle without remount); **valid-no-repro** \`useNewRunWizardPendingEvidence\` (\`inventoryPlatformDetectionGenerationRef\` ignores stale ZIP classification; \`runId\` clear bumps upload generation and idle chrome — \`clears uploading chrome when runId is cleared during an in-flight upload\`); **valid-no-repro** \`useGuidedIntakeWizard\` (\`rewrites intakeStep=2 to clarifications when confirm slide prerequisites are missing\`; \`canSubmit\` requires \`draftId\` + clarifications persisted); **valid-no-repro** \`NewRunWizardTemplateRestore\` + \`useNewRunWizardQueryPrefill\` (accelerator effect runs on mount; wholesale restore \`reset\` reapplies policy via \`restoreWizardFormWithDeeplinkPolicy\`; regression \`reapplies policy-pack deeplink after wholesale session restore reset\`); **valid-no-repro** \`useNewRunWizardTrackStream\` (\`useRunSummaryStream\` disables when \`enabled: false\` / unmount cleans up EventSource; regression \`disables summary polling when wizard switches from quick to full before the track step\`). Reseeded five pass-37 \`(candidate)\` rows below. Scoped vitest monitor files **0 executed** — local vitest blocked (\`@/components/ui/tooltip\` alias resolution in setup). Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-12-02 thorough hunt (dry pass-36): automatic set-3 picker", zidx);
if (insertAt < 0) throw new Error("insert anchor missing");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `useGuidedIntakeDraftCreate` — `creationInitStartedRef` may block create-architecture init after toggling create flow off without remount";
const endNeedle = "2026-12-01 thorough hunt (hit): automatic set-3 picker ui-review-intake-wizards";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("block bounds missing: " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`useGuidedIntakeDraftCreate\` — \`creationInitStartedRef\` may block create-architecture init after toggling create flow off without remount — **cheap-disproof 2026-12-02 thorough hunt dry pass-37:** latch reset when create flow off; regression above; hit 2026-12-01.
- [x] (valid-no-repro) \`useNewRunWizardPendingEvidence\` — inventory platform detection may resume against a stale \`runId\` after quick-start path switch — **cheap-disproof 2026-12-02 thorough hunt dry pass-37:** detection generation + runId-abandon upload idle regressions.
- [x] (valid-no-repro) \`useGuidedIntakeWizard\` — \`intakeStep=2\` confirm bookmark may show confirm slide while actor set empty — **cheap-disproof 2026-12-02 thorough hunt dry pass-37:** step-2 bookmark rewrite + \`canSubmit\` gates.
- [x] (valid-no-repro) \`NewRunWizardTemplateRestore\` — session restore accept may run before accelerator pack prefill on same mount — **cheap-disproof 2026-12-02 thorough hunt dry pass-37:** async restore prompt vs synchronous accelerator prefill; policy reapply on restore reset.
- [x] (valid-no-repro) \`useNewRunWizardTrackStream\` — run summary polling may stay enabled after embedded detailed wizard unmounts — **cheap-disproof 2026-12-02 thorough hunt dry pass-37:** \`enabled\` gate + stream cleanup; mode-switch regression.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`useGuidedIntakeWizard\` — \`pendingIntakeStepUrlSyncRef\` may drop URL step sync when step changes cancel mid-flight — locus: intakeStep href write; input: rapid step back-forward without popstate; wrong outcome: URL lags wizard step; reachability: guided intake browser back; pass-37 reseed.
- [ ] (candidate) \`useNewRunWizardPendingEvidence\` — \`autoUploadOnCreate\` may fire inventory upload while platform detection still pending after run spawns — locus: upload effect vs \`inventoryPlatformDetectionPending\`; input: ZIP selected then immediate submit on quick start; wrong outcome: upload skipped or stuck idle; reachability: quick-start evidence handoff; pass-37 reseed.
- [ ] (candidate) \`useWizardSessionPersistence\` — remote draft fetch failure may block local session restore prompt — locus: \`mayRestore\` transient gate; input: offline remote draft with local snapshot; wrong outcome: operator loses resume choice; reachability: detailed wizard session restore; pass-37 reseed.
- [ ] (candidate) \`useGuidedIntakeDraftWorkflow\` — branch draft apply may leave \`pendingQuestions\` stale when \`refreshQuestions\` rejects — locus: \`applyBranchDraft\` catch; input: admitted branch with questions API 503; wrong outcome: confirm slide with empty clarifications; reachability: architecture branch picker; pass-37 reseed.
- [ ] (candidate) \`useNewRunWizardQueryPrefill\` — \`exampleTemplateAppliedIdRef\` may skip second example when step index changes without remount — locus: example template effect vs stepIndex; input: example= changes while on step 2; wrong outcome: stale example brief; reachability: marketing example deep links on full wizard; pass-37 reseed.

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*id:\*\* ui-review-intake-wizards\n- \*\*status:\*\* open\n- \*\*impact:\*\* high[\s\S]*?- \*\*hunts:\*\* 11\n- \*\*bugs-found:\*\* 9\n- \*\*consecutive-dry-hunts:\*\* [0-9]+\n- \*\*last-hunt:\*\* 2026-12-02/,
  (block) => block.replace(/- \*\*hunts:\*\* \d+/, "- **hunts:** 12").replace(/- \*\*consecutive-dry-hunts:\*\* \d+/, "- **consecutive-dry-hunts:** 2"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-review-intake-wizards", note: "thorough dry pass-37 ui-review-intake-wizards", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
