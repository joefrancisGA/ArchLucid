const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: arm-terraform-source-ids\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed→hit):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 8000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; reason: *No low-yield streak; keep default picker choice.* — run-log streak \`storage-vs-data-category\` 1× dry). Picker **seed hunt** on \`arm-terraform-source-ids\` (empty candidate queue). Scoped filter initially **1016/1017** — failing regression \`MapRelationships_does_not_override_graph_resolution_with_conflicting_endpoint_alias\`; promoted \`BuildEndpointResolutionIndex\` declared alias loop force-writing label keys even when alias target does not resolve (2026-11-17 override regression). Added \`RegisterDeclaredEndpointAliasMapping\` to override only when \`TryResolveNodeId\` succeeds on alias target; unresolved targets keep first-wins \`TryAdd\`. Existing regressions \`MapRelationships_applies_declared_endpoint_alias_when_key_already_mapped_from_node_label\` and conflicting-alias test green. Reseeded five \`(candidate)\` monitors below. Scoped **1017/1017** (\`RunAnalyzers=false\`). Private beta: when an invited operator declares a topology endpoint rename alias whose target does not resolve to an inventoried node, relationship merge keeps edges on the label-indexed node instead of breaking resolution with a dangling alias target.\n\n`;
const insertAt = text.indexOf("2026-11-17 seed hunt (seed→hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const proven = `- [x] (proven) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — unresolved declared alias overwrote label-indexed endpoint keys — **hit 2026-12-03 seed hunt:** \`RegisterDeclaredEndpointAliasMapping\` force-write only when alias target resolves; regressions \`MapRelationships_does_not_override_graph_resolution_with_conflicting_endpoint_alias\` and \`MapRelationships_applies_declared_endpoint_alias_when_key_already_mapped_from_node_label\`. [class:state-machine-gap]\n\n`;
const didx = text.indexOf(diary, zidx) + diary.length;
text = text.slice(0, didx) + proven + text.slice(didx);
const reseed = `- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — ARM declared alias via \`AddArmResourceIdResolutionAliases\` may overwrite normalized ARM label keys when alias target is unresolved node id — locus: ARM alias branch; input: label = ARM path, alias target = typo id; wrong outcome: dropped edge; reachability: manifest rename ARM (pass-1 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.FollowEndpointAliasChain\` — multi-hop alias ending at unresolved synthetic id may poison \`ResolveEndpointNodeIds\` — locus: alias chain walk; input: api→svc-missing→ds-1 chain; wrong outcome: empty resolve; reachability: declared rename dictionary (pass-1 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.ResolveAliasChainTerminal\` — ARM terminal remaps through \`NormalizeArmResourceId\` to non-inventory substring — locus: ARM terminal branch; input: subscription-relative typo; wrong outcome: wrong node id string; reachability: dual ARM/consensus keys (pass-1 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.TryResolveNodeId\` — canonical Terraform key alias registered with \`TryAdd\` after force override on raw key only — locus: canonical terraform alias register; input: quoted vs unquoted for_each keys; wrong outcome: partial override; reachability: for_each alias family (pass-1 reseed).
- [ ] (candidate) \`TopologyProposalRelationshipEdgeMapper.BuildEndpointResolutionIndex\` — shared leaf removal then declared alias \`TryAdd\` may resurrect ambiguous leaf key — locus: post-alias shared-leaf \`Remove\`; input: shared \`azurerm_*.name\` + stale alias; wrong outcome: first-module bind; reachability: multi-module leaf fan-out (pass-1 reseed).

`;
text = text.slice(0, didx + proven.length) + reseed + text.slice(didx + proven.length);
const metaBlock = "- **id:** arm-terraform-source-ids\n\n2026-10-09 seed hunt";
const metaNew = "- **id:** arm-terraform-source-ids\n- **status:** open\n- **impact:** medium\n- **aliases:** ARM resource ids; terraform source id; endpoint index\n- **paths:** ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs; ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEndpointIndex.cs\n- **test-filter:** FullyQualifiedName~TopologyProposalRelationshipEdgeMapperTests|FullyQualifiedName~AgentTopologyProposalGraphMergeTests\n- **hunts:** 1\n- **bugs-found:** 1\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** 2026-12-03\n- **last-bug:** 2026-12-03\n- **related-pd-tb:** none\n- **code-changed-since:** no\n\n2026-10-09 seed hunt";
if (!text.includes(metaBlock)) throw new Error("meta anchor missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "hit",
    zoneId: "arm-terraform-source-ids",
    note: "seed→hit arm-terraform unresolved alias override 1017/1017",
    paths: [
      "ArchLucid.Application/Runs/Orchestration/TopologyProposalRelationshipEdgeMapper.cs",
      "docs/library/AL_BUG_HUNT_LEDGER_1.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
