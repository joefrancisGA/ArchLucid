const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: storage-vs-data-category\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 thorough hunt (dry, hunt 4):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 15000) { console.log("already patched"); process.exit(0); }
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log low-yield streak on \`architecture-intelligence-orchestrator\` is **1× dry**, not **3×**.). Picker \`storage-vs-data-category\` (\`seedHunt: true\`; five open monitors from hunt **3** reseed). Cheap-disproof closed five \`(candidate)\` rows — **valid-no-repro** \`BuildRelationshipValidationEndpointKeys\` case-insensitive declared keys and exclusive-rejected purge (\`ApplyToResults_preserves_relationship_only_proposal_when_arm_endpoint_uses_different_casing_than_batch_declaration\`), **valid-no-repro** indexed datastore rejection does not block unindexed-root defer edges (\`ApplyToResults_preserves_relationship_only_defer_edge_referencing_unindexed_terraform_root\`), **valid-no-repro** Cost rename alias retained when Topology claims primary id (\`ApplyToResults_preserves_cost_rename_alias_datastore_when_topology_claimed_primary_id\` family), **valid-no-repro** brief grounding prunes stale edges to dropped services (\`ApplyBriefGrounding_prunes_relationships_to_dropped_services\`; duplicate strict-id reject regressions), **valid-no-repro** validation keys remove exclusive-rejected endpoints before relationship-only filter (hunt **#1176** \`BuildRelationshipValidationEndpointKeys\` remove pass). Reseeded five pass-5 \`(candidate)\` monitors below. Scoped **48/48** picker filter (Release, \`RunAnalyzers=false\`). **This dry is 3/3** on \`storage-vs-data-category\`. Private beta: n/a.\n\n`;
const insertAt = text.indexOf("2026-11-18 thorough hunt (dry, hunt 3):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const headerFrom = "## Zone: storage-vs-data-category\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n";
const headerTo = "## Zone: storage-vs-data-category\n**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3\n";
if (!text.includes(headerFrom)) throw new Error("header missing");
text = text.replace(headerFrom, headerTo);
const startNeedle = "- [ ] (candidate) `CrossAgentProposalConsistencyGate.BuildRelationshipValidationEndpointKeys`";
const endNeedle = "2026-11-17 thorough hunt (dry):";
const start = text.indexOf(startNeedle, zidx);
const end = text.indexOf(endNeedle, start);
if (start < 0 || end < 0) throw new Error("bounds " + start + " " + end);
const closed = `- [x] (valid-no-repro) \`CrossAgentProposalConsistencyGate.BuildRelationshipValidationEndpointKeys\` — rejected batch service label re-entry on casing drift — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** OrdinalIgnoreCase declared keys; casing regression.
- [x] (valid-no-repro) \`AgentProposalStructuralPostProcessor.RegisterRejectedManifestDatastoreEndpointKeys\` — indexed leaf suppresses unindexed defer — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** unindexed Terraform root defer regression.
- [x] (valid-no-repro) \`CrossAgentProposalConsistencyGate.FilterRelationships\` — Cost edge before Topology rename — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** cost rename alias + declared batch ordering family.
- [x] (valid-no-repro) \`AgentProposalStructuralPostProcessor.ApplyBriefGrounding\` — sibling ARM stale edge — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** grounding prune + duplicate id reject regressions.
- [x] (valid-no-repro) \`CrossAgentProposalConsistencyGate\` — validation key ordering (#1176) — **cheap-disproof 2026-12-03 thorough hunt (dry, hunt 4):** exclusive-rejected remove pass on validation keys.

`;
text = text.slice(0, start) + closed + text.slice(end);
const reseed = `- [ ] (candidate) \`AgentProposalStructuralPostProcessor.DedupeManifestServices\` — parallel agents may emit duplicate \`ServiceName\` with distinct synthetic ids before cross-agent gate — locus: single-proposal dedupe; input: two topology rows same display name; wrong outcome: both reach gate; reachability: multi-agent batch (pass-5 reseed).
- [ ] (candidate) \`CrossAgentProposalConsistencyGate.ClaimDatastores\` — rename alias datastore claim may race topology strict id on shared display label — locus: claim ordering; input: cost alias before topology manifest; wrong outcome: wrong primary retention; reachability: storage-vs-category batch (pass-5 reseed).
- [ ] (candidate) \`AgentProposalStructuralPostProcessor.FilterRelationships\` — relationship-only row may reference synthetic \`ds-{name}\` before declared pre-scan sees datastore row — locus: structural filter ordering; input: relationships-first payload; wrong outcome: premature drop; reachability: critic-only relationship pass (pass-5 reseed).
- [ ] (candidate) \`CrossAgentProposalConsistencyGate.TryAcceptRenameAliasDatastore\` — whitespace-padded display name may claim distinct strict keys — locus: trim on alias acceptance; input: padded \`DatastoreName\`; wrong outcome: duplicate claims; reachability: cost/topology pair (pass-5 reseed).
- [ ] (candidate) \`AgentProposalStructuralPostProcessor.ApplyBriefGrounding\` — encryption-at-rest brief may drop datastore while sibling service keeps https flag false — locus: asymmetric https/encryption flags; input: mixed capability brief; wrong outcome: inconsistent storage posture; reachability: confirmed capability brief (pass-5 reseed).

`;
const didx = text.indexOf(diary, zidx);
text = text.slice(0, didx + diary.length) + reseed + text.slice(didx + diary.length);
const metaBlock = "- **id:** storage-vs-data-category\n- **status:** open\n- **impact:** medium\n- **paths:** ArchLucid.Application/Runs/Orchestration/AgentProposalStructuralPostProcessor.cs; ArchLucid.Application/Runs/Orchestration/CrossAgentProposalConsistencyGate.cs\n- **test-filter:** FullyQualifiedName~AgentProposalStructuralPostProcessorTests|FullyQualifiedName~CrossAgentProposalConsistencyGateTests\n- **hunts:** 0\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 0\n- **last-hunt:** never";
const metaNew = "- **id:** storage-vs-data-category\n- **status:** open\n- **impact:** medium\n- **paths:** ArchLucid.Application/Runs/Orchestration/AgentProposalStructuralPostProcessor.cs; ArchLucid.Application/Runs/Orchestration/CrossAgentProposalConsistencyGate.cs\n- **test-filter:** FullyQualifiedName~AgentProposalStructuralPostProcessorTests|FullyQualifiedName~CrossAgentProposalConsistencyGateTests\n- **hunts:** 4\n- **bugs-found:** 0\n- **consecutive-dry-hunts:** 3\n- **last-hunt:** 2026-12-03\n- **parked-by-low-yield:** 3/3 dry until hint";
if (!text.includes(metaBlock)) throw new Error("meta block missing");
text = text.replace(metaBlock, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const jsonl = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const line = JSON.stringify({ at: new Date().toISOString(), set: 1, outcome: "dry", zoneId: "storage-vs-data-category", note: "dry hunt 4 storage-vs-data-category 48/48 parks 3/3", paths: ["docs/library/AL_BUG_HUNT_LEDGER_1.md", "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl"] }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
console.log("ok");
