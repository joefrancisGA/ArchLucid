# FND-190 engineering closeout — declared untrusted influence

**Status:** Engineering closed for graph edges, privilege-path findings, factory/path rank flags, FND-193 oracle extensions, remediation-factory UX chips/filters, resource-hub declared-influence authoring, and create-time AI-workload validation for `ai-influence` assertions.

## Shipped

- **`INFLUENCED_BY`** graph edge (`GraphEdgeTypes.InfluencedBy`) materialized at analysis time from active `SecurityAssetAssertion` rows with `ai-influence:v1|sourceLabel=…` evidence references on AI workloads (`InventoryPrivilegePathInfluenceAppender`). Provenance is always **`HumanAssertion`**.
- **Ingest guard:** collector materialization strips `INFLUENCED_BY` before snapshot persist (`AzureInventoryIngestRelationshipPolicy`); snapshot relationship rows are also ignored when building the privilege graph.
- **Privilege engine:** loads tenant assertions, appends influence edges, tags findings with `aiDeclaredInfluenceExposure` and `aiDeclaredInfluenceSourceLabel` when declared influence coincides with AI-originating privilege reach; narratives clarify that absence of assertion means influence is unknown, not trusted.
- **Ranking / remediation factory:** `aiDeclaredInfluenceExposure` on path rank summaries and prioritized findings; resolver mirrors FND-188–189 pattern.
- **Dependency fingerprint:** active declared-influence assertion ids participate in SecureNow ranking configuration digest.
- **FND-193:** `influence-active-graph-edge`, `influence-no-assertion-graph`, `privilege-engine-declared-influence` oracle cases.
- **Operator UX:** Resource hub overview panel on AI workload types (`ResourceHubDeclaredInfluenceAssertionPanel`) calls `v1/operational-security/asset-assertions` with `ai-influence:v1|sourceLabel=…` evidence references; remediation factory priority/path views expose **Declared influence exposure** chips and filters.
- **API validation:** `SecurityAssetAssertionDeclaredInfluenceGuard` + `ICloudResourceIdentityDirectory` on create rejects `ai-influence` assertions unless the scoped cloud resource type classifies as an AI workload.

## Intentionally deferred

- Live demo SQL / GTM dogfood rows.
- Optional: renew flow in resource-hub panel (revoke + create only today).
- Optional: persisted privilege-path hop chains that materialize synthetic `INFLUENCED_BY` prefixes on every stored path row (metadata tagging is shipped).