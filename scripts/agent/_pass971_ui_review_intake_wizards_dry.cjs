const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: ui-review-intake-wizards\n\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const diary = "2026-12-02 thorough hunt (dry pass-36): automatic set-3 picker `ui-review-intake-wizards` (`shouldRotate: false`; reason: No low-yield streak; keep default picker choice.). Attempted failing repro on five pass-35 `(candidate)` monitors — **valid-no-repro** `useGuidedIntakePriorRunPrefill` enabled flip clears attachment names then reloads on re-enable (`loads prior-package prefill again when enabled becomes true after source-architecture suppression`; hit 2026-11-04 pass 2; cheap-disproof 2026-11-23 attachment clear intentional); **valid-no-repro** `useNewRunWizardMode` transient `mode=full` blocking committed-manifest probe (`re-applies committed-manifest probe after transient mode=full URL is cleared`; proven 2026-11-24); **valid-no-repro** `ReviewsNewPathSwitcher` stale `step=` on guided return (`reviewsNewPathHrefFromSearch` deletes `step` when `path !== detailed`; path-switcher regression clears stale detailed wizard query params); **valid-no-repro** `useGuidedIntakeBriefForm` example latch blocking preset after example drops (`applies the starter preset after the example template leaves the guided intake URL`; proven 2026-11-23); **valid-no-repro** `useNewRunWizardQueryPrefill` deferred preset after accelerator clear (`does not apply preset when accelerator is cleared after accelerator prefill on the same mount`; proven 2026-11-24). Reseeded five pass-36 `(candidate)` rows below. Scoped vitest pass-35 monitor files **66 not executed** — local vitest blocked (`@/components/ui/tooltip` alias resolution in setup). Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-12-01 thorough hunt (hit): automatic set-3 picker ui-review-intake-wizards", zidx);
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const startNeedle = "- [ ] (candidate) `useGuidedIntakePriorRunPrefill`";
const endNeedle = "pass-35 reseed.\n2026-12-01 seed hunt";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("block bounds missing: " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`useGuidedIntakePriorRunPrefill\` — \`enabled\` flip may drop prior attachment chips while \`priorRunId\` unchanged — **cheap-disproof 2026-12-02 thorough hunt dry pass-36:** intentional clear + reload; regressions above; pass-35 reseed recycled.
- [x] (valid-no-repro) \`useNewRunWizardMode\` — transient \`mode=full\` may block committed-manifest probe after URL clears — **cheap-disproof 2026-12-02 thorough hunt dry pass-36:** proven 2026-11-24; regression above.
- [x] (valid-no-repro) \`ReviewsNewPathSwitcher\` — embedded guided return may leave stale detailed wizard query params — **cheap-disproof 2026-12-02 thorough hunt dry pass-36:** \`reviewsNewPathHrefFromSearch\`; path-switcher regression.
- [x] (valid-no-repro) \`useGuidedIntakeBriefForm\` — example module id set may block same preset after example drops — **cheap-disproof 2026-12-02 thorough hunt dry pass-36:** proven 2026-11-23; regression above.
- [x] (valid-no-repro) \`useNewRunWizardQueryPrefill\` — accelerator cleared after preset may still wipe pack fields — **cheap-disproof 2026-12-02 thorough hunt dry pass-36:** proven 2026-11-24; regression above.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`useGuidedIntakeDraftCreate\` — \`creationInitStartedRef\` may block create-architecture init after toggling create flow off without remount — locus: create flow effect; input: leave and return create path on same mount; wrong outcome: init never reruns; reachability: working architecture creation intake; pass-36 reseed.
- [ ] (candidate) \`useNewRunWizardPendingEvidence\` — inventory platform detection may resume against a stale \`runId\` after quick-start path switch — locus: detection generation vs \`runId\`; input: path switch mid ZIP parse; wrong outcome: wrong platform or stuck uploading; reachability: quick start evidence auto-upload; pass-36 reseed.
- [ ] (candidate) \`useGuidedIntakeWizard\` — \`intakeStep=2\` confirm bookmark may show confirm slide while actor set empty — locus: confirm-step guard; input: bookmarked confirm URL without actors; wrong outcome: submit enabled falsely; reachability: guided intake confirm deeplinks; pass-36 reseed.
- [ ] (candidate) \`NewRunWizardTemplateRestore\` — session restore accept may run before accelerator pack prefill on same mount — locus: restore vs query-prefill ordering; input: saved session + accelerator= on URL; wrong outcome: pack fields missing; reachability: detailed wizard resume + pack links; pass-36 reseed.
- [ ] (candidate) \`useNewRunWizardTrackStream\` — run summary polling may stay enabled after embedded detailed wizard unmounts — locus: track stream effect cleanup; input: spawn run on path=detailed then switch to quick-review; wrong outcome: background EventSource leak; reachability: path switcher embedded full wizard; pass-36 reseed.

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
text = text.replace(
  /- \*\*id:\*\* ui-review-intake-wizards\n- \*\*status:\*\* open\n- \*\*impact:\*\* high[\s\S]*?- \*\*hunts:\*\* 10\n- \*\*bugs-found:\*\* 9\n- \*\*consecutive-dry-hunts:\*\* 0\n- \*\*last-hunt:\*\* 2026-11-24/,
  (block) =>
    block
      .replace("- **hunts:** 10", "- **hunts:** 11")
      .replace("- **consecutive-dry-hunts:** 0", "- **consecutive-dry-hunts:** 1")
      .replace("- **last-hunt:** 2026-11-24", "- **last-hunt:** 2026-12-02"),
);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl";
const line = JSON.stringify({
  at: new Date().toISOString(),
  set: 3,
  outcome: "dry",
  zoneId: "ui-review-intake-wizards",
  note: "thorough dry pass-36 ui-review-intake-wizards",
  paths: ["docs/library/AL_BUG_HUNT_LEDGER_3.md", "docs/library/AL_BUG_HUNT_RUN_LOG_3.jsonl"],
}) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
