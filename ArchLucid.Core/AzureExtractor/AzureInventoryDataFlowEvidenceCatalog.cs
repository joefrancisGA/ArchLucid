using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Code-owned catalog mapping association types to Data Flow evidence families (SN-PE-01).
/// </summary>
public static class AzureInventoryDataFlowEvidenceCatalog
{
    private static readonly AzureInventoryDataFlowEvidenceAssociation[] Catalog =
    [
        Row(AzureInventoryRelationshipAssociationTypes.AdfReadsFrom, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.DeclaredRead, InventoryDiagramRelationshipLabelTexts.PipelineDatasetConfiguredReadObservedReadNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.AdfWritesTo, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.PipelineDatasetConfiguredWriteObservedWriteNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.AdfLinkedService, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.LinkedServiceConfiguredObservedRunNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.AdfLinkedServiceInferred, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Possible, AzureInventoryDataFlowEdgeDirection.Undeclared, "No stored link; hostname or linked-service text was inferred."),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseReadsFrom, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.DeclaredRead, InventoryDiagramRelationshipLabelTexts.PipelineDatasetConfiguredReadObservedReadNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseWritesTo, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.PipelineDatasetConfiguredWriteObservedWriteNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseLinkedService, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.LinkedServiceConfiguredObservedRunNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseLinkedServiceInferred, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Possible, AzureInventoryDataFlowEdgeDirection.Undeclared, "No stored link; hostname or linked-service text was inferred."),
        Row(AzureInventoryRelationshipAssociationTypes.EventGridToDestination, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.EventSubscriptionNamesDestinationObservedDeliveryNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.EventHubCapture, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.CaptureConfiguredObservedCaptureNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceBusForwardTo, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.ServiceBusForwardConfiguredObservedDeliveryNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceBusForwardDeadLetterTo, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, InventoryDiagramRelationshipLabelTexts.ServiceBusForwardDeadLetterConfiguredObservedDeliveryNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.EventHubMayPublish, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayWrite, "Authorization may allow publish. This is not observed messaging."),
        Row(AzureInventoryRelationshipAssociationTypes.EventHubMayConsume, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayRead, InventoryDiagramRelationshipLabelTexts.AuthorizationMayAllowConsumeObservedMessagingNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceBusMaySend, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayWrite, InventoryDiagramRelationshipLabelTexts.AuthorizationMayAllowSendObservedMessagingNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceBusMayReceive, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayRead, InventoryDiagramRelationshipLabelTexts.AuthorizationMayAllowReceiveObservedMessagingNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.AdfTriggerSource, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.AdfTriggerConfiguredObservedRunNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.LogicAppConnection, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.ApiConnectionConfiguredObservedCallNotStored),
        Row(AzureInventoryRelationshipAssociationTypes.AppAuthorizedAccess, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, InventoryDiagramRelationshipLabelTexts.AppAuthorizedAccessLabel),
        Row(AzureInventoryRelationshipAssociationTypes.SqlDatabasePrincipal, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, InventoryDiagramRelationshipLabelTexts.SqlPrincipalAuthorizedAccessLabel),
        Row(AzureInventoryRelationshipAssociationTypes.ObservedDependency, AzureInventoryDataFlowEvidenceFamily.ObservedRuntime, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.Undeclared, "Observed in logs"),
        Row(AzureInventoryRelationshipAssociationTypes.AppToKeyVaultRef, AzureInventoryDataFlowEvidenceFamily.AuthorizedAccess, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, InventoryDiagramRelationshipLabelTexts.AppToKeyVaultRefLabel),
        Row(AzureInventoryRelationshipAssociationTypes.HostnameInferredTarget, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.HostnameInferredTargetLabel),
        Row(AzureInventoryRelationshipAssociationTypes.OperatorConfirmedConnection, AzureInventoryDataFlowEvidenceFamily.HumanConfirmed, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.OperatorConfirmedConnectionLabel),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceConnectorLink, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.Undeclared, InventoryDiagramRelationshipLabelTexts.ServiceConnectorConfiguredLabel),
        Row(AzureInventoryRelationshipAssociationTypes.PeReachableTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.NetworkPath, InventoryDiagramRelationshipLabelTexts.PeReachableTargetInferredLabel),
        Row(AzureInventoryRelationshipAssociationTypes.SubnetServiceEndpoint, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Subnet service endpoint configured for PaaS data plane access in the same resource group."),
        Row(AzureInventoryRelationshipAssociationTypes.FlexibleServerToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Delegated subnet configured for flexible database access."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL managed instance subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.RedisCacheToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Redis cache VNet injection subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.FlexibleServerToPrivateDnsZone, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Flexible server private DNS zone for delegated networking."),
        Row(AzureInventoryRelationshipAssociationTypes.ApiManagementToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management VNet integration subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.MachineLearningComputeToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Machine learning compute cluster subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure NetApp Files volume delegated subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.SubnetToServiceEndpointPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Subnet service endpoint policy attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToNsg, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Databricks workspace NSG parameter binding."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerGroupToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container group VNet injection subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.KustoClusterToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Data Explorer cluster subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.BatchPoolToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Batch pool network configuration subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.PrivateLinkServiceToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Private link service NAT subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.PrivateLinkServiceToLoadBalancer, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Private link service fronting load balancer."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallToFirewallPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Firewall attached policy."),
        Row(AzureInventoryRelationshipAssociationTypes.DnsResolverEndpointToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "DNS private resolver endpoint subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToVirtualNetwork, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "DNS forwarding ruleset VNet link."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToFirewallPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application Gateway WAF policy attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.FrontDoorToWebApplicationFirewallPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Front Door security policy WAF linkage."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallPolicyToIpGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.HighlyLikely, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Firewall policy rule IP group reference."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallPolicyToDestination, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, "Firewall policy application or network rule destination."),
        Row(AzureInventoryRelationshipAssociationTypes.ExpressRouteConnectionToCircuit, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "ExpressRoute gateway connection to circuit."),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualHubToVirtualNetwork, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual WAN hub to spoke VNet connection."),
        Row(AzureInventoryRelationshipAssociationTypes.VpnConnectionToLocalNetworkGateway, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Site-to-site VPN gateway connection to local network gateway."),
        Row(AzureInventoryRelationshipAssociationTypes.VnetGatewayToRemoteVirtualNetwork, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "VNet-to-VNet gateway connection to remote virtual network."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlServerToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL server virtual network rule subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualNetworkToDdosProtectionPlan, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual network DDoS protection plan attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.NatGatewayToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NAT gateway outbound public IP association."),
        Row(AzureInventoryRelationshipAssociationTypes.LoadBalancerToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Load balancer frontend public IP association."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application Gateway frontend public IP association."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application Gateway frontend subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.DnsForwardingRuleToDestination, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, "DNS forwarding rule target DNS server."),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualHubToGateway, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual WAN hub child gateway resource."),
        Row(AzureInventoryRelationshipAssociationTypes.ExpressRouteGatewayConnectionToCircuit, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual WAN Express Route gateway connection to circuit."),
        Excluded(AzureInventoryRelationshipAssociationTypes.NicToApplicationSecurityGroup),
        Excluded(AzureInventoryRelationshipAssociationTypes.NatGatewayToPublicIpPrefix),
        Excluded(AzureInventoryRelationshipAssociationTypes.FlowLogToStorage),
        Excluded(AzureInventoryRelationshipAssociationTypes.FlowLogToTarget),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual network gateway GatewaySubnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Firewall management or data plane public IP."),
        Row(AzureInventoryRelationshipAssociationTypes.BastionToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Bastion host public IP association."),
        Row(AzureInventoryRelationshipAssociationTypes.RouteToNextHop, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Route table route next hop target."),
        Row(AzureInventoryRelationshipAssociationTypes.DiskEncryptionSetToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Disk encryption set key vault reference."),
        Row(AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint, AzureInventoryDataFlowEvidenceFamily.InferredHostname, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.MayAccess, "Traffic Manager profile endpoint target."),
        Row(AzureInventoryRelationshipAssociationTypes.ExpressRoutePeeringToRouteFilter, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "ExpressRoute peering route filter attachment."),
        Excluded(AzureInventoryRelationshipAssociationTypes.NsgRuleToApplicationSecurityGroup),
        Excluded(AzureInventoryRelationshipAssociationTypes.PublicIpToPublicIpPrefix),
        Row(AzureInventoryRelationshipAssociationTypes.SqlEncryptionProtectorToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL TDE encryption protector key vault reference."),
        Row(AzureInventoryRelationshipAssociationTypes.StorageAccountToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Storage account customer-managed key vault reference."),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualRouterToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Route Server subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.VpnConnectionToVpnSite, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual WAN VPN connection to VPN site."),
        Row(AzureInventoryRelationshipAssociationTypes.EventGridSystemTopicToSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Event Grid system topic source resource."),
        Row(AzureInventoryRelationshipAssociationTypes.SubnetToNatGateway, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Subnet NAT gateway attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseManagedPrivateEndpointToTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Synapse managed private endpoint target."),
        Row(AzureInventoryRelationshipAssociationTypes.HubRouteToNextHop, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Probable, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual hub route table next hop."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application Gateway Key Vault certificate reference."),
        Excluded(AzureInventoryRelationshipAssociationTypes.AppServiceToHostingPlan),
        Row(AzureInventoryRelationshipAssociationTypes.ManagedClusterToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "AKS agent pool subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container Apps environment infrastructure subnet."),
        Excluded(AzureInventoryRelationshipAssociationTypes.VmToManagedDisk),
        Row(AzureInventoryRelationshipAssociationTypes.DiskToDiskEncryptionSet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Managed disk or snapshot disk encryption set."),
        Excluded(AzureInventoryRelationshipAssociationTypes.SnapshotToSource),
        Row(AzureInventoryRelationshipAssociationTypes.StorageAccountToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Storage account service endpoint subnet rule."),
        Row(AzureInventoryRelationshipAssociationTypes.KeyVaultToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Key Vault or managed HSM virtual network rule subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.CosmosToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Cosmos DB virtual network rule subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.CognitiveServicesToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Cognitive Services virtual network rule subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.MessagingNamespaceToVirtualNetworkRuleSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Service Bus or Event Hubs virtual network rule subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerRegistryToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container registry customer-managed key vault."),
        Row(AzureInventoryRelationshipAssociationTypes.AppConfigurationToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Configuration customer-managed key vault."),
        Row(AzureInventoryRelationshipAssociationTypes.CognitiveServicesToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Cognitive Services customer-managed key vault."),
        Row(AzureInventoryRelationshipAssociationTypes.CosmosAccountToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Cosmos DB customer-managed key vault key."),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseWorkspaceToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Synapse workspace default data lake storage."),
        Excluded(AzureInventoryRelationshipAssociationTypes.MachineLearningWorkspaceToLinkedResource),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToPublicIp, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual network gateway public IP association."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallToVirtualHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Firewall secured virtual hub attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.HubConnectionToRouteTable, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual hub VNet connection associated route table."),
        Row(AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Resource diagnostic setting storage sink."),
        Row(AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToWorkspace, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Resource diagnostic setting Log Analytics sink."),
        Row(AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToEventHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Resource diagnostic setting Event Hub sink."),
        Excluded(AzureInventoryRelationshipAssociationTypes.SqlFailoverGroupToPartner),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceBusDisasterRecoveryToPartner, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Service Bus geo-disaster recovery partner namespace."),
        Row(AzureInventoryRelationshipAssociationTypes.SearchSharedPrivateLinkToTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "AI Search shared private link target resource."),
        Row(AzureInventoryRelationshipAssociationTypes.VirtualWanToHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual WAN child hub membership."),
        Row(AzureInventoryRelationshipAssociationTypes.VpnSiteToVirtualWan, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "VPN site virtual WAN attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.AppServiceEnvironmentToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Service Environment subnet placement."),
        Row(AzureInventoryRelationshipAssociationTypes.VmssToLoadBalancerBackendPool, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "VMSS load balancer backend pool attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.FrontDoorSecretToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Front Door / CDN secret Key Vault certificate reference."),
        Row(AzureInventoryRelationshipAssociationTypes.EventHubNamespaceToCluster, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Event Hubs dedicated cluster attachment."),
        Excluded(AzureInventoryRelationshipAssociationTypes.FlexibleServerToSourceServer),
        Row(AzureInventoryRelationshipAssociationTypes.FlexibleServerToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Flexible server customer-managed key vault."),
        Excluded(AzureInventoryRelationshipAssociationTypes.IotHubEndpointToDestination),
        Row(AzureInventoryRelationshipAssociationTypes.ManagedClusterToLogAnalytics, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "AKS Container Insights Log Analytics workspace."),
        Row(AzureInventoryRelationshipAssociationTypes.AppServiceCertificateToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Service certificate Key Vault reference."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerAppToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container App secret Key Vault reference."),
        Row(AzureInventoryRelationshipAssociationTypes.BatchAccountToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Batch account auto-storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.ApiManagementLocationToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management additional location subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.NicToLoadBalancerBackendPool, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NIC load balancer backend pool attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.NicToApplicationGatewayBackendPool, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NIC application gateway backend pool attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.NicToGatewayLoadBalancer, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NIC gateway load balancer attachment."),
        Row(AzureInventoryRelationshipAssociationTypes.VmToAvailabilitySet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual machine availability set membership."),
        Row(AzureInventoryRelationshipAssociationTypes.VmToProximityPlacementGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual machine proximity placement group."),
        Row(AzureInventoryRelationshipAssociationTypes.VmToBootDiagnosticsStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual machine boot diagnostics storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.DiskToDiskAccess, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Managed disk private link disk access."),
        Row(AzureInventoryRelationshipAssociationTypes.RestorePointCollectionToVirtualMachine, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Restore point collection source VM."),
        Row(AzureInventoryRelationshipAssociationTypes.HostingPlanToAppServiceEnvironment, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Service plan hosting environment profile."),
        Row(AzureInventoryRelationshipAssociationTypes.DnsResolverToVirtualNetwork, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Private DNS resolver virtual network."),
        Row(AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToOutboundEndpoint, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "DNS forwarding ruleset outbound endpoint."),
        Row(AzureInventoryRelationshipAssociationTypes.RoutingIntentToNextHop, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual hub routing intent next hop."),
        Row(AzureInventoryRelationshipAssociationTypes.EventHubDisasterRecoveryToPartner, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Event Hubs geo-disaster recovery partner namespace."),
        Row(AzureInventoryRelationshipAssociationTypes.ManagedClusterToApplicationGateway, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "AKS ingress application gateway."),
        Excluded(AzureInventoryRelationshipAssociationTypes.ResourceToUserAssignedIdentity),
        Row(AzureInventoryRelationshipAssociationTypes.SqlReplicationLinkToPartner, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL database geo-replication partner."),
        Row(AzureInventoryRelationshipAssociationTypes.RedisToLinkedServer, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Redis geo-replication linked server."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationInsightsToWorkspace, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application Insights Log Analytics workspace."),
        Row(AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToDestination, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Data collection rule destination sink."),
        Row(AzureInventoryRelationshipAssociationTypes.DatabricksAccessConnectorToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Databricks access connector storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallPolicyToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Firewall policy TLS inspection Key Vault certificate."),
        Row(AzureInventoryRelationshipAssociationTypes.FirewallPolicyToBasePolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Firewall policy parent base policy."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlAuditingToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL auditing storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceFailoverToPartner, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL managed instance failover partner."),
        Row(AzureInventoryRelationshipAssociationTypes.CosmosAccountToRestoreSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Cosmos account restore source."),
        Row(AzureInventoryRelationshipAssociationTypes.KustoDatabaseToLeaderCluster, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Kusto follower database leader cluster."),
        Row(AzureInventoryRelationshipAssociationTypes.BatchAccountToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Batch account customer-managed key vault."),
        Row(AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSnapshotPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NetApp volume snapshot policy."),
        Row(AzureInventoryRelationshipAssociationTypes.NetAppVolumeToRemoteVolume, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "NetApp volume replication remote volume."),
        Row(AzureInventoryRelationshipAssociationTypes.ManagedClusterToDiskEncryptionSet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "AKS node pool disk encryption set."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerAppToContainerRegistry, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container App registry server."),
        Row(AzureInventoryRelationshipAssociationTypes.ApimNamedValueToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management named value Key Vault secret."),
        Row(AzureInventoryRelationshipAssociationTypes.ApimLoggerToDestination, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management logger destination."),
        Row(AzureInventoryRelationshipAssociationTypes.MetricAlertToActionGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Metric alert action group."),
        Row(AzureInventoryRelationshipAssociationTypes.MetricAlertToScope, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Metric alert scope resource."),
        Row(AzureInventoryRelationshipAssociationTypes.AutoscaleSettingToTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Autoscale setting target resource."),
        Row(AzureInventoryRelationshipAssociationTypes.LogAnalyticsLinkedStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Log Analytics linked storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.DataCollectionRuleAssociationToRule, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Data collection rule association target rule."),
        Row(AzureInventoryRelationshipAssociationTypes.BackupInstanceToDataSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Backup instance protected data source."),
        Row(AzureInventoryRelationshipAssociationTypes.ImageTemplateToSharedGallery, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Image template shared gallery image."),
        Row(AzureInventoryRelationshipAssociationTypes.DiskToSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Managed disk copy source."),
        Row(AzureInventoryRelationshipAssociationTypes.VmssToProximityPlacementGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "VMSS proximity placement group."),
        Row(AzureInventoryRelationshipAssociationTypes.VmToDedicatedHost, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Virtual machine dedicated host."),
        Row(AzureInventoryRelationshipAssociationTypes.DedicatedHostToHostGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Dedicated host parent host group."),
        Row(AzureInventoryRelationshipAssociationTypes.GalleryImageVersionToSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Gallery image version source."),
        Row(AzureInventoryRelationshipAssociationTypes.ImageTemplateToSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Image template source image."),
        Row(AzureInventoryRelationshipAssociationTypes.PublicIpToDdosProtectionPlan, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Public IP DDoS protection plan."),
        Row(AzureInventoryRelationshipAssociationTypes.LoadBalancerOutboundRuleToBackendPool, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Load balancer outbound rule backend pool."),
        Row(AzureInventoryRelationshipAssociationTypes.LoadBalancerInboundNatToFrontend, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Load balancer inbound NAT frontend."),
        Row(AzureInventoryRelationshipAssociationTypes.ApplicationGatewayListenerToFrontend, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Application gateway listener frontend."),
        Row(AzureInventoryRelationshipAssociationTypes.ExpressRoutePortToCircuit, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "ExpressRoute port circuit."),
        Row(AzureInventoryRelationshipAssociationTypes.ConnectionMonitorToEndpoint, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Connection monitor endpoint resource."),
        Row(AzureInventoryRelationshipAssociationTypes.PacketCaptureToTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Packet capture target."),
        Row(AzureInventoryRelationshipAssociationTypes.NetworkGroupStaticMemberToVirtualNetwork, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Network Manager static member virtual network."),
        Row(AzureInventoryRelationshipAssociationTypes.P2sVpnGatewayToVpnServerConfiguration, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Point-to-site VPN server configuration."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlDatabaseToElasticPool, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL database elastic pool."),
        Row(AzureInventoryRelationshipAssociationTypes.SingleServerToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Single-server VNet subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.RedisEnterpriseToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Redis Enterprise subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceToPrivateDnsZone, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL managed instance private DNS zone."),
        Row(AzureInventoryRelationshipAssociationTypes.AdfIntegrationRuntimeToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Data Factory integration runtime subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.SynapseIntegrationRuntimeToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Synapse integration runtime subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.HdInsightToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "HDInsight role subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.HdInsightToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "HDInsight storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.StreamAnalyticsOutputToTarget, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Stream Analytics output resource."),
        Row(AzureInventoryRelationshipAssociationTypes.StreamAnalyticsInputToSource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Stream Analytics input resource."),
        Row(AzureInventoryRelationshipAssociationTypes.PurviewToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Purview managed storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.PurviewToEventHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Purview managed Event Hubs namespace."),
        Row(AzureInventoryRelationshipAssociationTypes.ProvisioningServiceToIotHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Device Provisioning Service linked IoT Hub."),
        Row(AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToAccessConnector, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Databricks workspace access connector."),
        Row(AzureInventoryRelationshipAssociationTypes.MlOnlineEndpointToCompute, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Machine Learning online endpoint compute."),
        Row(AzureInventoryRelationshipAssociationTypes.EncryptionScopeToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Storage encryption scope key vault."),
        Row(AzureInventoryRelationshipAssociationTypes.LogicWorkflowToIntegrationAccount, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Logic App integration account."),
        Row(AzureInventoryRelationshipAssociationTypes.HybridConnectionToRelay, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Service hybrid connection relay."),
        Row(AzureInventoryRelationshipAssociationTypes.SpringToRuntimeSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Spring Apps runtime subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.SpringToAppSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Azure Spring Apps app subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.ServiceFabricToSubnet, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Service Fabric managed cluster subnet."),
        Row(AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToLogAnalytics, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Container Apps environment Log Analytics workspace."),
        Row(AzureInventoryRelationshipAssociationTypes.FrontDoorOriginToPrivateLink, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Front Door origin private link."),
        Row(AzureInventoryRelationshipAssociationTypes.AfdRouteToOriginGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Front Door route origin group."),
        Row(AzureInventoryRelationshipAssociationTypes.ApimBackendToResource, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management backend resource."),
        Row(AzureInventoryRelationshipAssociationTypes.ApimCertificateToKeyVault, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "API Management certificate Key Vault secret."),
        Row(AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Action group Logic App, function, or automation receiver."),
        Row(AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToActionGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Activity log alert action group."),
        Row(AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToScope, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Activity log alert scope."),
        Row(AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToActionGroup, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Scheduled query rule action group."),
        Row(AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToWorkspace, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Scheduled query rule Log Analytics workspace."),
        Row(AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToEndpoint, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Data collection rule endpoint."),
        Row(AzureInventoryRelationshipAssociationTypes.LogAnalyticsDataExportToDestination, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Log Analytics data export destination."),
        Row(AzureInventoryRelationshipAssociationTypes.AlertProcessingRuleToScope, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Alert processing rule scope."),
        Excluded(AzureInventoryRelationshipAssociationTypes.MaintenanceAssignmentToConfiguration),
        Row(AzureInventoryRelationshipAssociationTypes.BackupInstanceToPolicy, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Backup instance policy."),
        Row(AzureInventoryRelationshipAssociationTypes.StorageSyncCloudEndpointToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Storage Sync cloud endpoint storage account."),
        Row(AzureInventoryRelationshipAssociationTypes.SqlVulnerabilityAssessmentToStorage, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "SQL vulnerability assessment storage account."),
        Excluded(AzureInventoryRelationshipAssociationTypes.PolicyAssignmentToScope),
        Row(AzureInventoryRelationshipAssociationTypes.AppConfigurationReplicaToStore, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "App Configuration replica parent store."),
        Row(AzureInventoryRelationshipAssociationTypes.DigitalTwinsToEventHub, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Digital Twins Event Hub endpoint."),
        Row(AzureInventoryRelationshipAssociationTypes.BotServiceToApplicationInsights, AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.NetworkPath, "Bot Application Insights resource."),
        Row(AzureInventoryRelationshipAssociationTypes.AgwToBackend, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, "Routes to"),
        Row(AzureInventoryRelationshipAssociationTypes.FrontDoorToOrigin, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, "Routes to"),
        Row(AzureInventoryRelationshipAssociationTypes.LbToBackend, AzureInventoryDataFlowEvidenceFamily.DeclaredMovement, PathConfidenceBand.Confirmed, AzureInventoryDataFlowEdgeDirection.DeclaredWrite, "Configured route. This is not observed traffic."),
        Excluded(AzureInventoryRelationshipAssociationTypes.DiagnosticToDestination),
        Excluded(AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget),
        Excluded(AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet),
        Excluded(AzureInventoryRelationshipAssociationTypes.NicToSubnet),
        Excluded(AzureInventoryRelationshipAssociationTypes.VnetPeering),
        Excluded(AzureInventoryRelationshipAssociationTypes.NsgAllowRule),
        Excluded(AzureInventoryRelationshipAssociationTypes.SubnetToRouteTable),
        Excluded(AzureInventoryRelationshipAssociationTypes.SubnetToNsg),
        Excluded(AzureInventoryRelationshipAssociationTypes.NicToNsg),
        Excluded("inventory-route-table-route"),
        Excluded("inventory-nsg-policy-attachment"),
        Excluded(AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup),
        Excluded(AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink),
        Excluded(AzureInventoryRelationshipAssociationTypes.NatGatewayToSubnet),
        Excluded(AzureInventoryRelationshipAssociationTypes.FirewallToSubnet),
        Excluded(AzureInventoryRelationshipAssociationTypes.IdentityToRoleAssignment),
    ];

    private static readonly Dictionary<string, AzureInventoryDataFlowEvidenceAssociation> LookupByKey =
        BuildLookup();

    public static IReadOnlyList<AzureInventoryDataFlowEvidenceAssociation> AllIncludedOnDataFlow =>
        Catalog.Where(row => row.IncludeOnDataFlow).ToList();

    public static bool TryGetDataFlowEvidence(
        string? associationTypeOrInferenceSource,
        out AzureInventoryDataFlowEvidenceAssociation? evidence)
    {
        evidence = null;

        if (string.IsNullOrWhiteSpace(associationTypeOrInferenceSource))
        {
            return false;
        }

        string lookupKey = associationTypeOrInferenceSource.Trim();

        if (AzureInventoryInferenceSourceQualifier.TryGetBaseSource(lookupKey, out string baseSource))
        {
            lookupKey = baseSource;
        }

        if (LookupByKey.TryGetValue(lookupKey, out AzureInventoryDataFlowEvidenceAssociation? found))
        {
            evidence = found;

            return true;
        }

        return false;
    }

    public static bool IncludeOnDataFlow(string? associationType, string? inferenceSource)
    {
        if (TryGetDataFlowEvidence(associationType, out AzureInventoryDataFlowEvidenceAssociation? fromType)
            && fromType is not null
            && fromType.IncludeOnDataFlow)
        {
            return true;
        }

        if (TryGetDataFlowEvidence(inferenceSource, out AzureInventoryDataFlowEvidenceAssociation? fromInference)
            && fromInference is not null
            && fromInference.IncludeOnDataFlow)
        {
            return true;
        }

        return false;
    }

    private static AzureInventoryDataFlowEvidenceAssociation Row(
        string associationType,
        AzureInventoryDataFlowEvidenceFamily family,
        PathConfidenceBand defaultBand,
        AzureInventoryDataFlowEdgeDirection direction,
        string diagramLabel)
    {
        return new AzureInventoryDataFlowEvidenceAssociation
        {
            AssociationType = associationType,
            Family = family,
            DefaultBand = defaultBand,
            Direction = direction,
            DiagramLabel = diagramLabel,
            IncludeOnDataFlow = true,
        };
    }

    private static AzureInventoryDataFlowEvidenceAssociation Excluded(string associationType)
    {
        return new AzureInventoryDataFlowEvidenceAssociation
        {
            AssociationType = associationType,
            Family = AzureInventoryDataFlowEvidenceFamily.DeclaredMovement,
            DefaultBand = PathConfidenceBand.InsufficientEvidence,
            Direction = AzureInventoryDataFlowEdgeDirection.Undeclared,
            DiagramLabel = string.Empty,
            IncludeOnDataFlow = false,
        };
    }

    private static Dictionary<string, AzureInventoryDataFlowEvidenceAssociation> BuildLookup()
    {
        Dictionary<string, AzureInventoryDataFlowEvidenceAssociation> lookup =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryDataFlowEvidenceAssociation row in Catalog)
        {
            lookup[row.AssociationType] = row;

            if (AzureInventoryRelationshipAssociationTypes.TryGet(row.AssociationType, out AzureInventoryRelationshipAssociationTypeDefinition? definition)
                && definition is not null)
            {
                lookup[definition.DefaultInferenceSource] = row;
            }
        }

        return lookup;
    }
}
