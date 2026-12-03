const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: topology-proposal-merge\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 3):";
if (text.indexOf(guard, zidx) >= 0) { console.log("already patched"); process.exit(0); }
const diary =
  guard +
  " no rotation (`shouldRotate: false`; streak on `architecture-recommendation` is **1× dry**, not **3×**.; `architecture-recommendation` **parked** at **3/3** dry). Picker **`topology-proposal-merge`** (`seedHunt: true`; **5** open pass-#2 reseed monitors). Cheap-disproof closed all five — **valid-no-repro** stripped-instance indexed guard (same `!indexedTerraformEndpointIdentities.Contains` gate; pass-#1 family), **valid-no-repro** `CollectPruneEndpointKeys` trailing-slash aliases (`AddManifestServiceEndpointKeys` / ARM normalization on combined services), **valid-no-repro** `greenfieldGraph` / partial inventory overlay (`allowTopologyExtension` + greenfield materialize regressions; prior lane C), **invalid** synthetic stripped-key monitor (duplicate of indexed-guard family on `PreferCategorizedSyntheticAlias`), **invalid** `FilterKnownRelationships` NBSP controls (`SanitizeRequiredControlEntries` → `NormalizeKey` collapses whitespace). Reseeded five pass-#3 monitors. Scoped filter **1650/1651** @ `f65e4c533d` (`RunAnalyzers=false`; 1 pre-existing edge-mapper failure on local tree). Zone consecutive dry **2/3**. No production code changed. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-12-03 thorough hunt (dry, hunt 2):", zidx);
if (insertAt < 0) throw new Error("anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `TopologyProposalRelationshipEdgeMapper.TryResolveStrippedTerraformInstanceKey` — stripped indexed guard — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** indexed set guard.\n" +
  "- [x] (valid-no-repro) `TopologyProposalConsensusMerger.PruneRelationshipsToDeclaredEndpoints` — ARM trailing-slash on secondary endpoint — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** `AddManifestServiceEndpointKeys` normalization.\n" +
  "- [x] (valid-no-repro) `AgentTopologyProposalGraphMerge.WithMergedTopologyProposals` — `greenfieldGraph` latch on partial graph — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** intentional overlay extension regressions.\n" +
  "- [x] (invalid) `TopologyProposalTerraformSourceIdHeuristics.PreferCategorizedSyntheticAlias` — stripped indexed collapse — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** duplicate monitor; category heuristics.\n" +
  "- [x] (invalid) `AgentTopologyProposalMergeGate.FilterKnownRelationships` — NBSP required-control dedupe — **cheap-disproof 2026-12-03 thorough hunt (dry 3):** `NormalizeKey` on sanitize path.\n\n";
const reseed =
  "- [ ] (candidate) `TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain` — cyclic alias map may loop before cap — locus: alias chain walk; input: mutual aliases; wrong outcome: wrong terminal node; reachability: relationship map (pass-3 reseed).\n" +
  "- [ ] (candidate) `TopologyProposalConsensusMerger.CanonicalizeConsensusRelationshipEndpoint` — dual-model rename with interior format char may diverge from prune keys — locus: consensus canonicalize; input: format glyph in rename; wrong outcome: prune drop; reachability: dual-model merge (pass-3 reseed).\n" +
  "- [ ] (candidate) `AgentTopologyProposalMergeGate.FilterValidatedProposals` — overlay node after non-empty graph may skip inventoried endpoint check — locus: validation gate; input: partial graph batch; wrong outcome: unguarded service; reachability: topology agent overlay (pass-3 reseed).\n" +
  "- [ ] (candidate) `TopologyProposalTerraformSourceIdHeuristics.AddTerraformLeafResourceAddressKeys` — leaf key without instance index may over-index unindexed roots — locus: leaf alias registration; input: root + indexed siblings; wrong outcome: wrong bind; reachability: terraform inventory (pass-3 reseed).\n" +
  "- [ ] (candidate) `TopologyProposalRelationshipEndpointIndex.AppendUniqueEdges` — symmetric duplicate key may drop directed disagreement edge — locus: edge dedupe; input: reversed duplicate relationships; wrong outcome: missing disagreement; reachability: graph merge batch (pass-3 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `TopologyProposalRelationshipEdgeMapper.TryResolveStrippedTerraformInstanceKey` — stripped indexed", zidx);
const openEnd = text.indexOf("2026-11-17 seed hunt (seed→hit):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open");
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd);
const metaOld =
  "- **status:** open\n- **impact:** medium\n- **aliases:** topology merge; merge gate; graph merge\n- **paths:** ArchLucid.Application/Runs/Orchestration/AgentTopologyProposalMergeGate.cs; ArchLucid.Application/Runs/Orchestration/AgentTopologyProposalGraphMerge.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.RelationshipValidation.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalTerraformSourceIdHeuristics.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalConsensusMerger.cs\n- **test-filter:** FullyQualifiedName~AgentTopologyProposalMergeGateTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests|FullyQualifiedName~TopologyProposalRelationshipEndpointIndexTests|FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests\n- **hunts:** 2\n- **last-hunt:** 2026-12-03\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 1\n- **last-bug:** 2026-12-03\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew = metaOld
  .replace("- **hunts:** 2\n", "- **hunts:** 3\n")
  .replace("- **consecutive-dry-hunts:** 1\n", "- **consecutive-dry-hunts:** 2\n");
if (!text.includes(metaOld)) throw new Error("meta");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "topology-proposal-merge", note: "topology-proposal-merge dry hunt 3 1650/1651", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
