> **Scope:** Advisory Azure ML workspace isolation classifier and completeness review (FND-102). No enforcement or migration.

# FND-102 Azure ML network and identity isolation slice

## Delivered

| Artifact | Purpose |
| --- | --- |
| `AzureInventorySecurityBaselineClassifier.EvaluateMachineLearningWorkspaceIsolation` | Deterministic `resources.json` posture for `Microsoft.MachineLearningServices/workspaces` |
| `AzureMachineLearningWorkspaceIsolationReview` | Defense-in-depth verdict when collection completeness is known |
| `network-isolation` control family | Reuses existing declaration policy theme mapping |

Signals considered without reading secrets: `publicNetworkAccess`, managed-network `isolationMode`, and managed identity presence.

## Remaining

- Reconcile against SecureNow extraction inventory and shared outbound-approval controls.
- Hosted evidence on authorized tenant inventories.

## Focused verification

```powershell
dotnet test ArchLucid.ArtifactSynthesis.Tests/ArchLucid.ArtifactSynthesis.Tests.csproj -c Release --filter FullyQualifiedName~AzureInventorySecurityBaselineClassifierTests
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~AzureMachineLearningWorkspaceIsolationReviewTests
```