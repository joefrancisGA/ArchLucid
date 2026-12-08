# FND-190 engineering closeout — declared untrusted influence

**Status:** Engineering closed for graph edges, privilege-path findings, factory/path rank flags, and FND-193 oracle extensions. **Not closed:** assertion authoring UX (no operator UI).

## Shipped

- **`INFLUENCED_BY`** graph edge (`GraphEdgeTypes.InfluencedBy`) materialized at analysis time from active `SecurityAssetAssertion` rows with `ai-influence:v1|sourceLabel=…` evidence references on AI workloads (`InventoryPrivilegePathInfluenceAppender`). Provenance is always **`HumanAssertion`**.
- **Ingest guard:** collector materialization strips `INFLUENCED_BY` before snapshot persist (`AzureInventoryIngestRelationshipPolicy`); snapshot relationship rows are also ignored when building the privilege graph.
- **Privilege engine:** loads tenant assertions, appends influence edges, tags findings with `aiDeclaredInfluenceExposure` and `aiDeclaredInfluenceSourceLabel` when declared influence coincides with AI-originating privilege reach; narratives clarify that absence of assertion means influence is unknown, not trusted.
- **Ranking / remediation factory:** `aiDeclaredInfluenceExposure` on path rank summaries and prioritized findings; resolver mirrors FND-188–189 pattern.
- **Dependency fingerprint:** active declared-influence assertion ids participate in SecureNow ranking configuration digest.
- **FND-193:** `influence-active-graph-edge`, `influence-no-assertion-graph`, `privilege-engine-declared-influence` oracle cases.

## Intentionally deferred

- Guided **assertion authoring UX** for AI workloads (API exists at `v1/operational-security/asset-assertions`; no product UI).
- Optional create-time validation that `ai-influence` assertions target AI workload resources only.
- Live demo SQL / GTM dogfood rows.