const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass999_arm_terraform_source_ids_dry1.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: arm-terraform-source-ids\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 1):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) {
  console.log("already patched");
  process.exit(0);
}
const diary =
  "2026-12-03 thorough hunt (dry, hunt 1): no rotation (`shouldRotate: false`; streak on `arm-terraform-source-ids` is **1× seed-only**, not **3×**.). Picker **`arm-terraform-source-ids`** (`seedHunt: true`; five `(candidate)` rows from **2026-12-03** seed-only). Cheap-disproof closed all five — **valid-no-repro** ARM declared alias unresolved typo id (`AddArmResourceIdResolutionAliases` + `AddResolutionAlias` \`TryAdd\`; `MapRelationships_does_not_override_graph_resolution_with_conflicting_endpoint_alias`, trailing-slash ARM alias family), **valid-no-repro** multi-hop alias chain (`FollowEndpointAliasChain` visited-set + `MapRelationships_skips_relationship_when_source_endpoint_is_unresolved`), **valid-no-repro** ARM terminal remap (`MapRelationships_resolves_when_declared_alias_chain_ends_at_canonical_arm_resource_id`), **invalid** canonical Terraform \`TryAdd\` after raw override (`MapRelationships_resolves_unquoted_for_each_endpoint_when_declared_alias_key_uses_quoted_instance_key`), **invalid** shared-leaf resurrection after \`Remove\` (`MapRelationships_emits_edges_for_each_module_when_relationship_uses_shared_leaf_terraform_address` / `MapRelationships_does_not_bind_unmatched_module_address_to_first_shared_leaf`). Reseeded five follow-on `(candidate)` rows. Scoped **1017/1017** @ `acd25392d8` (`RunAnalyzers=false`). No production code changed. **This dry is 1/3** on `arm-terraform-source-ids` in the run log. Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const candOld = `- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — ARM declared alias via \`AddArmResourceIdResolutionAliases\` may overwrite normalized ARM label keys when alias target is unresolved node id — locus: ARM alias branch; input: label = ARM path, alias target = typo id; wrong outcome: dropped edge; reachability: manifest rename ARM (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain\` — multi-hop alias ending at unresolved synthetic id may poison \`ResolveEndpointNodeIds\` — locus: alias chain walk; input: api→svc-missing→ds-1 chain; wrong outcome: empty resolve; reachability: declared rename dictionary (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.ResolveAliasChainTerminal\` — ARM terminal remaps through \`NormalizeArmResourceId\` to non-inventory substring — locus: ARM terminal branch; input: subscription-relative typo; wrong outcome: wrong node id string; reachability: dual ARM/consensus keys (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.TryResolveNodeId\` — canonical Terraform key alias registered with \`TryAdd\` after force override on raw key only — locus: canonical terraform alias register; input: quoted vs unquoted for_each keys; wrong outcome: partial override; reachability: for_each alias family (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — shared leaf removal then declared alias \`TryAdd\` may resurrect ambiguous leaf key — locus: post-alias shared-leaf \`Remove\`; input: shared \`azurerm_*.name\` + stale alias; wrong outcome: first-module bind; reachability: multi-module leaf fan-out (reseed).`;
const candNew = `- [x] (valid-no-repro) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — ARM alias unresolved target — **cheap-disproof 2026-12-03 thorough hunt (dry 1):** ARM + conflicting-alias regressions.
- [x] (valid-no-repro) \`TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain\` — multi-hop unresolved synthetic — **cheap-disproof 2026-12-03 thorough hunt (dry 1):** cycle guard + skip-unresolved regressions.
- [x] (valid-no-repro) \`TopologyProposalRelationshipEdgeMapper.ResolveAliasChainTerminal\` — ARM terminal typo — **cheap-disproof 2026-12-03 thorough hunt (dry 1):** alias-chain ARM terminal regression.
- [x] (invalid) \`TopologyProposalRelationshipEdgeMapper.TryResolveNodeId\` — canonical \`TryAdd\` partial override — **cheap-disproof 2026-12-03 thorough hunt (dry 1):** quoted/unquoted for_each regression.
- [x] (invalid) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — shared leaf resurrection — **cheap-disproof 2026-12-03 thorough hunt (dry 1):** multi-module fan-out regressions.

`;
const start = text.indexOf(candOld, zidx);
if (start < 0) throw new Error("candidates missing");
text = text.slice(0, start) + candNew + text.slice(start + candOld.length);
const reseed = `- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.TryResolveStrippedTerraformInstanceKey\` — stripped indexed guard may collapse distinct \`for_each\` instances when only one is inventoried — locus: indexed vs unindexed sets; input: count=2 with one graph node; wrong outcome: wrong instance bind; reachability: partial inventory (pass-2 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.RememberIndexedDataSourceRoot\` — ambiguous data-root list may omit managed fan-out when unique map already claimed root — locus: data-source root bookkeeping; input: indexed data + managed sibling; wrong outcome: edge to data not managed; reachability: data-source root family (pass-2 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys\` — \`ProposedChanges\` sentinel omitted but label still indexes spoofed external id — locus: resolution key registration; input: consensus source id spoof; wrong outcome: defer to wrong node; reachability: graph merge consensus (pass-2 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.MapRelationships\` — cartesian fan-out on dual unindexed roots may over-emit when one side is unique indexed — locus: cartesian emission guard; input: one root unique one ambiguous; wrong outcome: edge explosion; reachability: unindexed terraform roots (pass-2 reseed).
- [ ] (candidate) \`TopologyProposalTerraformSourceIdHeuristics.PreferCategorizedSyntheticAlias\` — may prefer uncategorized synthetic over Terraform identity when categories collide on label — locus: synthetic preference ordering; input: duplicate labels mixed categories; wrong outcome: mis-bind data vs compute; reachability: synthetic alias heuristics (pass-2 reseed).

`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + reseed + text.slice(didx);
const metaOld =
  "- **id:** arm-terraform-source-ids\n- **status:** open\n- **impact:** medium\n- **aliases:** ARM resource ids; terraform source id; endpoint index\n- **paths:** ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs\n- **test-filter:** FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
const metaNew =
  "- **id:** arm-terraform-source-ids\n- **status:** open\n- **impact:** medium\n- **aliases:** ARM resource ids; terraform source id; endpoint index\n- **paths:** ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs\n- **test-filter:** FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests\n- **hunts:** 2\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 1\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no";
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "dry",
    zoneId: "arm-terraform-source-ids",
    note: "arm-terraform dry hunt 1 cheap-disproof 1017/1017",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], scriptOut);
console.log("ok");
