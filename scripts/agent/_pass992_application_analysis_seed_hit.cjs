const fs = require("fs");
const root = "C:/archlucid/archlucid";
const ledger = root + "/docs/library/AL_BUG_HUNT_LEDGER_1.md";
const jsonl = root + "/docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl";
const scriptOut = root + "/scripts/agent/_pass992_application_analysis_seed_hit.cjs";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const zoneMarker = "## Zone: application-analysis\n";
const zidx = text.indexOf(zoneMarker);
if (zidx < 0) throw new Error("zone missing");
const guard = "2026-12-03 seed hunt (seed→hit):";
if (text.indexOf(guard, zidx) >= 0 && text.indexOf(guard, zidx) < zidx + 8000) {
  console.log("already patched");
  process.exit(0);
}
const diary = `${guard} no rotation (\`shouldRotate: false\`; run-log streak on \`extraction-router\` is **1× seed-only**, not **3×**.). Picker **\`application-analysis\`** (\`seedHunt: true\`; catalog **hunts: 0**). **Hits:** nested Azure \`encryption.services.file.enabled\` when hunt **#3** only nested blob; compact declaration \`tf.networkaccessenabled\` (resolver + ingest dual-write). Cheap-disproof **valid-no-repro** AWS inventory JSON boolean \`publiclyAccessible\` vs declaration \`"0"\` (regressions \`CompareQuality_Analyze_detects_public_network_mismatch_when_aws_declaration_uses_zero_and_inventory_is_public\` and \`CompareQuality_Analyze_does_not_mismatch_when_aws_declaration_uses_zero_and_inventory_publicly_accessible_is_false_string\`); **valid-no-repro** Azure row \`subscriptionId\` + relative \`id\` (hunt **#3** regression \`CompareQuality_Analyze_matches_inventory_when_row_combines_subscription_id_with_relative_id_path\`). Reseeded five follow-on \`(candidate)\` monitors. Scoped picker filter **1133/1134** on worktree @ \`627c467681\` (\`RunAnalyzers=false\`; 1 pre-existing \`AnalysisRunIdCanonicalizationTests\` failure). New regressions **2/2** + resolver **21/21**. Private beta: invited operators see declaration-versus-inventory encryption and public-network findings when defender nests file-service encryption or topology uses compact \`tf.networkaccessenabled\`.

`;
const insertAt = text.indexOf("2026-11-17 thorough hunt #3 (hit):", zidx);
if (insertAt < 0) throw new Error("insert anchor");
text = text.slice(0, insertAt) + diary + text.slice(insertAt);
const candOld = `- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — Azure inventory \`encryption.services.file.enabled\` when flat encryption keys absent — locus: nested encryption bag; input: storage row with file-service encryption only under \`encryption.services.file\`; wrong outcome: encryption contradiction silent; reachability: defender storage exports with split services.
- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — GCP inventory \`authorizedNetworks\` array non-empty when all flat public-access keys absent — locus: ipConfiguration array; input: SQL row with only \`authorizedNetworks\` populated; wrong outcome: public exposure not compared; reachability: legacy SQL public IP posture.
- [ ] (candidate) \`DeclarationSecurityPropertyKeyResolver.TryGet\` — compact \`tf.networkaccessenabled\` on storage bags vs Azure \`publicNetworkAccess\` — locus: public-network candidate keys; input: compact tf key on storage declaration vs inventory \`publicNetworkAccess\`; wrong outcome: contradiction silent; reachability: ARM-compacted storage ingest.
- [ ] (candidate) \`DeclarationInventoryContradictionAnalyzer.Analyze\` — AWS inventory \`publiclyAccessible\` as unquoted JSON boolean vs declaration \`"0"\` — locus: value normalization; input: inventory boolean true with declaration numeric zero; wrong outcome: spurious or silent mismatch; reachability: Config JSON typing variance.
- [ ] (candidate) \`GraphAzureInventoryReconciliationAnalyzer.TryReadInventoryResourceId\` — inventory row \`id\` is resource-group-scoped segment when \`resourceId\` and subscription combine absent — locus: ARM segment expand; input: row with only \`id\`=\`Microsoft.Storage/storageAccounts/st\`; wrong outcome: false graph mismatch; reachability: shallow ARM list payloads.`;
const candNew = `- [x] (proven) \`DeclarationInventorySecurityPropertyInventoryReader\` — Azure inventory \`encryption.services.file.enabled\` when flat encryption keys absent — **hit 2026-12-03 seed hunt:** \`TryReadNestedAzureEncryptionFileEnabled\`; regression \`CompareQuality_Analyze_detects_storage_encryption_mismatch_when_azure_inventory_nests_file_encryption_enabled\`. [class:fail-open-validation]
- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — GCP inventory \`authorizedNetworks\` array non-empty when all flat public-access keys absent — locus: ipConfiguration array; input: SQL row with only \`authorizedNetworks\` populated; wrong outcome: public exposure not compared; reachability: legacy SQL public IP posture (carried).
- [x] (proven) \`DeclarationSecurityPropertyKeyResolver.TryGet\` — compact \`tf.networkaccessenabled\` on storage bags vs Azure \`publicNetworkAccess\` — **hit 2026-12-03 seed hunt:** resolver aliases + ingest dual-write; regressions \`TryGet_resolves_compacted_tf_networkaccessenabled_for_public_network_access\` and \`CompareQuality_Analyze_detects_public_network_mismatch_when_azure_declaration_uses_compacted_tf_networkaccessenabled\`. [class:other]
- [x] (valid-no-repro) \`DeclarationInventoryContradictionAnalyzer.Analyze\` — AWS inventory \`publiclyAccessible\` as unquoted JSON boolean vs declaration \`"0"\` — **cheap-disproof 2026-12-03 seed hunt:** \`JsonElementToNormalizedString\` + \`NormalizeSecurityToken\`; regressions above.
- [x] (valid-no-repro) \`GraphAzureInventoryReconciliationAnalyzer.TryReadInventoryResourceId\` — inventory row \`id\` is resource-group-scoped segment when \`resourceId\` and subscription combine absent — **cheap-disproof 2026-12-03 seed hunt:** hunt **#3** relative \`id\` + \`subscriptionId\` combine regression; shallow \`id\` without subscription remains a distinct reconcile shape for reseed below.

- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — GCP \`authorizedNetworks\` on flat \`ipConfiguration\` object when \`settings\` wrapper absent — locus: nested ipConfiguration paths; input: SQL export with only flat \`ipConfiguration.authorizedNetworks\`; wrong outcome: public exposure silent; reachability: legacy SQL JSON shapes (reseed).
- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — Azure nested \`encryption.services.table.enabled\` when blob/file flat keys absent — locus: encryption services bag; input: table-service-only nested flag; wrong outcome: encryption contradiction silent; reachability: defender split services (reseed).
- [ ] (candidate) \`GraphAzureInventoryReconciliationAnalyzer.TryReadInventoryResourceId\` — inventory row \`id\` is type-relative segment without \`subscriptionId\` or full \`resourceId\` — locus: ARM combine; input: shallow list payload; wrong outcome: false inventory-only mismatch; reachability: partial ARM exports (reseed).
- [ ] (candidate) \`DeclarationSecurityPropertyKeyResolver.TryGet\` — compact \`tf.publicnetworkaccess\` on storage bags (ARM camelCase loss) vs inventory \`publicNetworkAccess\` — locus: resolver key order; input: bag with only \`tf.publicnetworkaccess\`; wrong outcome: contradiction silent; reachability: ARM JSON ingest (reseed).
- [ ] (candidate) \`DeclarationInventorySecurityPropertyInventoryReader\` — AWS RDS \`PubliclyAccessible\` PascalCase nested under \`DBInstance\` when camelCase absent — locus: nested DBInstance field read; input: Config export with PascalCase only; wrong outcome: public-network silent; reachability: legacy Config casing (reseed).`;
if (!text.includes(candOld)) throw new Error("candidates block missing");
text = text.replace(candOld, candNew);
const metaOld = `- **id:** application-analysis
- **status:** open
- **impact:** medium
- **aliases:** architecture analysis; compare quality delta
- **paths:** ArchLucid.Application/Analysis/
- **test-filter:** FullyQualifiedName~ArchitectureAnalysis|FullyQualifiedName~CompareQuality
- **hunts:** 0
- **bugs-found:** 0
- **consecutive-dry-hunts:** 0
- **last-hunt:** never
- **last-bug:** never
- **related-pd-tb:** none
- **code-changed-since:** yes`;
const metaNew = `- **id:** application-analysis
- **status:** open
- **impact:** medium
- **aliases:** architecture analysis; compare quality delta
- **paths:** ArchLucid.Application/Analysis/
- **test-filter:** FullyQualifiedName~ArchitectureAnalysis|FullyQualifiedName~CompareQuality
- **hunts:** 1
- **bugs-found:** 2
- **consecutive-dry-hunts:** 0
- **last-hunt:** 2026-12-03
- **last-bug:** 2026-12-03
- **related-pd-tb:** none
- **code-changed-since:** no`;
if (!text.includes(metaOld)) throw new Error("meta missing");
text = text.replace(metaOld, metaNew);
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
const line =
  JSON.stringify({
    at: new Date().toISOString(),
    set: 1,
    outcome: "hit",
    zoneId: "application-analysis",
    note: "application-analysis seed hit file encryption + tf.networkaccessenabled 1133/1134",
    paths: [
      "docs/library/AL_BUG_HUNT_LEDGER_1.md",
      "docs/library/AL_BUG_HUNT_RUN_LOG_1.jsonl",
      "ArchLucid.Application/Analysis/DeclarationInventorySecurityPropertyInventoryReader.cs",
      "ArchLucid.Core/Findings/DeclarationSecurityPropertyKeyResolver.cs",
      "ArchLucid.ContextIngestion/Infrastructure/InfrastructureDeclarationSecurityPropertyWriter.cs",
      "ArchLucid.Application.Tests/Analysis/DeclarationInventoryContradictionAnalyzerTests.cs",
      "ArchLucid.Core.Tests/Findings/DeclarationSecurityPropertyKeyResolverTests.cs",
    ],
  }) + "\n";
fs.appendFileSync(jsonl, useCrlf ? line.replace(/\n/g, "\r\n") : line);
fs.writeFileSync(scriptOut, fs.readFileSync(process.argv[1], "utf8"));
console.log("ok");
