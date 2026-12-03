const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: decisioning\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const nextZone = text.indexOf("\n## Zone:", zidx + zoneMarker.length);
const zend = nextZone < 0 ? text.length : nextZone;
const zoneSlice = text.slice(zidx, zend);
const guard = "2026-12-03 thorough hunt (dry, pass-11):";
if (zoneSlice.includes(guard)) { console.log("already patched"); process.exit(0); }
const diary = guard + " automatic set-1 picker **`decisioning`** (`shouldRotate: false`; reason: No low-yield streak; keep default picker choice.; **`topology-proposal-merge` parked** at **3/3** dry). Attempted failing repro on five pass-#10 `(candidate)` monitors — **valid-no-repro** `FindingSnapshotConfluentMerger.PreserveMuteFromPartition` (`FirstOrDefault` any muted member sets `primary.IsMuted`; regression `Merge_preserves_mute_when_incoming_payload_matches_muted_primary`), **valid-no-repro** `PolicyPackCategoryCoverageValidator.GetMissingEngineTypeViolations` (`context.SuccessfulEngineTypes` only — regression `ExecuteAsync_adds_engine_failure_when_required_engine_type_did_not_succeed`; withheld merge drops ≠ success), **valid-no-repro** `RuleBasedDecisionEngine.DecideAsync` Fnd116 (`Equal_precedence_competing_members_cannot_reach_decision_rules` — `rules.VerifyNoOtherCalls()`; export block `unresolved_evidence_conflict`), **valid-no-repro** `FindingCorrelationKeyV2.TryBuild` / `TryRebuildCanonicalKeyFromLegacy` (`ToLowerInvariant` on policy rule id; `MixedVersions_RebuildFromEachOwnLegacyProfileAndTrustedSource`), **valid-no-repro** `FindingInsightDensityGateApplicator.ApplyToFindings` (peer batch scoring only; hop penalties gated on `candidate.ImpactHopCount` in `DeterministicInsightDensityGate` — not empty-graph bypass). Reseeded five pass-#11 monitors. Scoped decisioning merge/gate filter **12/12**; correlation rebuild tests in `CanonicalFindingCorrelationKeyTests`. No production code changed. Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `FindingSnapshotConfluentMerger.PreserveMuteFromPartition` — muted non-primary member dropped when payload-equal partition keeps primary only — **cheap-disproof 2026-12-03 thorough hunt dry pass-11:** any-member mute carry; merger regression.\n" +
  "- [x] (valid-no-repro) `PolicyPackCategoryCoverageValidator.GetMissingEngineTypeViolations` — withheld-only engine types not counted toward pack coverage — **cheap-disproof 2026-12-03 thorough hunt dry pass-11:** `SuccessfulEngineTypes` contract; stage regression.\n" +
  "- [x] (valid-no-repro) `RuleBasedDecisionEngine.DecideAsync` — equal-precedence merge conflicts without intake trail still consult rules — **cheap-disproof 2026-12-03 thorough hunt dry pass-11:** Fnd116 regressions; fail-closed before rules.\n" +
  "- [x] (valid-no-repro) `FindingCorrelationKeyV2.TryBuild` — canonical rebuild diverges when legacy policy id casing differs from merge key — **cheap-disproof 2026-12-03 thorough hunt dry pass-11:** lowercase normalization + rebuild tests.\n" +
  "- [x] (valid-no-repro) `FindingInsightDensityGateApplicator.ApplyToFindings` — zero-graph snapshot still scores findings without hop budget guard — **cheap-disproof 2026-12-03 thorough hunt dry pass-11:** gate scoring contract; hop optional in deterministic gate.\n\n";
const reseed =
  "- [ ] (candidate) `FindingSnapshotConfluentMerger.SelectPrimary` — lowest `EngineType` primary may drop muted member's `MuteReason` when payloads differ — locus: conflict partition; input: muted non-primary + payload mismatch; wrong outcome: unmuted primary; reachability: merge conflict triage (pass-11 reseed).\n" +
  "- [ ] (candidate) `PolicyPackCategoryCoverageValidator.GetMissingCategoryViolations` — deduped findings after merge may omit category signal when only conflict rows remain — locus: category scan on merged list; input: all findings withheld as conflicts; wrong outcome: false category gap; reachability: merge+gate (pass-11 reseed).\n" +
  "- [ ] (candidate) `FindingMergeConflictTriageRetention.Apply` — muted merge-conflict checklist row may survive export gate when checklist stale — locus: triage retention filter; input: muted conflict + incomplete coverage; wrong outcome: export blocked inconsistently; reachability: career artifact path (pass-11 reseed).\n" +
  "- [ ] (candidate) `FindingSnapshotMergeKey.FromFinding` — fuzzy key without `PolicyRuleId` may collide across engines with same title different rationale — locus: V1 fuzzy fallback; input: payload-equal title/category only; wrong outcome: wrong join; reachability: merge partition (pass-11 reseed).\n" +
  "- [ ] (candidate) `InsightDensityGateScoringFactory.CreateScoringGate` — graph-less snapshot may still build hop-aware gate without disabling hop penalties — locus: factory with empty `GraphSnapshot`; input: topology engine cites hop count; wrong outcome: over-penalize; reachability: merge gate path (pass-11 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `FindingSnapshotConfluentMerger.PreserveMuteFromPartition`", zidx);
const openEnd = text.indexOf("\n\n2026-11-17 seed hunt #8 (seed→hit):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open " + openStart + " " + openEnd);
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd + 2);
const metaOld =
  "- **id:** decisioning\n- **status:** open\n- **impact:** medium\n- **aliases:** decisioning engine; findings merge; advisory alerts\n- **paths:** ArchLucid.Decisioning/\n- **test-filter:** FullyQualifiedName~Decisioning|FullyQualifiedName~FindingsMerge\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew = metaOld
  .replace("- **hunts:** 1\n", "- **hunts:** 2\n")
  .replace("- **consecutive-dry-hunts:** 0\n", "- **consecutive-dry-hunts:** 1\n");
if (!zoneSlice.includes(metaOld)) throw new Error("meta");
const metaIdx = text.indexOf(metaOld, zidx);
if (metaIdx < 0 || metaIdx >= zend) throw new Error("meta bounds");
text = text.slice(0, metaIdx) + metaNew + text.slice(metaIdx + metaOld.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "decisioning", note: "decisioning dry pass-11 12/12 scoped", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
