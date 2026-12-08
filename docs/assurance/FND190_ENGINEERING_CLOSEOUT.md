# FND-190 engineering closeout — declared untrusted influence

**Status:** Engineering closed (2026-12-08, [#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)) for graph edges, persisted privilege-path `INFLUENCED_BY` hops, `hopCount` metadata parity with persisted hops, factory/path rank flags, FND-193 oracle extensions, remediation-factory UX, resource-hub assertion authoring (create/renew/revoke), and create-time AI-workload validation for `ai-influence` assertions. **Not closed:** live demo SQL / GTM dogfood (owner execution).

## Shipped

- **`INFLUENCED_BY`** graph edge (`GraphEdgeTypes.InfluencedBy`) materialized at analysis time from active `SecurityAssetAssertion` rows with `ai-influence:v1|sourceLabel=…` evidence references on AI workloads (`InventoryPrivilegePathInfluenceAppender`). Provenance is always **`HumanAssertion`**.
- **Ingest guard:** collector materialization strips `INFLUENCED_BY` before snapshot persist (`AzureInventoryIngestRelationshipPolicy`); snapshot relationship rows are also ignored when building the privilege graph.
- **Privilege engine:** loads tenant assertions, appends influence edges, tags findings with `aiDeclaredInfluenceExposure` and `aiDeclaredInfluenceSourceLabel` when declared influence coincides with AI-originating privilege reach; `hopCount` finding metadata matches **persisted** hop rows (including prepended `INFLUENCED_BY`); narratives clarify that absence of assertion means influence is unknown, not trusted.
- **Ranking / remediation factory:** `aiDeclaredInfluenceExposure` on path rank summaries and prioritized findings; resolver mirrors FND-188–189 pattern.
- **Dependency fingerprint:** active declared-influence assertion ids participate in SecureNow ranking configuration digest.
- **FND-193:** `influence-active-graph-edge`, `influence-no-assertion-graph`, `privilege-engine-declared-influence` oracle cases.
- **Operator UX:** Resource hub overview panel on AI workload types (`ResourceHubDeclaredInfluenceAssertionPanel`) calls `v1/operational-security/asset-assertions` with `ai-influence:v1|sourceLabel=…` evidence references; remediation factory priority/path views expose **Declared influence exposure** chips and filters.
- **API validation:** `SecurityAssetAssertionDeclaredInfluenceGuard` + `ICloudResourceIdentityDirectory` on create rejects `ai-influence` assertions unless the scoped cloud resource type classifies as an AI workload.
- **Renew:** Resource hub panel renews active assertions via `POST …/asset-assertions/{id}/renew` using the shared expiration + approver fields.
- **Persisted hops:** Declared-influence privilege paths persist a leading `INFLUENCED_BY` hop (`PrivilegePathDeclaredInfluenceHopAugmenter`) when findings are tagged, so path inspect can show human-declared influence in the stored hop chain.

## How reviewers inspect (buyer-safe)

| Surface | What to open |
| --- | --- |
| **Resource hub** | SecureNow AI workload → Overview → **Declared untrusted influence** (create / renew / revoke `ai-influence` assertions). |
| **Remediation factory** | View chip **Declared influence exposure** (`priorityView=declared-influence-exposure` / `pathView=declared-influence-exposure`). |
| **Path inspect** | **Declared influence exposure** tag; hop ordinal 1 should be `INFLUENCED_BY` with `HumanAssertion` provenance when assertions were active at analysis time. |
| **Offline** | `dotnet test --filter 'FullyQualifiedName~AiAgentExposureFnd193RegressionGateTests|SecurityAssetAssertionDeclaredInfluenceGuardTests|PrivilegePathDeclaredInfluenceHopAugmenterTests'`; `python3 scripts/tests/test_fnd193_ai_agent_exposure_oracle.py` |
| **Sample pack** | [`docs/demo/sample-pack/ai-declared-influence-exposure-finding-example.json`](../demo/sample-pack/ai-declared-influence-exposure-finding-example.json) |

## CI

- Same workflow as FND-187/188: `.github/workflows/fnd193-ai-agent-exposure-assurance.yml`
- Python mirror: `scripts/tests/test_fnd193_ai_agent_exposure_oracle.py`

## Intentionally deferred

- Live demo SQL / GTM dogfood rows (owner execution; fixtures + FND-193 oracle cover engineering).