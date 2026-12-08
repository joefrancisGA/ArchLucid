using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Versioned catalog of <c>network-associations.json</c> <c>associationType</c> values (IE-RF-01).
/// </summary>
public static class AzureInventoryRelationshipAssociationTypes
{
    public const string NicToSubnet = "nicToSubnet";

    public const string PublicIpToNic = "publicIpToNic";

    public const string PrivateEndpointTarget = "privateEndpointTarget";

    /// <summary>
    ///     Storage service-tag heuristic from NSG rules — not an ARM association id; stays DeterministicInference.
    /// </summary>
    public const string NsgAllowRule = "nsgAllowRule";

    public const string VmToNic = "vmToNic";

    public const string VmssToSubnet = "vmssToSubnet";

    public const string VmssToManagedCluster = "vmssToManagedCluster";

    public const string DatabricksWorkspaceToSubnet = "databricksWorkspaceToSubnet";

    public const string NicToNsg = "nicToNsg";

    public const string SubnetToNsg = "subnetToNsg";

    public const string SubnetToRouteTable = "subnetToRouteTable";

    public const string SubnetToServiceEndpointPolicy = "subnetToServiceEndpointPolicy";

    public const string SubnetServiceEndpoint = "subnetServiceEndpoint";

    public const string DatabricksWorkspaceToNsg = "databricksWorkspaceToNsg";

    public const string VnetPeering = "vnetPeering";

    public const string PeToNic = "peToNic";

    public const string PeToSubnet = "peToSubnet";

    public const string AgwToBackend = "agwToBackend";

    public const string LbToBackend = "lbToBackend";

    public const string PrivateDnsVnetLink = "privateDnsVnetLink";

    public const string AppServiceToSubnet = "appServiceToSubnet";

    public const string FlexibleServerToSubnet = "flexibleServerToSubnet";

    public const string FlexibleServerToPrivateDnsZone = "flexibleServerToPrivateDnsZone";

    public const string SqlManagedInstanceToSubnet = "sqlManagedInstanceToSubnet";

    public const string RedisCacheToSubnet = "redisCacheToSubnet";

    public const string ApiManagementToSubnet = "apiManagementToSubnet";

    public const string MachineLearningComputeToSubnet = "machineLearningComputeToSubnet";

    public const string NetAppVolumeToSubnet = "netAppVolumeToSubnet";

    public const string ContainerGroupToSubnet = "containerGroupToSubnet";

    public const string KustoClusterToSubnet = "kustoClusterToSubnet";

    public const string BatchPoolToSubnet = "batchPoolToSubnet";

    public const string PrivateLinkServiceToSubnet = "privateLinkServiceToSubnet";

    public const string PrivateLinkServiceToLoadBalancer = "privateLinkServiceToLoadBalancer";

    public const string FirewallToFirewallPolicy = "firewallToFirewallPolicy";

    public const string DnsResolverEndpointToSubnet = "dnsResolverEndpointToSubnet";

    public const string DnsForwardingRulesetToVirtualNetwork = "dnsForwardingRulesetToVirtualNetwork";

    public const string ApplicationGatewayToFirewallPolicy = "applicationGatewayToFirewallPolicy";

    public const string FrontDoorToWebApplicationFirewallPolicy = "frontDoorToWebApplicationFirewallPolicy";

    public const string FirewallPolicyToIpGroup = "firewallPolicyToIpGroup";

    public const string FirewallPolicyToDestination = "firewallPolicyToDestination";

    public const string ExpressRouteConnectionToCircuit = "expressRouteConnectionToCircuit";

    public const string VirtualHubToVirtualNetwork = "virtualHubToVirtualNetwork";

    public const string VpnConnectionToLocalNetworkGateway = "vpnConnectionToLocalNetworkGateway";

    public const string VnetGatewayToRemoteVirtualNetwork = "vnetGatewayToRemoteVirtualNetwork";

    public const string NicToApplicationSecurityGroup = "nicToApplicationSecurityGroup";

    public const string SqlServerToVirtualNetworkRuleSubnet = "sqlServerToVirtualNetworkRuleSubnet";

    public const string VirtualNetworkToDdosProtectionPlan = "virtualNetworkToDdosProtectionPlan";

    public const string NatGatewayToPublicIp = "natGatewayToPublicIp";

    public const string NatGatewayToPublicIpPrefix = "natGatewayToPublicIpPrefix";

    public const string LoadBalancerToPublicIp = "loadBalancerToPublicIp";

    public const string ApplicationGatewayToPublicIp = "applicationGatewayToPublicIp";

    public const string ApplicationGatewayToSubnet = "applicationGatewayToSubnet";

    public const string DnsForwardingRuleToDestination = "dnsForwardingRuleToDestination";

    public const string VirtualHubToGateway = "virtualHubToGateway";

    public const string ExpressRouteGatewayConnectionToCircuit = "expressRouteGatewayConnectionToCircuit";

    public const string FlowLogToStorage = "flowLogToStorage";

    public const string FlowLogToTarget = "flowLogToTarget";

    public const string VirtualNetworkGatewayToSubnet = "virtualNetworkGatewayToSubnet";

    public const string FirewallToPublicIp = "firewallToPublicIp";

    public const string BastionToPublicIp = "bastionToPublicIp";

    public const string RouteToNextHop = "routeToNextHop";

    public const string NsgRuleToApplicationSecurityGroup = "nsgRuleToApplicationSecurityGroup";

    public const string DiskEncryptionSetToKeyVault = "diskEncryptionSetToKeyVault";

    public const string PublicIpToPublicIpPrefix = "publicIpToPublicIpPrefix";

    public const string TrafficManagerToEndpoint = "trafficManagerToEndpoint";

    public const string ExpressRoutePeeringToRouteFilter = "expressRoutePeeringToRouteFilter";

    public const string SqlEncryptionProtectorToKeyVault = "sqlEncryptionProtectorToKeyVault";

    public const string StorageAccountToKeyVault = "storageAccountToKeyVault";

    public const string VirtualRouterToSubnet = "virtualRouterToSubnet";

    public const string VpnConnectionToVpnSite = "vpnConnectionToVpnSite";

    public const string EventGridSystemTopicToSource = "eventGridSystemTopicToSource";

    public const string SubnetToNatGateway = "subnetToNatGateway";

    public const string SynapseManagedPrivateEndpointToTarget = "synapseManagedPrivateEndpointToTarget";

    public const string HubRouteToNextHop = "hubRouteToNextHop";

    public const string ApplicationGatewayToKeyVault = "applicationGatewayToKeyVault";

    public const string AppServiceToHostingPlan = "appServiceToHostingPlan";

    public const string ManagedClusterToSubnet = "managedClusterToSubnet";

    public const string ContainerAppEnvironmentToSubnet = "containerAppEnvironmentToSubnet";

    public const string VmToManagedDisk = "vmToManagedDisk";

    public const string DiskToDiskEncryptionSet = "diskToDiskEncryptionSet";

    public const string SnapshotToSource = "snapshotToSource";

    public const string StorageAccountToVirtualNetworkRuleSubnet = "storageAccountToVirtualNetworkRuleSubnet";

    public const string KeyVaultToVirtualNetworkRuleSubnet = "keyVaultToVirtualNetworkRuleSubnet";

    public const string CosmosToVirtualNetworkRuleSubnet = "cosmosToVirtualNetworkRuleSubnet";

    public const string CognitiveServicesToVirtualNetworkRuleSubnet = "cognitiveServicesToVirtualNetworkRuleSubnet";

    public const string MessagingNamespaceToVirtualNetworkRuleSubnet = "messagingNamespaceToVirtualNetworkRuleSubnet";

    public const string ContainerRegistryToKeyVault = "containerRegistryToKeyVault";

    public const string AppConfigurationToKeyVault = "appConfigurationToKeyVault";

    public const string CognitiveServicesToKeyVault = "cognitiveServicesToKeyVault";

    public const string CosmosAccountToKeyVault = "cosmosAccountToKeyVault";

    public const string SynapseWorkspaceToStorage = "synapseWorkspaceToStorage";

    public const string MachineLearningWorkspaceToLinkedResource = "machineLearningWorkspaceToLinkedResource";

    public const string VirtualNetworkGatewayToPublicIp = "virtualNetworkGatewayToPublicIp";

    public const string FirewallToVirtualHub = "firewallToVirtualHub";

    public const string HubConnectionToRouteTable = "hubConnectionToRouteTable";

    public const string DiagnosticSettingToWorkspace = "diagnosticSettingToWorkspace";

    public const string DiagnosticSettingToEventHub = "diagnosticSettingToEventHub";

    public const string SqlFailoverGroupToPartner = "sqlFailoverGroupToPartner";

    public const string ServiceBusDisasterRecoveryToPartner = "serviceBusDisasterRecoveryToPartner";

    public const string SearchSharedPrivateLinkToTarget = "searchSharedPrivateLinkToTarget";

    public const string VirtualWanToHub = "virtualWanToHub";

    public const string VpnSiteToVirtualWan = "vpnSiteToVirtualWan";

    public const string AppServiceEnvironmentToSubnet = "appServiceEnvironmentToSubnet";

    public const string VmssToLoadBalancerBackendPool = "vmssToLoadBalancerBackendPool";

    public const string FrontDoorSecretToKeyVault = "frontDoorSecretToKeyVault";

    public const string EventHubNamespaceToCluster = "eventHubNamespaceToCluster";

    public const string FlexibleServerToSourceServer = "flexibleServerToSourceServer";

    public const string FlexibleServerToKeyVault = "flexibleServerToKeyVault";

    public const string IotHubEndpointToDestination = "iotHubEndpointToDestination";

    public const string ManagedClusterToLogAnalytics = "managedClusterToLogAnalytics";

    public const string AppServiceCertificateToKeyVault = "appServiceCertificateToKeyVault";

    public const string ContainerAppToKeyVault = "containerAppToKeyVault";

    public const string BatchAccountToStorage = "batchAccountToStorage";

    public const string ApiManagementLocationToSubnet = "apiManagementLocationToSubnet";

    public const string NicToLoadBalancerBackendPool = "nicToLoadBalancerBackendPool";

    public const string NicToApplicationGatewayBackendPool = "nicToApplicationGatewayBackendPool";

    public const string NicToGatewayLoadBalancer = "nicToGatewayLoadBalancer";

    public const string VmToAvailabilitySet = "vmToAvailabilitySet";

    public const string VmToProximityPlacementGroup = "vmToProximityPlacementGroup";

    public const string VmToBootDiagnosticsStorage = "vmToBootDiagnosticsStorage";

    public const string DiskToDiskAccess = "diskToDiskAccess";

    public const string RestorePointCollectionToVirtualMachine = "restorePointCollectionToVirtualMachine";

    public const string HostingPlanToAppServiceEnvironment = "hostingPlanToAppServiceEnvironment";

    public const string DnsResolverToVirtualNetwork = "dnsResolverToVirtualNetwork";

    public const string DnsForwardingRulesetToOutboundEndpoint = "dnsForwardingRulesetToOutboundEndpoint";

    public const string RoutingIntentToNextHop = "routingIntentToNextHop";

    public const string EventHubDisasterRecoveryToPartner = "eventHubDisasterRecoveryToPartner";

    public const string ManagedClusterToApplicationGateway = "managedClusterToApplicationGateway";

    public const string ResourceToUserAssignedIdentity = "resourceToUserAssignedIdentity";

    public const string SqlReplicationLinkToPartner = "sqlReplicationLinkToPartner";

    public const string RedisToLinkedServer = "redisToLinkedServer";

    public const string ApplicationInsightsToWorkspace = "applicationInsightsToWorkspace";

    public const string DataCollectionRuleToDestination = "dataCollectionRuleToDestination";

    public const string DatabricksAccessConnectorToStorage = "databricksAccessConnectorToStorage";

    public const string FirewallPolicyToKeyVault = "firewallPolicyToKeyVault";

    public const string FirewallPolicyToBasePolicy = "firewallPolicyToBasePolicy";

    public const string SqlAuditingToStorage = "sqlAuditingToStorage";

    public const string SqlManagedInstanceFailoverToPartner = "sqlManagedInstanceFailoverToPartner";

    public const string CosmosAccountToRestoreSource = "cosmosAccountToRestoreSource";

    public const string KustoDatabaseToLeaderCluster = "kustoDatabaseToLeaderCluster";

    public const string BatchAccountToKeyVault = "batchAccountToKeyVault";

    public const string NetAppVolumeToSnapshotPolicy = "netAppVolumeToSnapshotPolicy";

    public const string NetAppVolumeToRemoteVolume = "netAppVolumeToRemoteVolume";

    public const string ManagedClusterToDiskEncryptionSet = "managedClusterToDiskEncryptionSet";

    public const string ContainerAppToContainerRegistry = "containerAppToContainerRegistry";

    public const string ApimNamedValueToKeyVault = "apimNamedValueToKeyVault";

    public const string ApimLoggerToDestination = "apimLoggerToDestination";

    public const string MetricAlertToActionGroup = "metricAlertToActionGroup";

    public const string MetricAlertToScope = "metricAlertToScope";

    public const string AutoscaleSettingToTarget = "autoscaleSettingToTarget";

    public const string LogAnalyticsLinkedStorage = "logAnalyticsLinkedStorage";

    public const string DataCollectionRuleAssociationToRule = "dataCollectionRuleAssociationToRule";

    public const string BackupInstanceToDataSource = "backupInstanceToDataSource";

    public const string ImageTemplateToSharedGallery = "imageTemplateToSharedGallery";

    public const string DiskToSource = "diskToSource";

    public const string VmssToProximityPlacementGroup = "vmssToProximityPlacementGroup";

    public const string VmToDedicatedHost = "vmToDedicatedHost";

    public const string DedicatedHostToHostGroup = "dedicatedHostToHostGroup";

    public const string GalleryImageVersionToSource = "galleryImageVersionToSource";

    public const string ImageTemplateToSource = "imageTemplateToSource";

    public const string PublicIpToDdosProtectionPlan = "publicIpToDdosProtectionPlan";

    public const string LoadBalancerOutboundRuleToBackendPool = "loadBalancerOutboundRuleToBackendPool";

    public const string LoadBalancerInboundNatToFrontend = "loadBalancerInboundNatToFrontend";

    public const string ApplicationGatewayListenerToFrontend = "applicationGatewayListenerToFrontend";

    public const string ExpressRoutePortToCircuit = "expressRoutePortToCircuit";

    public const string ConnectionMonitorToEndpoint = "connectionMonitorToEndpoint";

    public const string PacketCaptureToTarget = "packetCaptureToTarget";

    public const string NetworkGroupStaticMemberToVirtualNetwork = "networkGroupStaticMemberToVirtualNetwork";

    public const string P2sVpnGatewayToVpnServerConfiguration = "p2sVpnGatewayToVpnServerConfiguration";

    public const string SqlDatabaseToElasticPool = "sqlDatabaseToElasticPool";

    public const string SingleServerToSubnet = "singleServerToSubnet";

    public const string RedisEnterpriseToSubnet = "redisEnterpriseToSubnet";

    public const string SqlManagedInstanceToPrivateDnsZone = "sqlManagedInstanceToPrivateDnsZone";

    public const string AdfIntegrationRuntimeToSubnet = "adfIntegrationRuntimeToSubnet";

    public const string SynapseIntegrationRuntimeToSubnet = "synapseIntegrationRuntimeToSubnet";

    public const string HdInsightToSubnet = "hdinsightToSubnet";

    public const string HdInsightToStorage = "hdinsightToStorage";

    public const string StreamAnalyticsOutputToTarget = "streamAnalyticsOutputToTarget";

    public const string StreamAnalyticsInputToSource = "streamAnalyticsInputToSource";

    public const string PurviewToStorage = "purviewToStorage";

    public const string PurviewToEventHub = "purviewToEventHub";

    public const string ProvisioningServiceToIotHub = "provisioningServiceToIotHub";

    public const string DatabricksWorkspaceToAccessConnector = "databricksWorkspaceToAccessConnector";

    public const string MlOnlineEndpointToCompute = "mlOnlineEndpointToCompute";

    public const string EncryptionScopeToKeyVault = "encryptionScopeToKeyVault";

    public const string LogicWorkflowToIntegrationAccount = "logicWorkflowToIntegrationAccount";

    public const string HybridConnectionToRelay = "hybridConnectionToRelay";

    public const string SpringToRuntimeSubnet = "springToRuntimeSubnet";

    public const string SpringToAppSubnet = "springToAppSubnet";

    public const string ServiceFabricToSubnet = "serviceFabricToSubnet";

    public const string ContainerAppEnvironmentToLogAnalytics = "containerAppEnvironmentToLogAnalytics";

    public const string FrontDoorOriginToPrivateLink = "frontDoorOriginToPrivateLink";

    public const string AfdRouteToOriginGroup = "afdRouteToOriginGroup";

    public const string ApimBackendToResource = "apimBackendToResource";

    public const string ApimCertificateToKeyVault = "apimCertificateToKeyVault";

    public const string ActionGroupToArmReceiver = "actionGroupToArmReceiver";

    public const string ActivityLogAlertToActionGroup = "activityLogAlertToActionGroup";

    public const string ActivityLogAlertToScope = "activityLogAlertToScope";

    public const string ScheduledQueryRuleToActionGroup = "scheduledQueryRuleToActionGroup";

    public const string ScheduledQueryRuleToWorkspace = "scheduledQueryRuleToWorkspace";

    public const string DataCollectionRuleToEndpoint = "dataCollectionRuleToEndpoint";

    public const string LogAnalyticsDataExportToDestination = "logAnalyticsDataExportToDestination";

    public const string AlertProcessingRuleToScope = "alertProcessingRuleToScope";

    public const string MaintenanceAssignmentToConfiguration = "maintenanceAssignmentToConfiguration";

    public const string BackupInstanceToPolicy = "backupInstanceToPolicy";

    public const string StorageSyncCloudEndpointToStorage = "storageSyncCloudEndpointToStorage";

    public const string SqlVulnerabilityAssessmentToStorage = "sqlVulnerabilityAssessmentToStorage";

    public const string PolicyAssignmentToScope = "policyAssignmentToScope";

    public const string AppConfigurationReplicaToStore = "appConfigurationReplicaToStore";

    public const string DigitalTwinsToEventHub = "digitalTwinsToEventHub";

    public const string BotServiceToApplicationInsights = "botServiceToApplicationInsights";

    public const string AdfLinkedService = "adfLinkedService";

    public const string AdfLinkedServiceInferred = "adfLinkedServiceInferred";

    public const string AdfReadsFrom = "adfReadsFrom";

    public const string AdfWritesTo = "adfWritesTo";

    public const string DiagnosticToDestination = "diagnosticToDestination";

    public const string EventGridToDestination = "eventGridToDestination";

    public const string LogicAppConnection = "logicAppConnection";

    public const string NetworkConnection = "networkConnection";

    public const string WorkflowAction = "workflowAction";

    public const string IdentityToRoleAssignment = "identityToRoleAssignment";

    public const string AppAuthorizedAccess = "appAuthorizedAccess";

    /// <summary>Log Analytics observed app→target dependency (SN-RT-07).</summary>
    public const string ObservedDependency = "observedDependency";

    /// <summary>Entra principal membership in SQL database (SN-RT-08).</summary>
    public const string SqlDatabasePrincipal = "sqlDatabasePrincipal";

    public const string AppToKeyVaultRef = "appToKeyVaultRef";

    public const string HostnameInferredTarget = "hostnameInferredTarget";

    public const string ContainerImage = "containerImage";

    public const string OperatorConfirmedConnection = "operatorConfirmedConnection";

    public const string ServiceConnectorLink = "serviceConnectorLink";

    public const string SynapseLinkedService = "synapseLinkedService";

    public const string SynapseLinkedServiceInferred = "synapseLinkedServiceInferred";

    public const string SynapseReadsFrom = "synapseReadsFrom";

    public const string SynapseWritesTo = "synapseWritesTo";

    public const string AdfTriggerSource = "adfTriggerSource";

    public const string AdfIntegrationRuntime = "adfIntegrationRuntime";

    public const string EventHubCapture = "eventHubCapture";

    public const string EventHubMayPublish = "inventory-event-hub-may-publish";

    public const string EventHubMayConsume = "inventory-event-hub-may-consume";

    public const string ServiceBusForwardTo = "serviceBusForwardTo";

    public const string ServiceBusForwardDeadLetterTo = "serviceBusForwardDeadLetterTo";

    public const string ServiceBusMaySend = "inventory-service-bus-may-send";

    public const string ServiceBusMayReceive = "inventory-service-bus-may-receive";

    public const string NatGatewayToSubnet = "natGatewayToSubnet";

    public const string FirewallToSubnet = "firewallToSubnet";

    public const string BastionToSubnet = "bastionToSubnet";

    public const string FrontDoorToOrigin = "frontDoorToOrigin";

    public const string ContainerAppToEnv = "containerAppToEnv";

    public const string PeDnsZoneGroup = "peDnsZoneGroup";

    /// <summary>
    ///     Composed compute → store hop when private DNS proves reachability (SN-PE-04). Never ObservedFact.
    /// </summary>
    public const string PeReachableTarget = "peReachableTarget";

    public const string AvdSessionHostToVm = "avdSessionHostToVm";

    public const string RecoveryServicesProtects = "recoveryServicesProtects";

    public const string RecoveryServicesReplicates = "recoveryServicesReplicates";

    public const string NetworkSecurityPerimeterToResource = "networkSecurityPerimeterToResource";

    public const string MonitorPrivateLinkScopeToScopedResource = "monitorPrivateLinkScopeToScopedResource";

    public const string ManagedClusterToLoadBalancer = "managedClusterToLoadBalancer";

    public const string FabricCapacityToWorkspace = "fabricCapacityToWorkspace";

    public const string StaticSiteToLinkedBackend = "staticSiteToLinkedBackend";

    public const string DiagnosticSettingToStorage = "diagnosticSettingToStorage";

    private static readonly AzureInventoryRelationshipAssociationTypeDefinition[] Catalog =
    [
        Observed(NicToSubnet, AzureInventoryRelationshipArmKind.NetworkInterface, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-nic-subnet"),
        Observed(PublicIpToNic, AzureInventoryRelationshipArmKind.PublicIpAddress, AzureInventoryRelationshipArmKind.NetworkInterface, "EXPOSES", "inventory-public-ip"),
        Observed(PrivateEndpointTarget, AzureInventoryRelationshipArmKind.PrivateEndpoint, AzureInventoryRelationshipArmKind.BackendPoolMember, "CONNECTS_TO", "inventory-private-endpoint"),
        // nsgAllowRule is a subnet→storage heuristic from NSG rule text, not a cited ARM association id.
        Inferred(NsgAllowRule, AzureInventoryRelationshipArmKind.Subnet, AzureInventoryRelationshipArmKind.StorageAccount, "ROUTES_TO", "inventory-nsg-allow-rule", ProvenanceKind.DeterministicInference),
        Observed(VmToNic, AzureInventoryRelationshipArmKind.VirtualMachine, AzureInventoryRelationshipArmKind.NetworkInterface, "CONNECTS_TO", "inventory-vm-nic"),
        Observed(VmssToSubnet, AzureInventoryRelationshipArmKind.VirtualMachineScaleSet, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-vmss-subnet"),
        Observed(VmssToManagedCluster, AzureInventoryRelationshipArmKind.VirtualMachineScaleSet, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-node-pool"),
        Observed(DatabricksWorkspaceToSubnet, AzureInventoryRelationshipArmKind.DatabricksWorkspace, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-databricks-workspace-subnet"),
        Observed(NicToNsg, AzureInventoryRelationshipArmKind.NetworkInterface, AzureInventoryRelationshipArmKind.NetworkSecurityGroup, "APPLIES_TO", "inventory-nic-nsg"),
        Observed(SubnetToNsg, AzureInventoryRelationshipArmKind.Subnet, AzureInventoryRelationshipArmKind.NetworkSecurityGroup, "APPLIES_TO", "inventory-subnet-nsg"),
        Observed(SubnetToRouteTable, AzureInventoryRelationshipArmKind.Subnet, AzureInventoryRelationshipArmKind.RouteTable, "APPLIES_TO", "inventory-subnet-route-table"),
        Observed(
            SubnetToServiceEndpointPolicy,
            AzureInventoryRelationshipArmKind.Subnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-subnet-service-endpoint-policy"),
        Observed(
            DatabricksWorkspaceToNsg,
            AzureInventoryRelationshipArmKind.DatabricksWorkspace,
            AzureInventoryRelationshipArmKind.NetworkSecurityGroup,
            "APPLIES_TO",
            "inventory-databricks-workspace-nsg"),
        Inferred(
            SubnetServiceEndpoint,
            AzureInventoryRelationshipArmKind.Subnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-subnet-service-endpoint",
            ProvenanceKind.DerivedFact),
        Observed(VnetPeering, AzureInventoryRelationshipArmKind.VirtualNetwork, AzureInventoryRelationshipArmKind.VirtualNetwork, "PEERS_WITH", "inventory-vnet-peering"),
        Observed(PeToNic, AzureInventoryRelationshipArmKind.PrivateEndpoint, AzureInventoryRelationshipArmKind.NetworkInterface, "CONNECTS_TO", "inventory-pe-nic"),
        Observed(PeToSubnet, AzureInventoryRelationshipArmKind.PrivateEndpoint, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-pe-subnet"),
        Observed(AgwToBackend, AzureInventoryRelationshipArmKind.ApplicationGateway, AzureInventoryRelationshipArmKind.BackendPoolMember, "CONNECTS_TO", "inventory-agw-backend"),
        Observed(LbToBackend, AzureInventoryRelationshipArmKind.LoadBalancer, AzureInventoryRelationshipArmKind.NetworkInterface, "CONNECTS_TO", "inventory-lb-backend"),
        Observed(PrivateDnsVnetLink, AzureInventoryRelationshipArmKind.PrivateDnsZone, AzureInventoryRelationshipArmKind.VirtualNetwork, "CONNECTS_TO", "inventory-private-dns-vnet"),
        Observed(AppServiceToSubnet, AzureInventoryRelationshipArmKind.AppService, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-appservice-subnet"),
        Observed(
            FlexibleServerToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-flexible-server-subnet"),
        Observed(
            FlexibleServerToPrivateDnsZone,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.PrivateDnsZone,
            "CONNECTS_TO",
            "inventory-flexible-server-private-dns"),
        Observed(
            SqlManagedInstanceToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-sql-managed-instance-subnet"),
        Observed(
            RedisCacheToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-redis-cache-subnet"),
        Observed(
            ApiManagementToSubnet,
            AzureInventoryRelationshipArmKind.AppService,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-apim-subnet"),
        Observed(
            MachineLearningComputeToSubnet,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-ml-compute-subnet"),
        Observed(
            NetAppVolumeToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-netapp-volume-subnet"),
        Observed(
            ContainerGroupToSubnet,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-container-group-subnet"),
        Observed(
            KustoClusterToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-kusto-cluster-subnet"),
        Observed(
            BatchPoolToSubnet,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-batch-pool-subnet"),
        Observed(
            PrivateLinkServiceToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-private-link-service-subnet"),
        Observed(
            PrivateLinkServiceToLoadBalancer,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            "CONNECTS_TO",
            "inventory-private-link-service-load-balancer"),
        Observed(
            FirewallToFirewallPolicy,
            AzureInventoryRelationshipArmKind.AzureFirewall,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-firewall-policy"),
        Observed(
            DnsResolverEndpointToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-dns-resolver-endpoint-subnet"),
        Observed(
            DnsForwardingRulesetToVirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            "CONNECTS_TO",
            "inventory-dns-forwarding-ruleset-vnet"),
        Observed(
            ApplicationGatewayToFirewallPolicy,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-application-gateway-waf-policy"),
        Observed(
            FrontDoorToWebApplicationFirewallPolicy,
            AzureInventoryRelationshipArmKind.FrontDoor,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-front-door-waf-policy"),
        Observed(
            FirewallPolicyToIpGroup,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "REFERENCES",
            "inventory-firewall-policy-ip-group"),
        Observed(
            FirewallPolicyToDestination,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.BackendPoolMember,
            "MAY_ROUTE_TO",
            "inventory-firewall-policy-destination"),
        Observed(
            ExpressRouteConnectionToCircuit,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-express-route-connection-circuit"),
        Observed(
            VirtualHubToVirtualNetwork,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            "CONNECTS_TO",
            "inventory-virtual-hub-vnet"),
        Observed(
            VpnConnectionToLocalNetworkGateway,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-vpn-connection-local-network-gateway"),
        Observed(
            VnetGatewayToRemoteVirtualNetwork,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            "CONNECTS_TO",
            "inventory-vnet-gateway-remote-vnet"),
        Observed(
            NicToApplicationSecurityGroup,
            AzureInventoryRelationshipArmKind.NetworkInterface,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-nic-application-security-group"),
        Observed(
            SqlServerToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-sql-server-vnet-rule-subnet"),
        Observed(
            VirtualNetworkToDdosProtectionPlan,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-vnet-ddos-protection-plan"),
        Observed(
            NatGatewayToPublicIp,
            AzureInventoryRelationshipArmKind.NatGateway,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-nat-gateway-public-ip"),
        Observed(
            NatGatewayToPublicIpPrefix,
            AzureInventoryRelationshipArmKind.NatGateway,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "EXPOSES",
            "inventory-nat-gateway-public-ip-prefix"),
        Observed(
            LoadBalancerToPublicIp,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-load-balancer-public-ip"),
        Observed(
            ApplicationGatewayToPublicIp,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-application-gateway-public-ip"),
        Observed(
            ApplicationGatewayToSubnet,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-application-gateway-frontend-subnet"),
        Observed(
            DnsForwardingRuleToDestination,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.BackendPoolMember,
            "MAY_ROUTE_TO",
            "inventory-dns-forwarding-rule-destination"),
        Observed(
            VirtualHubToGateway,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-virtual-hub-gateway"),
        Observed(
            ExpressRouteGatewayConnectionToCircuit,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-express-route-gateway-connection-circuit"),
        Observed(
            FlowLogToStorage,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-flow-log-storage"),
        Observed(
            FlowLogToTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.NetworkSecurityGroup,
            "CONNECTS_TO",
            "inventory-flow-log-target"),
        Observed(
            VirtualNetworkGatewayToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-virtual-network-gateway-subnet"),
        Observed(
            FirewallToPublicIp,
            AzureInventoryRelationshipArmKind.AzureFirewall,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-firewall-public-ip"),
        Observed(
            BastionToPublicIp,
            AzureInventoryRelationshipArmKind.BastionHost,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-bastion-public-ip"),
        Observed(
            RouteToNextHop,
            AzureInventoryRelationshipArmKind.RouteTable,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "ROUTES_TO",
            "inventory-route-next-hop"),
        Observed(
            NsgRuleToApplicationSecurityGroup,
            AzureInventoryRelationshipArmKind.NetworkSecurityGroup,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "APPLIES_TO",
            "inventory-nsg-rule-application-security-group"),
        Observed(
            DiskEncryptionSetToKeyVault,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-disk-encryption-set-key-vault"),
        Observed(
            PublicIpToPublicIpPrefix,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-public-ip-prefix"),
        Observed(
            TrafficManagerToEndpoint,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.BackendPoolMember,
            "ROUTES_TO",
            "inventory-traffic-manager-endpoint"),
        Observed(
            ExpressRoutePeeringToRouteFilter,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-express-route-peering-route-filter"),
        Observed(
            SqlEncryptionProtectorToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-sql-encryption-protector-key-vault"),
        Observed(
            StorageAccountToKeyVault,
            AzureInventoryRelationshipArmKind.StorageAccount,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-storage-account-key-vault"),
        Observed(
            VirtualRouterToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-virtual-router-subnet"),
        Observed(
            VpnConnectionToVpnSite,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-vpn-connection-vpn-site"),
        Observed(
            EventGridSystemTopicToSource,
            AzureInventoryRelationshipArmKind.EventGridTopic,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-event-grid-system-topic-source"),
        Observed(
            SubnetToNatGateway,
            AzureInventoryRelationshipArmKind.Subnet,
            AzureInventoryRelationshipArmKind.NatGateway,
            "CONNECTS_TO",
            "inventory-subnet-nat-gateway"),
        Observed(
            SynapseManagedPrivateEndpointToTarget,
            AzureInventoryRelationshipArmKind.SynapseWorkspace,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-synapse-managed-private-endpoint-target"),
        Observed(
            HubRouteToNextHop,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "ROUTES_TO",
            "inventory-hub-route-next-hop"),
        Observed(
            ApplicationGatewayToKeyVault,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-application-gateway-key-vault"),
        Observed(
            AppServiceToHostingPlan,
            AzureInventoryRelationshipArmKind.AppService,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-app-service-hosting-plan"),
        Observed(
            ManagedClusterToSubnet,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-managed-cluster-subnet"),
        Observed(
            ContainerAppEnvironmentToSubnet,
            AzureInventoryRelationshipArmKind.ContainerAppEnvironment,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-container-app-environment-subnet"),
        Observed(
            VmToManagedDisk,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-vm-managed-disk"),
        Observed(
            DiskToDiskEncryptionSet,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-disk-disk-encryption-set"),
        Observed(
            SnapshotToSource,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-snapshot-source"),
        Observed(
            StorageAccountToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.StorageAccount,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-storage-account-vnet-rule-subnet"),
        Observed(
            KeyVaultToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.KeyVault,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-key-vault-vnet-rule-subnet"),
        Observed(
            CosmosToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-cosmos-vnet-rule-subnet"),
        Observed(
            CognitiveServicesToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-cognitive-services-vnet-rule-subnet"),
        Observed(
            MessagingNamespaceToVirtualNetworkRuleSubnet,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-messaging-namespace-vnet-rule-subnet"),
        Observed(
            ContainerRegistryToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-container-registry-key-vault"),
        Observed(
            AppConfigurationToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-app-configuration-key-vault"),
        Observed(
            CognitiveServicesToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-cognitive-services-key-vault"),
        Observed(
            CosmosAccountToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-cosmos-account-key-vault"),
        Observed(
            SynapseWorkspaceToStorage,
            AzureInventoryRelationshipArmKind.SynapseWorkspace,
            AzureInventoryRelationshipArmKind.StorageAccount,
            "CONNECTS_TO",
            "inventory-synapse-workspace-storage"),
        Observed(
            MachineLearningWorkspaceToLinkedResource,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-machine-learning-workspace-linked-resource"),
        Observed(
            VirtualNetworkGatewayToPublicIp,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.PublicIpAddress,
            "EXPOSES",
            "inventory-virtual-network-gateway-public-ip"),
        Observed(
            FirewallToVirtualHub,
            AzureInventoryRelationshipArmKind.AzureFirewall,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-firewall-virtual-hub"),
        Observed(
            HubConnectionToRouteTable,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.RouteTable,
            "CONNECTS_TO",
            "inventory-hub-connection-route-table"),
        Observed(AdfLinkedService, AzureInventoryRelationshipArmKind.DataFactory, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-adf-linked-service"),
        Inferred(AdfLinkedServiceInferred, AzureInventoryRelationshipArmKind.DataFactory, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-adf-linked-service-inferred", ProvenanceKind.DeterministicInference),
        Inferred(AdfReadsFrom, AzureInventoryRelationshipArmKind.DataFactory, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CAN_READ", "inventory-adf-reads-from", ProvenanceKind.DerivedFact),
        Inferred(AdfWritesTo, AzureInventoryRelationshipArmKind.DataFactory, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CAN_WRITE", "inventory-adf-writes-to", ProvenanceKind.DerivedFact),
        Observed(DiagnosticToDestination, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-diagnostic-destination"),
        Observed(EventGridToDestination, AzureInventoryRelationshipArmKind.EventGridTopic, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-event-grid-destination"),
        Inferred(LogicAppConnection, AzureInventoryRelationshipArmKind.LogicApp, AzureInventoryRelationshipArmKind.ServiceConnectorTarget, "CONNECTS_TO", "inventory-logic-app-connection", ProvenanceKind.DerivedFact),
        Observed(NetworkConnection, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-network-connection"),
        Observed(WorkflowAction, AzureInventoryRelationshipArmKind.LogicApp, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-workflow-action"),
        Observed(IdentityToRoleAssignment, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "USES_IDENTITY", "inventory-identity-role-assignment"),
        Inferred(AppAuthorizedAccess, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "MAY_ACCESS", "inventory-app-authorized-access", ProvenanceKind.DerivedFact),
        Observed(ObservedDependency, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-observed-dependency"),
        Inferred(SqlDatabasePrincipal, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "MAY_ACCESS", "inventory-sql-database-principal", ProvenanceKind.DerivedFact),
        Inferred(AppToKeyVaultRef, AzureInventoryRelationshipArmKind.AppService, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-app-key-vault-ref", ProvenanceKind.DerivedFact),
        Inferred(HostnameInferredTarget, AzureInventoryRelationshipArmKind.AppService, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-hostname-inferred-target", ProvenanceKind.DeterministicInference),
        Observed(ContainerImage, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-container-image"),
        Inferred(OperatorConfirmedConnection, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-operator-confirmed-connection", ProvenanceKind.HumanAssertion),
        Observed(ServiceConnectorLink, AzureInventoryRelationshipArmKind.AppService, AzureInventoryRelationshipArmKind.ServiceConnectorTarget, "CONNECTS_TO", "inventory-service-connector-link"),
        Observed(SynapseLinkedService, AzureInventoryRelationshipArmKind.SynapseWorkspace, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-synapse-linked-service"),
        Inferred(SynapseLinkedServiceInferred, AzureInventoryRelationshipArmKind.SynapseWorkspace, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-synapse-linked-service-inferred", ProvenanceKind.DeterministicInference),
        Inferred(SynapseReadsFrom, AzureInventoryRelationshipArmKind.SynapseWorkspace, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CAN_READ", "inventory-synapse-reads-from", ProvenanceKind.DerivedFact),
        Inferred(SynapseWritesTo, AzureInventoryRelationshipArmKind.SynapseWorkspace, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CAN_WRITE", "inventory-synapse-writes-to", ProvenanceKind.DerivedFact),
        Observed(AdfTriggerSource, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.DataFactory, "CONNECTS_TO", "inventory-adf-trigger-source"),
        Observed(AdfIntegrationRuntime, AzureInventoryRelationshipArmKind.DataFactory, AzureInventoryRelationshipArmKind.IntegrationRuntime, "CONNECTS_TO", "inventory-adf-integration-runtime"),
        Observed(EventHubCapture, AzureInventoryRelationshipArmKind.EventHub, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-event-hub-capture"),
        Inferred(EventHubMayPublish, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.EventHub, "MAY_ACCESS", "inventory-event-hub-may-publish", ProvenanceKind.DerivedFact),
        Inferred(EventHubMayConsume, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.EventHub, "MAY_ACCESS", "inventory-event-hub-may-consume", ProvenanceKind.DerivedFact),
        Observed(ServiceBusForwardTo, AzureInventoryRelationshipArmKind.ServiceBusQueue, AzureInventoryRelationshipArmKind.ServiceBusQueue, "CONNECTS_TO", "inventory-service-bus-forward-to"),
        Observed(ServiceBusForwardDeadLetterTo, AzureInventoryRelationshipArmKind.ServiceBusQueue, AzureInventoryRelationshipArmKind.ServiceBusQueue, "CONNECTS_TO", "inventory-service-bus-forward-dead-letter"),
        Inferred(ServiceBusMaySend, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.ServiceBusQueue, "MAY_ACCESS", "inventory-service-bus-may-send", ProvenanceKind.DerivedFact),
        Inferred(ServiceBusMayReceive, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.ServiceBusQueue, "MAY_ACCESS", "inventory-service-bus-may-receive", ProvenanceKind.DerivedFact),
        Observed(NatGatewayToSubnet, AzureInventoryRelationshipArmKind.NatGateway, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-nat-gateway-subnet"),
        Observed(FirewallToSubnet, AzureInventoryRelationshipArmKind.AzureFirewall, AzureInventoryRelationshipArmKind.Subnet, "PROTECTS", "inventory-firewall-subnet"),
        Observed(BastionToSubnet, AzureInventoryRelationshipArmKind.BastionHost, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-bastion-subnet"),
        Observed(FrontDoorToOrigin, AzureInventoryRelationshipArmKind.FrontDoor, AzureInventoryRelationshipArmKind.BackendPoolMember, "CONNECTS_TO", "inventory-front-door-origin"),
        Observed(ContainerAppToEnv, AzureInventoryRelationshipArmKind.ContainerApp, AzureInventoryRelationshipArmKind.ContainerAppEnvironment, "CONNECTS_TO", "inventory-container-app-env"),
        Observed(PeDnsZoneGroup, AzureInventoryRelationshipArmKind.PrivateEndpoint, AzureInventoryRelationshipArmKind.PrivateDnsZone, "CONNECTS_TO", "inventory-pe-dns-zone-group"),
        Inferred(PeReachableTarget, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-pe-reachable-target", ProvenanceKind.DerivedFact),
        Observed(
            AvdSessionHostToVm,
            AzureInventoryRelationshipArmKind.VirtualDesktopSessionHost,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            "CONNECTS_TO",
            "inventory-avd-session-host-to-vm"),
        Observed(
            RecoveryServicesProtects,
            AzureInventoryRelationshipArmKind.RecoveryServicesVault,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            "PROTECTS",
            "inventory-recovery-services-protects"),
        Observed(
            RecoveryServicesReplicates,
            AzureInventoryRelationshipArmKind.RecoveryServicesVault,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            "PROTECTS",
            "inventory-recovery-services-replicates"),
        Observed(
            NetworkSecurityPerimeterToResource,
            AzureInventoryRelationshipArmKind.NetworkSecurityPerimeter,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "PROTECTS",
            "inventory-nsp-association"),
        Observed(
            MonitorPrivateLinkScopeToScopedResource,
            AzureInventoryRelationshipArmKind.MonitorPrivateLinkScope,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-ampls-scoped-resource"),
        Observed(
            ManagedClusterToLoadBalancer,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            "CONNECTS_TO",
            "inventory-aks-service-lb"),
        Observed(
            FabricCapacityToWorkspace,
            AzureInventoryRelationshipArmKind.FabricCapacity,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-fabric-capacity-workspace"),
        Observed(
            StaticSiteToLinkedBackend,
            AzureInventoryRelationshipArmKind.StaticWebApp,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-static-site-backend"),
        Observed(
            DiagnosticSettingToStorage,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.StorageAccount,
            "CONNECTS_TO",
            "inventory-diagnostic-setting-storage"),
        Observed(
            DiagnosticSettingToWorkspace,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-diagnostic-setting-workspace"),
        Observed(
            DiagnosticSettingToEventHub,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-diagnostic-setting-event-hub"),
        Observed(
            SqlFailoverGroupToPartner,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-sql-failover-group-partner"),
        Observed(
            ServiceBusDisasterRecoveryToPartner,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            "CONNECTS_TO",
            "inventory-service-bus-disaster-recovery-partner"),
        Observed(
            SearchSharedPrivateLinkToTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-search-shared-private-link-target"),
        Observed(
            VirtualWanToHub,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-virtual-wan-hub"),
        Observed(
            VpnSiteToVirtualWan,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-vpn-site-virtual-wan"),
        Observed(
            AppServiceEnvironmentToSubnet,
            AzureInventoryRelationshipArmKind.AppService,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-app-service-environment-subnet"),
        Observed(
            VmssToLoadBalancerBackendPool,
            AzureInventoryRelationshipArmKind.VirtualMachineScaleSet,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            "CONNECTS_TO",
            "inventory-vmss-load-balancer-backend-pool"),
        Observed(
            FrontDoorSecretToKeyVault,
            AzureInventoryRelationshipArmKind.FrontDoor,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-front-door-secret-key-vault"),
        Observed(
            EventHubNamespaceToCluster,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-event-hub-namespace-cluster"),
        Observed(
            FlexibleServerToSourceServer,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-flexible-server-source"),
        Observed(
            FlexibleServerToKeyVault,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-flexible-server-key-vault"),
        Observed(
            IotHubEndpointToDestination,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-iot-hub-endpoint-destination"),
        Observed(
            ManagedClusterToLogAnalytics,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-managed-cluster-log-analytics"),
        Observed(
            AppServiceCertificateToKeyVault,
            AzureInventoryRelationshipArmKind.AppService,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-app-service-certificate-key-vault"),
        Observed(
            ContainerAppToKeyVault,
            AzureInventoryRelationshipArmKind.ContainerApp,
            AzureInventoryRelationshipArmKind.KeyVault,
            "CONNECTS_TO",
            "inventory-container-app-key-vault"),
        Observed(
            BatchAccountToStorage,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.StorageAccount,
            "CONNECTS_TO",
            "inventory-batch-account-storage"),
        Observed(
            ApiManagementLocationToSubnet,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.Subnet,
            "CONNECTS_TO",
            "inventory-api-management-location-subnet"),
        Observed(
            NicToLoadBalancerBackendPool,
            AzureInventoryRelationshipArmKind.NetworkInterface,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            "CONNECTS_TO",
            "inventory-nic-load-balancer-backend-pool"),
        Observed(
            NicToApplicationGatewayBackendPool,
            AzureInventoryRelationshipArmKind.NetworkInterface,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            "CONNECTS_TO",
            "inventory-nic-application-gateway-backend-pool"),
        Observed(
            NicToGatewayLoadBalancer,
            AzureInventoryRelationshipArmKind.NetworkInterface,
            AzureInventoryRelationshipArmKind.LoadBalancer,
            "CONNECTS_TO",
            "inventory-nic-gateway-load-balancer"),
        Observed(
            VmToAvailabilitySet,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-vm-availability-set"),
        Observed(
            VmToProximityPlacementGroup,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            AzureInventoryRelationshipArmKind.Compute,
            "CONNECTS_TO",
            "inventory-vm-proximity-placement-group"),
        Observed(
            VmToBootDiagnosticsStorage,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            AzureInventoryRelationshipArmKind.StorageAccount,
            "CONNECTS_TO",
            "inventory-vm-boot-diagnostics-storage"),
        Observed(
            DiskToDiskAccess,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-disk-disk-access"),
        Observed(
            RestorePointCollectionToVirtualMachine,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.VirtualMachine,
            "CONNECTS_TO",
            "inventory-restore-point-collection-vm"),
        Observed(
            HostingPlanToAppServiceEnvironment,
            AzureInventoryRelationshipArmKind.AppService,
            AzureInventoryRelationshipArmKind.AppService,
            "CONNECTS_TO",
            "inventory-hosting-plan-app-service-environment"),
        Observed(
            DnsResolverToVirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            "CONNECTS_TO",
            "inventory-dns-resolver-virtual-network"),
        Observed(
            DnsForwardingRulesetToOutboundEndpoint,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-dns-forwarding-ruleset-outbound-endpoint"),
        Observed(
            RoutingIntentToNextHop,
            AzureInventoryRelationshipArmKind.VirtualNetwork,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "ROUTES_TO",
            "inventory-routing-intent-next-hop"),
        Observed(
            EventHubDisasterRecoveryToPartner,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            AzureInventoryRelationshipArmKind.MessagingNamespace,
            "CONNECTS_TO",
            "inventory-event-hub-disaster-recovery-partner"),
        Observed(
            ManagedClusterToApplicationGateway,
            AzureInventoryRelationshipArmKind.Compute,
            AzureInventoryRelationshipArmKind.ApplicationGateway,
            "CONNECTS_TO",
            "inventory-managed-cluster-application-gateway"),
        Observed(
            ResourceToUserAssignedIdentity,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "USES_IDENTITY",
            "inventory-resource-user-assigned-identity"),
        Observed(
            SqlReplicationLinkToPartner,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-sql-replication-link-partner"),
        Observed(
            RedisToLinkedServer,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            AzureInventoryRelationshipArmKind.LinkedServiceTarget,
            "CONNECTS_TO",
            "inventory-redis-linked-server"),
        Observed(
            ApplicationInsightsToWorkspace,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-application-insights-workspace"),
        Observed(
            DataCollectionRuleToDestination,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            AzureInventoryRelationshipArmKind.DiagnosticDestination,
            "CONNECTS_TO",
            "inventory-data-collection-rule-destination"),
        Observed(
            DatabricksAccessConnectorToStorage,
            AzureInventoryRelationshipArmKind.DatabricksWorkspace,
            AzureInventoryRelationshipArmKind.StorageAccount,
            "CONNECTS_TO",
            "inventory-databricks-access-connector-storage"),
        Observed(FirewallPolicyToKeyVault, AzureInventoryRelationshipArmKind.AzureFirewall, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-firewall-policy-key-vault"),
        Observed(FirewallPolicyToBasePolicy, AzureInventoryRelationshipArmKind.AzureFirewall, AzureInventoryRelationshipArmKind.AzureFirewall, "CONNECTS_TO", "inventory-firewall-policy-base-policy"),
        Observed(SqlAuditingToStorage, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-sql-auditing-storage"),
        Observed(SqlManagedInstanceFailoverToPartner, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-sql-mi-failover-partner"),
        Observed(CosmosAccountToRestoreSource, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-cosmos-restore-source"),
        Observed(KustoDatabaseToLeaderCluster, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-kusto-database-leader-cluster"),
        Observed(BatchAccountToKeyVault, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-batch-account-key-vault"),
        Observed(NetAppVolumeToSnapshotPolicy, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-netapp-volume-snapshot-policy"),
        Observed(NetAppVolumeToRemoteVolume, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-netapp-volume-remote-volume"),
        Observed(ManagedClusterToDiskEncryptionSet, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-managed-cluster-disk-encryption-set"),
        Observed(ContainerAppToContainerRegistry, AzureInventoryRelationshipArmKind.ContainerApp, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-container-app-container-registry"),
        Observed(ApimNamedValueToKeyVault, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-apim-named-value-key-vault"),
        Observed(ApimLoggerToDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-apim-logger-destination"),
        Observed(MetricAlertToActionGroup, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-metric-alert-action-group"),
        Observed(MetricAlertToScope, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-metric-alert-scope"),
        Observed(AutoscaleSettingToTarget, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-autoscale-setting-target"),
        Observed(LogAnalyticsLinkedStorage, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-log-analytics-linked-storage"),
        Observed(DataCollectionRuleAssociationToRule, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-dcr-association-rule"),
        Observed(BackupInstanceToDataSource, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-backup-instance-data-source"),
        Observed(ImageTemplateToSharedGallery, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-image-template-shared-gallery"),
        Observed(DiskToSource, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-disk-source"),
        Observed(VmssToProximityPlacementGroup, AzureInventoryRelationshipArmKind.VirtualMachineScaleSet, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-vmss-proximity-placement-group"),
        Observed(VmToDedicatedHost, AzureInventoryRelationshipArmKind.VirtualMachine, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-vm-dedicated-host"),
        Observed(DedicatedHostToHostGroup, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-dedicated-host-host-group"),
        Observed(GalleryImageVersionToSource, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-gallery-image-version-source"),
        Observed(ImageTemplateToSource, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-image-template-source"),
        Observed(PublicIpToDdosProtectionPlan, AzureInventoryRelationshipArmKind.PublicIpAddress, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-public-ip-ddos-plan"),
        Observed(LoadBalancerOutboundRuleToBackendPool, AzureInventoryRelationshipArmKind.LoadBalancer, AzureInventoryRelationshipArmKind.LoadBalancer, "CONNECTS_TO", "inventory-lb-outbound-rule-backend-pool"),
        Observed(LoadBalancerInboundNatToFrontend, AzureInventoryRelationshipArmKind.LoadBalancer, AzureInventoryRelationshipArmKind.LoadBalancer, "CONNECTS_TO", "inventory-lb-inbound-nat-frontend"),
        Observed(ApplicationGatewayListenerToFrontend, AzureInventoryRelationshipArmKind.ApplicationGateway, AzureInventoryRelationshipArmKind.ApplicationGateway, "CONNECTS_TO", "inventory-agw-listener-frontend"),
        Observed(ExpressRoutePortToCircuit, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-expressroute-port-circuit"),
        Observed(ConnectionMonitorToEndpoint, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-connection-monitor-endpoint"),
        Observed(PacketCaptureToTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-packet-capture-target"),
        Observed(NetworkGroupStaticMemberToVirtualNetwork, AzureInventoryRelationshipArmKind.VirtualNetwork, AzureInventoryRelationshipArmKind.VirtualNetwork, "CONNECTS_TO", "inventory-network-group-static-member"),
        Observed(P2sVpnGatewayToVpnServerConfiguration, AzureInventoryRelationshipArmKind.VirtualNetwork, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-p2s-vpn-server-configuration"),
        Observed(SqlDatabaseToElasticPool, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-sql-database-elastic-pool"),
        Observed(SingleServerToSubnet, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-single-server-subnet"),
        Observed(RedisEnterpriseToSubnet, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-redis-enterprise-subnet"),
        Observed(SqlManagedInstanceToPrivateDnsZone, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.PrivateDnsZone, "CONNECTS_TO", "inventory-sql-mi-private-dns-zone"),
        Observed(AdfIntegrationRuntimeToSubnet, AzureInventoryRelationshipArmKind.IntegrationRuntime, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-adf-integration-runtime-subnet"),
        Observed(SynapseIntegrationRuntimeToSubnet, AzureInventoryRelationshipArmKind.IntegrationRuntime, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-synapse-integration-runtime-subnet"),
        Observed(HdInsightToSubnet, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-hdinsight-subnet"),
        Observed(HdInsightToStorage, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-hdinsight-storage"),
        Observed(StreamAnalyticsOutputToTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-stream-analytics-output-target"),
        Observed(StreamAnalyticsInputToSource, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-stream-analytics-input-source"),
        Observed(PurviewToStorage, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-purview-storage"),
        Observed(PurviewToEventHub, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.EventHub, "CONNECTS_TO", "inventory-purview-event-hub"),
        Observed(ProvisioningServiceToIotHub, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.MessagingNamespace, "CONNECTS_TO", "inventory-provisioning-service-iot-hub"),
        Observed(DatabricksWorkspaceToAccessConnector, AzureInventoryRelationshipArmKind.DatabricksWorkspace, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-databricks-workspace-access-connector"),
        Observed(MlOnlineEndpointToCompute, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Compute, "CONNECTS_TO", "inventory-ml-online-endpoint-compute"),
        Observed(EncryptionScopeToKeyVault, AzureInventoryRelationshipArmKind.StorageAccount, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-encryption-scope-key-vault"),
        Observed(LogicWorkflowToIntegrationAccount, AzureInventoryRelationshipArmKind.LogicApp, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-logic-workflow-integration-account"),
        Observed(HybridConnectionToRelay, AzureInventoryRelationshipArmKind.AppService, AzureInventoryRelationshipArmKind.MessagingNamespace, "CONNECTS_TO", "inventory-hybrid-connection-relay"),
        Observed(SpringToRuntimeSubnet, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-spring-runtime-subnet"),
        Observed(SpringToAppSubnet, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-spring-app-subnet"),
        Observed(ServiceFabricToSubnet, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.Subnet, "CONNECTS_TO", "inventory-service-fabric-subnet"),
        Observed(ContainerAppEnvironmentToLogAnalytics, AzureInventoryRelationshipArmKind.ContainerAppEnvironment, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-container-app-environment-log-analytics"),
        Observed(FrontDoorOriginToPrivateLink, AzureInventoryRelationshipArmKind.FrontDoor, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-front-door-origin-private-link"),
        Observed(AfdRouteToOriginGroup, AzureInventoryRelationshipArmKind.FrontDoor, AzureInventoryRelationshipArmKind.FrontDoor, "ROUTES_TO", "inventory-afd-route-origin-group"),
        Observed(ApimBackendToResource, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-apim-backend-resource"),
        Observed(ApimCertificateToKeyVault, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.KeyVault, "CONNECTS_TO", "inventory-apim-certificate-key-vault"),
        Observed(ActionGroupToArmReceiver, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-action-group-arm-receiver"),
        Observed(ActivityLogAlertToActionGroup, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-activity-log-alert-action-group"),
        Observed(ActivityLogAlertToScope, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-activity-log-alert-scope"),
        Observed(ScheduledQueryRuleToActionGroup, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-scheduled-query-rule-action-group"),
        Observed(ScheduledQueryRuleToWorkspace, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-scheduled-query-rule-workspace"),
        Observed(DataCollectionRuleToEndpoint, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-data-collection-rule-endpoint"),
        Observed(LogAnalyticsDataExportToDestination, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-log-analytics-data-export-destination"),
        Observed(AlertProcessingRuleToScope, AzureInventoryRelationshipArmKind.DiagnosticDestination, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-alert-processing-rule-scope"),
        Observed(MaintenanceAssignmentToConfiguration, AzureInventoryRelationshipArmKind.Compute, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-maintenance-assignment-configuration"),
        Observed(BackupInstanceToPolicy, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-backup-instance-policy"),
        Observed(StorageSyncCloudEndpointToStorage, AzureInventoryRelationshipArmKind.StorageAccount, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-storage-sync-cloud-endpoint-storage"),
        Observed(SqlVulnerabilityAssessmentToStorage, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.StorageAccount, "CONNECTS_TO", "inventory-sql-vulnerability-assessment-storage"),
        Observed(PolicyAssignmentToScope, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-policy-assignment-scope"),
        Observed(AppConfigurationReplicaToStore, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.LinkedServiceTarget, "CONNECTS_TO", "inventory-app-configuration-replica-store"),
        Observed(DigitalTwinsToEventHub, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.EventHub, "CONNECTS_TO", "inventory-digital-twins-event-hub"),
        Observed(BotServiceToApplicationInsights, AzureInventoryRelationshipArmKind.LinkedServiceTarget, AzureInventoryRelationshipArmKind.DiagnosticDestination, "CONNECTS_TO", "inventory-bot-service-application-insights"),
    ];

    private static readonly Dictionary<string, AzureInventoryRelationshipAssociationTypeDefinition> Lookup =
        Catalog.ToDictionary(definition => definition.AssociationType, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<AzureInventoryRelationshipAssociationTypeDefinition> All { get; } = Array.AsReadOnly(Catalog);

    public static bool IsKnown(string? associationType)
    {
        if (string.IsNullOrWhiteSpace(associationType))
        {
            return false;
        }

        return Lookup.ContainsKey(associationType);
    }

    public static bool TryGet(
        string? associationType,
        out AzureInventoryRelationshipAssociationTypeDefinition? definition)
    {
        definition = null;

        if (string.IsNullOrWhiteSpace(associationType))
        {
            return false;
        }

        if (!Lookup.TryGetValue(associationType, out AzureInventoryRelationshipAssociationTypeDefinition? found))
        {
            return false;
        }

        definition = found;

        return true;
    }

    public static bool IsVnetPeeringRelationship(string? relationshipType, string? inferenceSource)
    {
        if (!TryGet(VnetPeering, out AzureInventoryRelationshipAssociationTypeDefinition? definition)
            || definition is null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(relationshipType)
            && (relationshipType.Equals(definition.AssociationType, StringComparison.OrdinalIgnoreCase)
                || relationshipType.Equals(definition.DefaultGraphEdgeType, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(inferenceSource)
            && inferenceSource.Equals(definition.DefaultInferenceSource, StringComparison.OrdinalIgnoreCase);
    }

    private static AzureInventoryRelationshipAssociationTypeDefinition Observed(
        string associationType,
        AzureInventoryRelationshipArmKind fromArmKind,
        AzureInventoryRelationshipArmKind toArmKind,
        string graphEdgeType,
        string inferenceSource)
    {
        return Inferred(
            associationType,
            fromArmKind,
            toArmKind,
            graphEdgeType,
            inferenceSource,
            ProvenanceKind.ObservedFact);
    }

    private static AzureInventoryRelationshipAssociationTypeDefinition Inferred(
        string associationType,
        AzureInventoryRelationshipArmKind fromArmKind,
        AzureInventoryRelationshipArmKind toArmKind,
        string graphEdgeType,
        string inferenceSource,
        ProvenanceKind provenanceKind)
    {
        return new AzureInventoryRelationshipAssociationTypeDefinition
        {
            AssociationType = associationType,
            FromArmKind = fromArmKind,
            ToArmKind = toArmKind,
            DefaultProvenanceKind = provenanceKind,
            DefaultGraphEdgeType = graphEdgeType,
            DefaultInferenceSource = inferenceSource,
        };
    }
}
