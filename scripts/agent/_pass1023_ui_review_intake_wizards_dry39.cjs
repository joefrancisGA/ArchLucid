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
const guard = "2026-12-03 thorough hunt (dry pass-39):";
if (zoneSlice.includes(guard)) { console.log("already patched"); process.exit(0); }
const diary = guard + " automatic set-3 picker `ui-review-intake-wizards` (`shouldRotate: false`; reason: No low-yield streak; keep default picker choice.; zone **3/3** dry at pick — park eligible after this record). Attempted failing repro on five pass-38 `(candidate)` monitors — **valid-no-repro** `useNewRunWizardSteps` (`goToStepWithUrl` / `setStepIndexWithUrl` call `syncStepToUrl` on each resolved index; React batching leaving only the final step in the URL is intentional; hunt **#192** `searchParamsQueryStringForHrefWrite` family), **invalid** `useGuidedIntakeDraftAdmit.saveAndContinue` (does not call `setStep` or `refreshQuestions` — step advance only on `runAdmission` / `reviewAnswers` after `await refreshQuestions`), **valid-no-repro** `ReviewsNewPathSwitcher` (regression `clears orphan intakeStep when opening guided intake from the disclosure`; `reviewsNewPathHrefFromSearch` strips stale guided params), **valid-no-repro** `useFirstPilotIntakeWizard` (`resolveScopeGateOpenTransition` + popstate listener syncs ref/state; scope-gate URL hit 2026-10-29 family), **valid-no-repro** `NewRunWizardTemplateRestore` (restore is explicit accept; regression `reapplies policy-pack deeplink after wholesale session restore reset`; pass-37 accelerator ordering). Reseeded five pass-39 `(candidate)` rows below. Scoped vitest **blocked** (`OperatorQueryProvider` setup import). Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `useNewRunWizardSteps` — batched `goToStep` calls within one commit may emit only the final `step=` URL — **cheap-disproof 2026-12-03 thorough hunt dry pass-39:** synchronous URL sync per resolved step; intentional final-step URL.\n" +
  "- [x] (invalid) `useGuidedIntakeDraftAdmit` — `saveAndContinue` may advance `setStep` before `refreshQuestions` resolves — **cheap-disproof 2026-12-03 thorough hunt dry pass-39:** `saveAndContinue` local latch only; async advance paths await refresh.\n" +
  "- [x] (valid-no-repro) `ReviewsNewPathSwitcher` — return from embedded detailed wizard may preserve stale `intakeStep=` on guided path — **cheap-disproof 2026-12-03 thorough hunt dry pass-39:** path-switcher clears orphan `intakeStep`.\n" +
  "- [x] (valid-no-repro) `useFirstPilotIntakeWizard` — `scopeGateOpenRef` may skip URL clear when standards panel closes during popstate — **cheap-disproof 2026-12-03 thorough hunt dry pass-39:** popstate sync + scope-gate transition helper.\n" +
  "- [x] (valid-no-repro) `NewRunWizardTemplateRestore` — accepting session restore on step 2 may race `useNewRunWizardQueryPrefill` accelerator effect — **cheap-disproof 2026-12-03 thorough hunt dry pass-39:** policy reapply on restore reset regression.\n\n";
const reseed =
  "- [ ] (candidate) `useNewRunWizardMode` — embedded `path=detailed` mount may persist `mode=full` before `useSearchParams` catches soft navigation — locus: mode persist effect; input: toolbar query lag; wrong outcome: quick chrome on full wizard; reachability: path switcher embed (pass-39 reseed).\n" +
  "- [ ] (candidate) `useGuidedIntakeBriefForm` — dropping `example=` while `preset=` remains may skip starter apply if latch consumed early — locus: starter vs example ordering; input: example removed same mount; wrong outcome: empty brief; reachability: guided marketing deeplinks (pass-39 reseed).\n" +
  "- [ ] (candidate) `useNewRunWizardSubmit` — `recheckUnresolvedRun` may call `fail()` when pending evidence upload throws after `markResumed` — locus: recheck catch breadth; input: upload throws post-resume; wrong outcome: false failure UI; reachability: unresolved create handoff (pass-39 reseed).\n" +
  "- [ ] (candidate) `QuickFamilyWizardFlow` — path change mid-submit may leave creation progress card open — locus: submit vs navigation; input: route away during create; wrong outcome: stale progress; reachability: quick family wizard (pass-39 reseed).\n" +
  "- [ ] (candidate) `useGuidedIntakePriorRunPrefill` — `enabled: false` during fetch may discard in-flight prefill when `priorRunId` returns — locus: enabled flip during async load; input: source-architecture toggles mid-fetch; wrong outcome: empty prefill; reachability: guided `rerun=` + source architecture (pass-39 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `useNewRunWizardSteps` — batched", zidx);
const openEnd = text.indexOf("2026-12-02 thorough hunt (dry pass-36):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open");
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd);
const metaOld =
  "- **id:** ui-review-intake-wizards\n- **status:** open\n- **impact:** high\n- **paths:** archlucid-ui/src/app/(operator)/architecture/reviews/new/\n- **test-filter:** FullyQualifiedName~reviews/new\n- **consecutive-dry-hunts:** 3\n- **last-bug:** 2026-11-24\n- **code-changed-since:** no";
const metaNew = metaOld.replace("- **consecutive-dry-hunts:** 3\n", "- **consecutive-dry-hunts:** 4\n");
if (!zoneSlice.includes(metaOld)) throw new Error("meta");
const metaIdx = text.indexOf(metaOld, zidx);
if (metaIdx < 0 || metaIdx >= zend) throw new Error("meta bounds");
text = text.slice(0, metaIdx) + metaNew + text.slice(metaIdx + metaOld.length);
const summaryOld = "**Hunts:** 84 · **Bugs found:** 53 · **Consecutive dry hunts:** 3";
const summaryNew = "**Hunts:** 85 · **Bugs found:** 53 · **Consecutive dry hunts:** 4";
if (text.includes(summaryOld)) text = text.replace(summaryOld, summaryNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 3, outcome: "dry", zoneId: "ui-review-intake-wizards", note: "ui-review-intake-wizards dry pass-39 vitest blocked", paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
