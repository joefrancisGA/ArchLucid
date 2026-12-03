const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass998_arm_terraform_source_ids_seed.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: arm-terraform-source-ids\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed-only):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 12000) {
  console.log("already patched");
  process.exit(0);
}
const diary =
  "2026-12-03 seed hunt (seed-only): no rotation (`shouldRotate: false`; run-log streak on `storage-vs-data-category` is **1× dry** at picker tail). Picker **`arm-terraform-source-ids`** (`seedHunt: true`; **0** open `(candidate)` rows — zone **unseeded** in catalog). Re-read `TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex` declared-alias branch (force-write when alias target resolves to inventoried node; unresolved targets cannot remap real `NodeId` — `MapRelationships_does_not_override_graph_resolution_with_conflicting_endpoint_alias` **passes**). No hunt-ready promotion; seeded five mechanism-backed `(candidate)` monitors below. Scoped filter **1017/1017** @ `b5461abb1f` (`RunAnalyzers=false`). No production code changed. Private beta: n/a.\n\n";
const insertAt = zidx + zoneMarker.length;
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const reseed = `- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — ARM declared alias via \`AddArmResourceIdResolutionAliases\` may overwrite normalized ARM label keys when alias target is unresolved node id — locus: ARM alias branch; input: label = ARM path, alias target = typo id; wrong outcome: dropped edge; reachability: manifest rename ARM (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain\` — multi-hop alias ending at unresolved synthetic id may poison \`ResolveEndpointNodeIds\` — locus: alias chain walk; input: api→svc-missing→ds-1 chain; wrong outcome: empty resolve; reachability: declared rename dictionary (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.ResolveAliasChainTerminal\` — ARM terminal remaps through \`NormalizeArmResourceId\` to non-inventory substring — locus: ARM terminal branch; input: subscription-relative typo; wrong outcome: wrong node id string; reachability: dual ARM/consensus keys (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.TryResolveNodeId\` — canonical Terraform key alias registered with \`TryAdd\` after force override on raw key only — locus: canonical terraform alias register; input: quoted vs unquoted for_each keys; wrong outcome: partial override; reachability: for_each alias family (reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — shared leaf removal then declared alias \`TryAdd\` may resurrect ambiguous leaf key — locus: post-alias shared-leaf \`Remove\`; input: shared \`azurerm_*.name\` + stale alias; wrong outcome: first-module bind; reachability: multi-module leaf fan-out (reseed).

`;
text = text.slice(0, insertAt + diary.length) + reseed + text.slice(insertAt + diary.length);
const metaBlock = "- **id:** arm-terraform-source-ids\n\n2026-10-09 seed hunt";
const metaNew =
  "- **id:** arm-terraform-source-ids\n- **status:** open\n- **impact:** medium\n- **aliases:** ARM resource ids; terraform source id; endpoint index\n- **paths:** ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs\n- **test-filter:** FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests\n- **hunts:** 1\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** never\n- **related-pd-tb:** none\n- **code-changed-since:** no\n\n2026-10-09 seed hunt";
if (!text.includes(metaBlock)) throw new Error("meta anchor missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "seed-only",
    zoneId: "arm-terraform-source-ids",
    note: "arm-terraform reseed 5 candidates 1017/1017",
    paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.copyFileSync(process.argv[1], scriptOut);
console.log("ok");
