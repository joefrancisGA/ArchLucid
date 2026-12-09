# FND-102 — SecureNow inventory reconciliation (Azure ML workspace isolation)

**Scope:** Map Microsoft [managed network isolation](https://learn.microsoft.com/en-us/azure/machine-learning/how-to-managed-network) signals to what the hosted Azure extractor stores and what the baseline classifier evaluates. Advisory only; no enforcement or migration.

## Signal matrix

| Signal | Used by classifier? | In hosted `resources.json` today? | Collection path | Honesty limit |
| --- | --- | --- | --- | --- |
| `properties.publicNetworkAccess` | Yes | Yes when present on ARM list/GET | `HostedAzureInventoryResourcePropertyExpander.AddMachineLearningWorkspaceNetworkProperties` | Missing → `InsufficientEvidence`, not “compliant” |
| `properties.managedNetwork.isolationMode` | Yes (`AllowOnlyApprovedOutbound` vs `AllowInternetOutbound`) | Yes when ARM returns `managedNetwork` | Same expander (`AddJsonObjectProperty` for `managedNetwork`) | Does not inspect individual outbound **rule** child resources |
| Managed identity (`identity.type`) | Yes (required for `SatisfiedForReviewedScope`) | Yes when on workspace row | ARM `identity` on workspace resource | Presence ≠ least-privilege RBAC on assignments |
| `privateEndpointConnections` | Not used in FND-102 verdict today | Copied to properties | Expander | PE presence alone does not satisfy managed-network outbound policy |
| Outbound rule resources (`.../workspaces/{name}/outboundRules/*`) | No | **Not inventoried** | N/A | Cannot verify approved-outbound **rules** from package; only workspace-level `isolationMode` |
| Compute subnet placement | No (associations only) | Associations: `machineLearningComputeToSubnet` | `HostedAzureInventoryNetworkAssociationBuilder` | Topology context, not FND-102 verdict input |
| Workspace linked resources (KV, storage, ACR) | No | `machineLearningWorkspaceToLinkedResource` | Network association builder | Does not replace isolation-mode evaluation |

## Product wiring (post-reconciliation)

| Component | Role |
| --- | --- |
| `AzureInventorySecurityBaselineClassifier` | `network-isolation` findings for `Microsoft.MachineLearningServices/workspaces` |
| `AzureMachineLearningWorkspaceIsolationReview` | Collection bag present + posture → verdict |
| `AzureInventoryBaselineAnalyticalCapability` | Audited capability rule for ML workspace `network-isolation` dimension |
| `AzureInventoryBaselineResourceCoverage` | Receipts during classifier pass (`azure.machine-learning-workspace-network-isolation-observed`) |
| `DeclarationSignalPolicyKeyMap` | Existing `network-isolation` theme (e.g. `cis-az-018`) applies when pack retains rule |

## Out of scope (explicit)

- Collecting or evaluating per-rule outbound FQDN / private-endpoint / service-tag resources.
- Entra Graph expansion of role assignments beyond workspace managed identity presence.
- Automatic remediation, migration, or customer notification.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.ArtifactSynthesis.Tests/ArchLucid.ArtifactSynthesis.Tests.csproj \
  --filter 'FullyQualifiedName~AzureInventorySecurityBaselineClassifierTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AzureMachineLearningWorkspaceIsolationReviewTests|FullyQualifiedName~AzureInventorySecurityBaselineFindingEngineTests&FullyQualifiedName~machine_learning'
```