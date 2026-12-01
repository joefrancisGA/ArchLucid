using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

using Xunit;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryNeverShowArmTypesTests
{
    [Fact]
    public void Arm_type_catalog_cannot_be_mutated()
    {
        IList<string> names = (IList<string>)AzureInventoryNeverShowArmTypes.CatalogArmTypes;
        Assert.IsNotType<string[]>(names);
        string original = names[0];

        try
        {
            Action replace = () => names[0] = "DifferentName";
            replace.Should().Throw<NotSupportedException>();
            names[0].Should().Be(original);
        }
        finally
        {
            if (!string.Equals(names[0], original, StringComparison.Ordinal))
                names[0] = original;
        }
    }

    [Fact]
    public void Type_suffix_catalog_cannot_be_mutated()
    {
        IList<string> names = (IList<string>)AzureInventoryNeverShowArmTypes.ResourceTypeLastSegmentSuffixes;
        Assert.IsNotType<string[]>(names);
        string original = names[0];

        try
        {
            Action replace = () => names[0] = "DifferentName";
            replace.Should().Throw<NotSupportedException>();
            names[0].Should().Be(original);
        }
        finally
        {
            if (!string.Equals(names[0], original, StringComparison.Ordinal))
                names[0] = original;
        }
    }

    [Theory]
    [InlineData("Microsoft.Network/privateDnsZones/virtualNetworkLinks")]
    [InlineData("Microsoft.Network/dnsForwardingRulesets/virtualNetworkLinks")]
    [InlineData("Microsoft.Network/virtualNetworks/virtualNetworkPeerings")]
    [InlineData("microsoft.network/virtualnetworks/virtualnetworkpeerings")]
    [InlineData("virtualnetworkpeerings")]
    [InlineData("microsoft.network/privatednszones/virtualnetworklinks")]
    [InlineData("Microsoft.Portal/dashboards")]
    [InlineData("Microsoft.OperationalInsights/workspaces")]
    [InlineData("Microsoft.Insights/activityLogAlerts")]
    [InlineData("microsoft.insights/activitylogalerts")]
    [InlineData("activitylogalerts")]
    [InlineData("Microsoft.Insights/metricAlerts")]
    [InlineData("microsoft.insights/metricalerts")]
    [InlineData("metricalerts")]
    [InlineData("Microsoft.Insights/workbooks")]
    [InlineData("microsoft.insights/workbooks")]
    [InlineData("workbooks")]
    [InlineData("Microsoft.AlertsManagement/smartDetectorAlertRules")]
    [InlineData("microsoft.alertsmanagement/smartdetectoralertrules")]
    [InlineData("smartdetectoralertrules")]
    [InlineData("Microsoft.Insights/scheduledQueryRules")]
    [InlineData("microsoft.insights/scheduledqueryrules")]
    [InlineData("scheduledqueryrules")]
    [InlineData("Microsoft.Insights/actionGroups")]
    [InlineData("microsoft.insights/actiongroups")]
    [InlineData("actiongroups")]
    [InlineData("Microsoft.Insights/dataCollectionRules")]
    [InlineData("microsoft.insights/datacollectionrules")]
    [InlineData("datacollectionrules")]
    [InlineData("Microsoft.OperationsManagement/solutions")]
    [InlineData("microsoft.operationsmanagement/solutions")]
    [InlineData("solutions")]
    [InlineData("Microsoft.Network/enterprisePolicies")]
    [InlineData("microsoft.network/enterprisepolicies")]
    [InlineData("enterprisepolicies")]
    [InlineData("Microsoft.Network/dnszones")]
    [InlineData("Microsoft.Network/privateDnsZones")]
    [InlineData("Microsoft.Network/dnsResolvers")]
    [InlineData("Microsoft.Network/firewallPolicies")]
    [InlineData("microsoft.network/firewallpolicies")]
    [InlineData("firewallpolicies")]
    [InlineData("Microsoft.Network/networkIntentPolicies")]
    [InlineData("microsoft.network/networkintentpolicies")]
    [InlineData("networkintentpolicies")]
    [InlineData("Microsoft.Network/networkWatchers")]
    [InlineData("microsoft.network/networkwatchers")]
    [InlineData("networkwatchers")]
    [InlineData("Microsoft.Network/networkWatchers/flowLogs")]
    [InlineData("microsoft.network/networkwatchers/flowlogs")]
    [InlineData("flowlogs")]
    [InlineData("Microsoft.ManagedIdentity/userAssignedIdentities")]
    [InlineData("microsoft.managedidentity/userassignedidentities")]
    [InlineData("userassignedidentities")]
    [InlineData("Microsoft.Automation/automationAccounts")]
    [InlineData("microsoft.automation/automationaccounts")]
    [InlineData("automationaccounts")]
    [InlineData("Microsoft.Automation/automationAccounts/runbooks")]
    [InlineData("microsoft.automation/automationaccounts/runbooks")]
    [InlineData("runbooks")]
    [InlineData("Microsoft.Compute/virtualMachines/extensions/versions")]
    [InlineData("Microsoft.Automation/automationAccounts/runbooks/versions")]
    [InlineData("versions")]
    [InlineData("Microsoft.Compute/virtualMachines/extensions")]
    [InlineData("Microsoft.Compute/virtualMachineScaleSets/extensions")]
    [InlineData("Microsoft.Compute/disks")]
    [InlineData("microsoft.compute/disks")]
    [InlineData("disks")]
    [InlineData("Microsoft.Compute/sshPublicKeys")]
    [InlineData("microsoft.compute/sshpublickeys")]
    [InlineData("sshpublickeys")]
    [InlineData("Microsoft.HybridCompute/machines/extensions")]
    [InlineData("Microsoft.Maintenance/maintenanceConfigurations")]
    [InlineData("Microsoft.Maintenance/configurationAssignments")]
    [InlineData("Microsoft.Web/serverFarms")]
    [InlineData("microsoft.web/serverfarms")]
    [InlineData("serverfarms")]
    [InlineData("Microsoft.Example/widgets/extensions")]
    public void ShouldOmitFromInventory_returns_true_for_omitted_types(string resourceType)
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitFromInventory(resourceType).Should().BeTrue();
    }

    [Theory]
    [InlineData("Microsoft.Network/virtualNetworks")]
    [InlineData("Microsoft.Compute/virtualMachines")]
    [InlineData("Microsoft.Storage/storageAccounts")]
    [InlineData(null)]
    [InlineData("")]
    public void ShouldOmitFromInventory_returns_false_for_visible_inventory_types(string? resourceType)
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitFromInventory(resourceType).Should().BeFalse();
    }

    [Theory]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1/virtualNetworkLinks/link1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-a/virtualNetworkPeerings/peer-to-b")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationsManagement/solutions/Security")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationsManagement/solutions/Containers")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/log1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/activityLogAlerts/alert1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/metricAlerts/cpu-alert")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/workbooks/wb1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.AlertsManagement/smartDetectorAlertRules/rule1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/scheduledQueryRules/rule1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/actionGroups/ops-ag")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/dataCollectionRules/dcr1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/enterprisePolicies/policy1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/serverFarms/plan1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/disks/disk1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.AlertsManagement/smartDetectorAlertRules/failure-anomalies")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/sshPublicKeys/vm-ssh-key")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/fwp1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkIntentPolicies/nip1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkWatchers/NW")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkWatchers/NW/flowLogs/flowlog1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/uai1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Automation/automationAccounts/aa1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Automation/automationAccounts/aa1/runbooks/rb1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1/extensions/ext1/versions/1.0")]
    public void ShouldOmitAzureResourceId_returns_true_for_never_show_arm_ids(string azureResourceId)
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitAzureResourceId(azureResourceId).Should().BeTrue();
    }

    [Theory]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1")]
    [InlineData(null)]
    [InlineData("")]
    public void ShouldOmitAzureResourceId_returns_false_for_visible_arm_ids(string? azureResourceId)
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitAzureResourceId(azureResourceId).Should().BeFalse();
    }

    [Fact]
    public void ShouldOmitResource_retainIdentityDiagramArmTypes_keeps_managed_identity_resources()
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitResource(
                "Microsoft.ManagedIdentity/userAssignedIdentities",
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/app",
                retainIdentityDiagramArmTypes: true)
            .Should()
            .BeFalse();
    }

    [Theory]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql-prod/databases/master")]
    [InlineData("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/managedInstances/mi-prod/databases/master")]
    public void ShouldOmitResource_omits_sql_server_master_database_resources(string azureResourceId)
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitResource(
                "Microsoft.Sql/servers/databases",
                azureResourceId)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void ShouldOmitResource_keeps_user_sql_databases_visible()
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitResource(
                "Microsoft.Sql/servers/databases",
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql-prod/databases/appdb")
            .Should()
            .BeFalse();
    }

    [Fact]
    public void ShouldOmitResource_uses_arm_id_when_resource_type_is_missing()
    {
        AzureInventoryNeverShowArmTypes.ShouldOmitResource(
                null,
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationsManagement/solutions/Security")
            .Should()
            .BeTrue();

        AzureInventoryNeverShowArmTypes.ShouldOmitResource(
                string.Empty,
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1/virtualNetworkLinks/link1")
            .Should()
            .BeTrue();
    }
}
