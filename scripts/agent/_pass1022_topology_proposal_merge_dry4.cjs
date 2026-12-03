const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: topology-proposal-merge\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const nextZone = text.indexOf("\n## Zone:", zidx + zoneMarker.length);
const zend = nextZone < 0 ? text.length : nextZone;
const zoneSlice = text.slice(zidx, zend);
const guard = "2026-12-03 thorough hunt (dry, hunt 4):";
if (zoneSlice.includes(guard)) { console.log("already patched"); process.exit(0); }
const diary = guard + " no rotation (`shouldRotate: false`; streak on `topology-proposal-merge` is **2× dry**, not **3×**.; `architecture-recommendation` **parked**). Picker **`topology-proposal-merge`** (**5** open pass-#3 reseed monitors; picker `seedHunt` scoring artifact). Cheap-disproof closed all five — **valid-no-repro** `FollowEndpointAliasChain` (`visited` set breaks cycles/self-loops; regressions `MapRelationships_resolves_relationship_when_declared_aliases_chain_through_four_hops` / canonical ARM terminal), **valid-no-repro** `CanonicalizeConsensusRelationshipEndpoint` (shared `NormalizeManifestEndpointIdentity`; regressions `Merge_intersects_relationships_when_endpoint_contains_zero_width_format_character`; prune keys share normalization — dry hunt 3), **valid-no-repro** `FilterValidatedProposals` partial-graph overlay (`allowTopologyExtension` + two-pass registration; `WithMergedTopologyProposals_materializes_greenfield_edges_when_compliance_declares_endpoints_and_relationship` family), **valid-no-repro** `AddTerraformLeafResourceAddressKeys` (intentional leaf + stripped registration; resolve path keeps `TryResolveStrippedTerraformInstanceKey` indexed guard), **valid-no-repro** `AppendUniqueEdges` (directed-key dedupe contract; `WithMergedTopologyProposals_does_not_duplicate_edges_when_proposal_lists_identical_relationship_twice`). Reseeded five pass-#4 monitors. Scoped filter **1650/1651** @ local (`RunAnalyzers=false`; 1 pre-existing `MapRelationships_does_not_override_graph_resolution_with_conflicting_endpoint_alias`). Zone consecutive dry **3/3** (park eligible). No production code changed. Private beta: n/a.\n\n";
const insertAt = text.indexOf("2026-12-03 thorough hunt (dry, hunt 3):", zidx);
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const closed =
  "- [x] (valid-no-repro) `TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain` — cyclic alias map may loop before cap — **cheap-disproof 2026-12-03 thorough hunt (dry 4):** visited guard; alias chain regressions.\n" +
  "- [x] (valid-no-repro) `TopologyProposalConsensusMerger.CanonicalizeConsensusRelationshipEndpoint` — dual-model rename with interior format char may diverge from prune keys — **cheap-disproof 2026-12-03 thorough hunt (dry 4):** manifest identity + consensus regressions.\n" +
  "- [x] (valid-no-repro) `AgentTopologyProposalMergeGate.FilterValidatedProposals` — overlay node after non-empty graph may skip inventoried endpoint check — **cheap-disproof 2026-12-03 thorough hunt (dry 4):** overlay/greenfield regression family.\n" +
  "- [x] (valid-no-repro) `TopologyProposalTerraformSourceIdHeuristics.AddTerraformLeafResourceAddressKeys` — leaf key without instance index may over-index unindexed roots — **cheap-disproof 2026-12-03 thorough hunt (dry 4):** intentional alias keys + indexed resolve guard.\n" +
  "- [x] (valid-no-repro) `TopologyProposalRelationshipEndpointIndex.AppendUniqueEdges` — symmetric duplicate key may drop directed disagreement edge — **cheap-disproof 2026-12-03 thorough hunt (dry 4):** directed dedupe contract; duplicate edge regressions.\n\n";
const reseed =
  "- [ ] (candidate) `TopologyProposalRelationshipEdgeMapper.ResolveAliasChainTerminal` — terminal hop self-alias may stop before ARM canonicalization — locus: post-chain ARM resolve; input: alias maps to same trimmed key; wrong outcome: unresolved edge; reachability: rename + ARM inventory (pass-4 reseed).\n" +
  "- [ ] (candidate) `AgentTopologyProposalMergeGate.SanitizeProposal` — overlay service may pass validation when endpoint keys land only on second pass — locus: accumulatedEndpointKeys ordering; input: multi-agent batch partial graph; wrong outcome: unindexed overlay service; reachability: topology merge gate (pass-4 reseed).\n" +
  "- [ ] (candidate) `TopologyProposalConsensusMerger.PruneRelationshipsToDeclaredEndpoints` — combined-service prune keys may omit manifest rename for datastore-only endpoint — locus: CollectPruneEndpointKeys datastore loop; input: rename on datastore relationship; wrong outcome: prune drop; reachability: dual-model prune (pass-4 reseed).\n" +
  "- [ ] (candidate) `TopologyProposalTerraformSourceIdHeuristics.AddInstanceStrippedResourceAddressKey` — stripped root alias may register when indexed sibling exists but graph lists only root — locus: leaf registration without indexed guard; input: for_each count=2 one node; wrong outcome: wrong bind; reachability: terraform leaf heuristics (pass-4 reseed).\n" +
  "- [ ] (candidate) `AgentTopologyProposalGraphMerge.WithMergedTopologyProposals` — parallel proposals with reversed relationship orientation may drop disagreement edge — locus: batch edge merge; input: A→B and B→A same type; wrong outcome: single edge only; reachability: multi-proposal graph merge (pass-4 reseed).\n\n";
const openStart = text.indexOf("- [ ] (candidate) `TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain`", zidx);
const openEnd = text.indexOf("2026-11-17 seed hunt (seed→hit):", openStart);
if (openStart < 0 || openEnd < 0) throw new Error("open");
text = text.slice(0, openStart) + closed + reseed + text.slice(openEnd);
const metaOld =
  "- **status:** open\n- **impact:** medium\n- **aliases:** topology merge; merge gate; graph merge\n- **paths:** ArchLucid.Application/Runs/Orchestration/AgentTopologyProposalMergeGate.cs; ArchLucid.Application/Runs/Orchestration/AgentTopologyProposalGraphMerge.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.RelationshipValidation.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalTerraformSourceIdHeuristics.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalConsensusMerger.cs\n- **test-filter:** FullyQualifiedName~AgentTopologyProposalMergeGateTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests|FullyQualifiedName~TopologyProposalRelationshipEndpointIndexTests|FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests\n- **hunts:** 3\n- **last-hunt:** 2026-12-03\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 2\n- **last-bug:** 2026-12-03\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew = metaOld
  .replace("- **hunts:** 3\n", "- **hunts:** 4\n")
  .replace("- **consecutive-dry-hunts:** 2\n", "- **consecutive-dry-hunts:** 3\n");
if (!zoneSlice.includes(metaOld)) throw new Error("meta");
const metaIdx = text.indexOf(metaOld, zidx);
if (metaIdx < 0 || metaIdx >= zend) throw new Error("meta bounds");
text = text.slice(0, metaIdx) + metaNew + text.slice(metaIdx + metaOld.length);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "topology-proposal-merge", note: "topology-proposal-merge dry hunt 4 1650/1651", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
