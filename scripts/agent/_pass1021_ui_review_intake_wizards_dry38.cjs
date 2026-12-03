const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-review-intake-wizards\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const nextZone = text.indexOf("\n## Zone:", zidx + zoneMarker.length);
const zend = nextZone < 0 ? text.length : nextZone;
const zoneSlice = text.slice(zidx, zend);
const guard = "2026-12-03 thorough hunt (dry pass-38):";
if (zoneSlice.includes(guard)) { console.log("already patched"); process.exit(0); }
const diary = guard + " automatic set-3 picker `ui-review-intake-wizards` (`shouldRotate: false`; reason: No low-yield streak; keep default picker choice.). Attempted failing repro on five pass-37 `(candidate)` monitors — **valid-no-repro** `useGuidedIntakeWizard` (`pendingIntakeStepUrlSyncRef` re-arms on every step change; committed `step` drives `useEffect` URL write; intake-step-url regressions include soft-navigation write path); **valid-no-repro** `useNewRunWizardPendingEvidence` (`autoUploadOnCreate` effect returns while `inventoryPlatformDetectionPending`; regression `waits for inventory platform detection before auto-uploading pending evidence` + `auto-uploads after platform detection when a quick-start run id already exists`); **valid-no-repro** `useWizardSessionPersistence` (transient remote fetch sets `mayRestore` true — regression `restores a local draft when the remote draft fetch is temporarily unavailable`; 403 remains fail-closed); **valid-no-repro** `useGuidedIntakeDraftWorkflow` / `applyBranchDraft` (refresh failure surfaces `setSubmitError`; regression `reports branch clarification refresh failure instead of rejecting branch selection` — not silent empty clarifications); **valid-no-repro** `useNewRunWizardQueryPrefill` (`exampleTemplateAppliedIdRef` keys by template id; effect deps include `exampleTemplate` + `stepIndex`; hit 2026-11-23 second-example regression family). Reseeded five pass-38 `(candidate)` rows below. Scoped vitest monitor files **blocked** (`OperatorQueryProvider` import in vitest setup). Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `useGuidedIntakeWizard` — `pendingIntakeStepUrlSyncRef` may drop URL step sync when step changes cancel mid-flight — **cheap-disproof 2026-12-03 thorough hunt dry pass-38:** ref + step effect; regressions above.\n" +
  "- [x] (valid-no-repro) `useNewRunWizardPendingEvidence` — `autoUploadOnCreate` may fire inventory upload while platform detection still pending after run spawns — **cheap-disproof 2026-12-03 thorough hunt dry pass-38:** detection pending guard; regressions above.\n" +
  "- [x] (valid-no-repro) `useWizardSessionPersistence` — remote draft fetch failure may block local session restore prompt — **cheap-disproof 2026-12-03 thorough hunt dry pass-38:** transient `mayRestore`; local restore regression.\n" +
  "- [x] (valid-no-repro) `useGuidedIntakeDraftWorkflow` — branch draft apply may leave `pendingQuestions` stale when `refreshQuestions` rejects — **cheap-disproof 2026-12-03 thorough hunt dry pass-38:** submitError path; draft-create regression.\n" +
  "- [x] (invalid) `useNewRunWizardQueryPrefill` — `exampleTemplateAppliedIdRef` may skip second example when step index changes without remount — **cheap-disproof 2026-12-03 thorough hunt dry pass-38:** duplicate of 2026-11-23 proven id-latch family on full wizard step 2.\n\n";
const reseed =
  "- [ ] (candidate) `useNewRunWizardSteps` — batched `goToStep` calls within one commit may emit only the final `step=` URL — locus: step href effect; input: double advance before paint; wrong outcome: URL skips intermediate step; reachability: detailed wizard stepper (pass-38 reseed).\n" +
  "- [ ] (candidate) `useGuidedIntakeDraftAdmit` — `saveAndContinue` may advance `setStep` before `refreshQuestions` resolves — locus: admit async ordering; input: slow questions API; wrong outcome: confirm slide before clarifications load; reachability: guided admission flow (pass-38 reseed).\n" +
  "- [ ] (candidate) `ReviewsNewPathSwitcher` — return from embedded detailed wizard may preserve stale `intakeStep=` on guided path — locus: path href rewrite; input: guided intake with intakeStep then path=guided-intake; wrong outcome: wrong slide on return; reachability: more-ways path switcher (pass-38 reseed).\n" +
  "- [ ] (candidate) `useFirstPilotIntakeWizard` — `scopeGateOpenRef` may skip URL clear when standards panel closes during popstate — locus: scope gate transition; input: popstate while standards open; wrong outcome: stale scopeGate=; reachability: quick-start scope confirmation (pass-38 reseed).\n" +
  "- [ ] (candidate) `NewRunWizardTemplateRestore` — accepting session restore on step 2 may race `useNewRunWizardQueryPrefill` accelerator effect — locus: restore accept vs pack prefill; input: saved step 2 + accelerator= on URL; wrong outcome: pack fields missing after restore; reachability: template gallery + pack deeplink (pass-38 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `useGuidedIntakeWizard` — `pendingIntakeStepUrlSyncRef`", zidx);
const openEnd = text.indexOf("2026-12-02 thorough hunt (dry pass-36):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open");
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd);
const metaOld =
  "- **id:** ui-review-intake-wizards\n- **status:** open\n- **impact:** high\n- **paths:** archlucid-ui/src/app/(operator)/architecture/reviews/new/\n- **test-filter:** FullyQualifiedName~reviews/new\n- **consecutive-dry-hunts:** 2\n- **last-bug:** 2026-11-24\n- **code-changed-since:** yes";
const metaNew = metaOld
  .replace("- **consecutive-dry-hunts:** 2\n", "- **consecutive-dry-hunts:** 3\n")
  .replace("- **code-changed-since:** yes", "- **code-changed-since:** no");
if (!zoneSlice.includes(metaOld)) throw new Error("meta");
const metaIdx = text.indexOf(metaOld, zidx);
if (metaIdx < 0 || metaIdx >= zend) throw new Error("meta bounds");
text = text.slice(0, metaIdx) + metaNew + text.slice(metaIdx + metaOld.length);
const summaryOld = "**Hunts:** 83 · **Bugs found:** 53 · **Consecutive dry hunts:** 0";
const summaryNew = "**Hunts:** 84 · **Bugs found:** 53 · **Consecutive dry hunts:** 3";
if (text.includes(summaryOld)) text = text.replace(summaryOld, summaryNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-review-intake-wizards", note: "ui-review-intake-wizards dry pass-38 vitest blocked", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
