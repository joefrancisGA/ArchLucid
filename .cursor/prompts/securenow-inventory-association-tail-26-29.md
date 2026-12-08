# SecureNow hosted inventory — association tail (batches 26–29)

Paste this whole file into one Cloud Agent session. Finish all 77 edges. Do not stop after the first batch to ask whether to continue.

## Goal

Emit the remaining hosted Azure inventory association rows on `network-associations.json`. Batches 22–25 already covered the common spine (NICs, subnets, peerings, private endpoints, load balancers, gateways, firewalls, diagnostics, customer-managed keys, and the usual platform links). This prompt is only the long tail below.

Reuse the existing collector family:

- `ArchLucid.Core/AzureExtractor/AzureInventoryRelationshipAssociationTypes.cs` — constant + `Observed(...)` catalog row
- `ArchLucid.Core/AzureExtractor/AzureInventoryDataFlowEvidenceCatalog.cs` — `Row(...)` for a real network or data path; `Excluded(...)` when the edge is identity, governance, or placement only
- `ArchLucid.Integrations.AzureExtractor/HostedAzureInventoryResourcePropertyExpander.cs` — flatten the ARM property when the builder cannot read it from a top-level string
- `ArchLucid.Integrations.AzureExtractor/HostedAzureInventoryNetworkAssociationBuilder.cs` — one `Add*` method per type, registered from `Build`
- `ArchLucid.Integrations.AzureExtractor.Tests/HostedAzureInventoryNetworkAssociationBuilderTests.cs` — one `Build_emits_batchNN_...` fact per batch
- `scripts/tests/test_securenow_inventory_collection_smoke.py` — ratchet the new test name

Search the catalog before adding a constant. If the association type already exists, do not add a second one.

## Why

Subscription resource-list payloads already contain these ARM ids. The diagram and data-flow floor cannot see them until they are association rows. Do not add a new collector, a new ZIP, or a live ARM walk to get them.

## How to ship

Four stacked branches, one PR each, base `master` only for batch 26. Each later batch branches from the previous batch head and sets `base_branch` to that head so the diff is only the new batch.

| Batch | Branch | Edges |
| --- | --- | --- |
| 26 | `cursor/securenow-inventory-batch26-2916` | 1–20 |
| 27 | `cursor/securenow-inventory-batch27-2916` | 21–40 |
| 28 | `cursor/securenow-inventory-batch28-2916` | 41–60 |
| 29 | `cursor/securenow-inventory-batch29-2916` | 61–77 |

If batch 25 (`cursor/securenow-inventory-batch25-2916`) is still unmerged, branch batch 26 from that head and set its PR base to that branch. Otherwise branch batch 26 from `origin/master`.

Commit on each batch branch when that batch’s test passes. Push after the batch is green. Open or update the PR before starting the next batch. Use `composer-2.5` if a subagent model is required. Do not use a fast-tier model.

## Pattern

Match batches 22–25.

1. Add the constant and an `Observed(...)` catalog row. Pick an existing `AzureInventoryRelationshipArmKind`. Use `CONNECTS_TO` unless the edge is clearly `ROUTES_TO` or `USES_IDENTITY`.
2. Add a data-flow `Row` with `StructuralNetworkPath`, `Confirmed`, `NetworkPath`, and one sentence. Use `Excluded` for identity-only, policy-assignment, and maintenance-assignment edges.
3. Flatten in the expander only when the value sits inside JSON the builder would otherwise miss. Prefer `AddArmReferenceProperty` and `AddJsonArrayProperty` / `AddJsonObjectProperty`.
4. Builder reads with `TryReadProperty` / `TryReadNestedArmId`. Emit a row only when the target is a non-empty ARM id (`StartsWith("/")`). Parent the from-id when the child resource is an alias, link, or association (strip at `/disasterRecoveryConfigs/`, `/linkedServers/`, `/replicationLinks/`, and the same kind of suffix).
5. Key Vault secret URIs go through `TryInferKeyVaultArmIdFromUri`. Storage blob URIs go through `TryInferStorageAccountArmIdFromUri`. ACR host `*.azurecr.io` uses the same host-to-name inference, provider `Microsoft.ContainerRegistry/registries`. Anchor the inferred id on the source resource’s subscription and resource group. Drop the row when `ResourceIdentifier.TryParse` cannot read that anchor.
6. Tests use a GUID subscription id (`00000000-0000-0000-0000-0000000000NN`). One fact asserts every new type in that batch. Add the fact name to the smoke script list.
7. Service Bus and Event Hubs disaster-recovery configs share a resource-id suffix. Keep the existing type filter: Service Bus rows only for `Microsoft.ServiceBus/namespaces`, Event Hubs rows only for `Microsoft.EventHub/namespaces`.

## Verify each batch

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Integrations.AzureExtractor.Tests/ArchLucid.Integrations.AzureExtractor.Tests.csproj --filter 'FullyQualifiedName~batchNN'
python3 scripts/tests/test_securenow_inventory_collection_smoke.py
```

Replace `NN` with 26, 27, 28, or 29.

## Do not

- Add a second Azure collector, `Export-AzResourceGroup`, or `dependsOn` as an architecture edge.
- GET every resource id. Read properties already on the hosted resource list.
- Call Azure at diagram render time.
- Store secret values. A Key Vault secret URI is an id, not the secret.
- Mint an ARM id from a connection string, FQDN-only backend, or IP address. Skip that row.
- Put these edges on the Data flow canvas beyond the existing catalog `Row` / `Excluded` choice.
- Reopen IE-RF-01–IE-RF-12, inventory FND-185–FND-191 / FND-194, GTM M-90 / M-44 / M-91 / M-92, or TB-135 / TB-136.
- Collapse review workspace tabs.

If a property path below does not exist on a real ARM payload, skip that one edge, say so in the PR, and continue. Do not invent a stand-in property.

## Batch 26 — edges 1–20

1. `firewallPolicyToKeyVault` — firewall policy `transportSecurity.certificateAuthority.keyVaultSecretId`
2. `firewallPolicyToBasePolicy` — `Microsoft.Network/firewallPolicies` `basePolicy.id`
3. `sqlAuditingToStorage` — `Microsoft.Sql/servers/auditingSettings` and extended auditing `storageEndpoint` or `storageAccountResourceId`
4. `sqlManagedInstanceFailoverToPartner` — `Microsoft.Sql/managedInstances/instanceFailoverGroups` `managedInstancePairs[].partnerManagedInstanceId`
5. `cosmosAccountToRestoreSource` — Cosmos `restoreParameters.restoreSource`
6. `kustoDatabaseToLeaderCluster` — `Microsoft.Kusto/clusters/databases` `leaderClusterResourceId`
7. `batchAccountToKeyVault` — Batch `encryption.keyVaultProperties.keyIdentifier`
8. `netAppVolumeToSnapshotPolicy` — volume `dataProtection.snapshot.snapshotPolicyId`
9. `netAppVolumeToRemoteVolume` — volume `dataProtection.replication.remoteVolumeResourceId`
10. `managedClusterToDiskEncryptionSet` — AKS `agentPoolProfiles[].diskEncryptionSetID`
11. `containerAppToContainerRegistry` — Container App `configuration.registries[].server` (`*.azurecr.io`)
12. `apimNamedValueToKeyVault` — `Microsoft.ApiManagement/service/namedValues` `keyVault.secretIdentifier`
13. `apimLoggerToDestination` — APIM logger `resourceId` or `credentials.resourceId` when it is an ARM id
14. `metricAlertToActionGroup` — `Microsoft.Insights/metricalerts` `actions[].actionGroupId`
15. `metricAlertToScope` — the same alert’s `scopes[]` when each scope is an ARM id
16. `autoscaleSettingToTarget` — `Microsoft.Insights/autoscalesettings` `targetResourceUri`
17. `logAnalyticsLinkedStorage` — `Microsoft.OperationalInsights/workspaces/linkedStorageAccounts` `storageAccountIds[]`
18. `dataCollectionRuleAssociationToRule` — `Microsoft.Insights/dataCollectionRuleAssociations` `dataCollectionRuleId`; from-id is the scoped resource (strip the association suffix)
19. `backupInstanceToDataSource` — `Microsoft.DataProtection/backupVaults/backupInstances` `dataSource.resourceId`
20. `imageTemplateToSharedGallery` — `Microsoft.VirtualMachineImages/imageTemplates` `distribute[].galleryImageId`

## Batch 27 — edges 21–40

21. `diskToSource` — managed disk `creationData.sourceResourceId` (snapshots already emit `snapshotToSource`; do not double-emit snapshots)
22. `vmssToProximityPlacementGroup` — VMSS `proximityPlacementGroup.id`
23. `vmToDedicatedHost` — VM `host.id`
24. `dedicatedHostToHostGroup` — dedicated host parent host group id
25. `galleryImageVersionToSource` — gallery image version `storageProfile.source.id`
26. `imageTemplateToSource` — image template `source` when it is an ARM id
27. `publicIpToDdosProtectionPlan` — public IP `ddosSettings.ddosProtectionPlan.id` (VNet DDoS plan rows already exist; do not duplicate those)
28. `loadBalancerOutboundRuleToBackendPool` — outbound rule backend pool id
29. `loadBalancerInboundNatToFrontend` — inbound NAT rule frontend IP configuration id
30. `applicationGatewayListenerToFrontend` — listener `frontendIPConfiguration.id`
31. `expressRoutePortToCircuit` — ExpressRoute port linked circuit id
32. `connectionMonitorToEndpoint` — connection monitor endpoint `resourceId`
33. `packetCaptureToTarget` — packet capture `target` when it is an ARM id
34. `networkGroupStaticMemberToVirtualNetwork` — Network Manager static member `resourceId`
35. `p2sVpnGatewayToVpnServerConfiguration` — P2S gateway VPN server configuration id
36. `sqlDatabaseToElasticPool` — database `elasticPoolId`
37. `singleServerToSubnet` — MySQL, PostgreSQL, and MariaDB single-server VNet subnet id
38. `redisEnterpriseToSubnet` — `Microsoft.Cache/redisEnterprise` subnet id
39. `sqlManagedInstanceToPrivateDnsZone` — managed instance private DNS zone id
40. `adfIntegrationRuntimeToSubnet` — Data Factory Azure-SSIS integration runtime `subnetId`

## Batch 28 — edges 41–60

41. `synapseIntegrationRuntimeToSubnet` — Synapse integration runtime subnet id
42. `hdinsightToSubnet` — HDInsight role `virtualNetworkProfile.subnet`
43. `hdinsightToStorage` — HDInsight `storageProfile` storage account id
44. `streamAnalyticsOutputToTarget` — Stream Analytics output resource id
45. `streamAnalyticsInputToSource` — Stream Analytics input resource id
46. `purviewToStorage` — Purview managed storage account id
47. `purviewToEventHub` — Purview managed Event Hubs namespace id
48. `provisioningServiceToIotHub` — Device Provisioning Service linked IoT Hub id (build the id from subscription, resource group, and hub name when that is what ARM returns)
49. `databricksWorkspaceToAccessConnector` — workspace `accessConnector.id`
50. `mlOnlineEndpointToCompute` — online endpoint or deployment compute id
51. `encryptionScopeToKeyVault` — storage encryption scope key identifier
52. `logicWorkflowToIntegrationAccount` — Logic App `integrationAccount.id`
53. `hybridConnectionToRelay` — App Service hybrid connection `relayArmUri`
54. `springToRuntimeSubnet` — Azure Spring Apps service runtime subnet id
55. `springToAppSubnet` — Azure Spring Apps app subnet id
56. `serviceFabricToSubnet` — Service Fabric managed cluster subnet id
57. `containerAppEnvironmentToLogAnalytics` — environment log workspace; join `customerId` to an inventoried workspace when the payload has no workspace ARM id
58. `frontDoorOriginToPrivateLink` — Front Door origin private link resource id
59. `afdRouteToOriginGroup` — Front Door route origin group id
60. `apimBackendToResource` — APIM backend `resourceId` when it is an ARM id

## Batch 29 — edges 61–77

61. `apimCertificateToKeyVault` — APIM certificate Key Vault secret URI
62. `actionGroupToArmReceiver` — action group Logic App, function, or automation `resourceId`
63. `activityLogAlertToActionGroup` — activity log alert action group id
64. `activityLogAlertToScope` — activity log alert scope when it is an ARM id
65. `scheduledQueryRuleToActionGroup` — scheduled query rule action group id
66. `scheduledQueryRuleToWorkspace` — scheduled query rule workspace id
67. `dataCollectionRuleToEndpoint` — data collection rule endpoint id
68. `logAnalyticsDataExportToDestination` — workspace data export storage account or Event Hub id
69. `alertProcessingRuleToScope` — alert processing rule scope when it is an ARM id
70. `maintenanceAssignmentToConfiguration` — maintenance assignment configuration id
71. `backupInstanceToPolicy` — Data Protection backup instance `policyInfo.policyId`
72. `storageSyncCloudEndpointToStorage` — Storage Sync cloud endpoint storage account id
73. `sqlVulnerabilityAssessmentToStorage` — SQL vulnerability assessment storage container URI, inferred to the storage account
74. `policyAssignmentToScope` — policy assignment scope when it is an ARM id
75. `appConfigurationReplicaToStore` — App Configuration replica parent configuration store id
76. `digitalTwinsToEventHub` — Digital Twins endpoint Event Hub id
77. `botServiceToApplicationInsights` — bot Application Insights resource id

## Done when

- All 77 constants are in the catalog, or the PR names the edges skipped because the ARM payload has no id.
- Each shipped batch has a passing `Build_emits_batchNN_...` test and the smoke script names that test.
- Four PRs exist, stacked 26 → 27 → 28 → 29.
- No new collector, no ARM export, and no secret values in fixtures.
