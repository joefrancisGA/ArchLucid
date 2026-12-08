using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Application.AzureExtractor;
using ArchLucid.Core.AzureExtractor;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;
[Trait("Category", "Unit")]

public sealed class HostedAzureExtractorZipBuilderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildZip_omits_never_show_arm_types_from_resources_json_but_preserves_associations(bool managementGroupScope)
    {
        const string prefix = "/subscriptions/sub/resourceGroups/rg/providers/";
        const string nicId = prefix + "Microsoft.Network/networkInterfaces/pe-nic";
        const string peId = prefix + "Microsoft.Network/privateEndpoints/pe1";
        IReadOnlyList<HostedAzureArmResourceRecord> resources =
        [
            new("Microsoft.Network/privateEndpoints", peId, "pe1", "eastus", null, null,
                new Dictionary<string, object?> { ["networkInterfaces"] = nicId }),
            new("Microsoft.Network/networkInterfaces", nicId, "pe-nic", "eastus", null, null,
                new Dictionary<string, object?> { ["provisioningState"] = "Succeeded" }),
            new("Microsoft.ManagedIdentity/userAssignedIdentities", prefix + "Microsoft.ManagedIdentity/userAssignedIdentities/mi1", "mi1", "eastus", null, null,
                new Dictionary<string, object?> { ["principalId"] = "principal-1" }),
            new("Microsoft.Network/privateDnsZones/virtualNetworkLinks", prefix + "Microsoft.Network/privateDnsZones/zone1/virtualNetworkLinks/link1", "link1", "eastus", null, null,
                new Dictionary<string, object?> { ["registrationEnabled"] = false }),
            new("Microsoft.Network/virtualNetworks/virtualNetworkPeerings", prefix + "Microsoft.Network/virtualNetworks/vnet1/virtualNetworkPeerings/peer1", "peer1", "eastus", null, null,
                new Dictionary<string, object?> { ["peeringState"] = "Connected" }),
        ];
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            managementGroupScope ? null : "sub",
            resources,
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            networkAssociations: [new(peId, nicId, "peToNic")],
            managementGroupId: managementGroupScope ? "corp" : null);

        using MemoryStream stream = new(zipBytes);
        AzureExtractorPackageInventoryReadResult inventory = AzureExtractorPackageInventoryReader.TryReadFromZip(stream);
        Assert.True(inventory.Succeeded);
        Assert.Equal(2, inventory.Resources.Count);
        Assert.Contains(inventory.Resources, row => row.AzureResourceId == peId);
        Assert.Contains(inventory.Resources, row => row.AzureResourceId == nicId);
        Assert.DoesNotContain(inventory.Resources, row => row.ResourceType.Contains("virtualNetworkLinks", StringComparison.Ordinal));
        Assert.DoesNotContain(inventory.Resources, row => row.ResourceType.Contains("userAssignedIdentities", StringComparison.Ordinal));

        Assert.Equal("Succeeded", Assert.Single(inventory.Resources, row => row.AzureResourceId == nicId).Properties["provisioningState"]);
        JsonElement association = Assert.Single(inventory.NetworkAssociations);
        Assert.Equal(peId, association.GetProperty("fromResourceId").GetString());
        Assert.Equal(nicId, association.GetProperty("toResourceId").GetString());
        stream.Position = 0;
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream manifestStream = archive.GetEntry("manifest.json")!.Open();
        using JsonDocument manifest = JsonDocument.Parse(manifestStream);
        Assert.Equal(2, manifest.RootElement.GetProperty("resourceCount").GetInt32());
    }

    [Fact]
    public void BuildZip_contains_manifest_resources_and_policy_compliance_entries()
    {
        HostedAzureArmResourceRecord resource = new(
            "Microsoft.Compute/virtualMachines",
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            "vm1",
            "eastus",
            null,
            null,
            new Dictionary<string, object?> { ["provisioningState"] = "Succeeded" });

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [resource],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"));

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        Assert.NotNull(archive.GetEntry("manifest.json"));
        Assert.NotNull(archive.GetEntry("resources.json"));
        Assert.NotNull(archive.GetEntry("policy-compliance.json"));
        Assert.NotNull(archive.GetEntry(AzureExtractorPackageZipEntryNames.FederatedCredentials));
        Assert.NotNull(archive.GetEntry("README.txt"));

        stream.Position = 0;

        (AzureExtractorNormalizedManifest? manifest, string? error) =
            AzureExtractorManifestReader.TryReadNormalizedFromZip(stream);

        Assert.Null(error);
        Assert.NotNull(manifest);
        Assert.Equal(2, manifest!.SchemaVersion);
        Assert.Equal("11111111-1111-1111-1111-111111111111", manifest.SubscriptionId);
        Assert.Null(manifest.SubscriptionName);
    }

    [Fact]
    public void BuildZip_writes_normalized_subscription_name()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            "  Contoso Production  ");

        using MemoryStream stream = new(zipBytes);

        (AzureExtractorNormalizedManifest? manifest, string? error) =
            AzureExtractorManifestReader.TryReadNormalizedFromZip(stream);

        Assert.Null(error);
        Assert.NotNull(manifest);
        Assert.Equal("Contoso Production", manifest!.SubscriptionName);
    }

    [Fact]
    public void BuildZip_manifest_is_schema_version_2()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "22222222-2222-2222-2222-222222222222",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: true,
            DateTimeOffset.UtcNow);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream manifestStream = archive.GetEntry("manifest.json")!.Open();
        using StreamReader reader = new(manifestStream);
        string json = reader.ReadToEnd();

        using JsonDocument document = JsonDocument.Parse(json);
        Assert.Equal(2, document.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("actualCostSummary").ValueKind);
    }

    [Fact]
    public void BuildZip_writes_actual_cost_summary_when_provided()
    {
        HostedAzureActualCostSummary summary = new(
            12.75,
            "USD",
            "MonthToDate",
            [new HostedAzureActualCostServiceBreakdownRow("Storage", 12.75)]);

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "22222222-2222-2222-2222-222222222222",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: true,
            DateTimeOffset.UtcNow,
            actualCostSummary: summary);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream manifestStream = archive.GetEntry("manifest.json")!.Open();
        using StreamReader reader = new(manifestStream);
        string json = reader.ReadToEnd();

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement actualCost = document.RootElement.GetProperty("actualCostSummary");

        Assert.Equal(12.75, actualCost.GetProperty("TotalActualCostUsd").GetDouble());
        Assert.Equal("USD", actualCost.GetProperty("CurrencyCode").GetString());
        Assert.Equal(1, actualCost.GetProperty("BreakdownByServiceName").GetArrayLength());
    }

    [Fact]
    public void BuildZip_writes_policy_json_when_policy_documents_are_provided()
    {
        using JsonDocument definition = JsonDocument.Parse(
            """{"id":"/providers/Microsoft.Authorization/policyDefinitions/audit-storage","name":"audit-storage"}""");

        using JsonDocument assignment = JsonDocument.Parse(
            """{"id":"/subscriptions/sub/providers/Microsoft.Authorization/policyAssignments/assign1","name":"assign1"}""");

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "22222222-2222-2222-2222-222222222222",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.UtcNow,
            policyDefinitionDocuments: [definition.RootElement.Clone()],
            policyAssignmentDocuments: [assignment.RootElement.Clone()]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        Assert.NotNull(archive.GetEntry("policy.json"));
    }

    [Fact]
    public void BuildZip_manifest_includes_management_group_scope()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            subscriptionId: null,
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            managementGroupId: "corp-prod");

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream manifestStream = archive.GetEntry("manifest.json")!.Open();
        using StreamReader reader = new(manifestStream);
        string json = reader.ReadToEnd();

        using JsonDocument document = JsonDocument.Parse(json);
        Assert.Equal("corp-prod", document.RootElement.GetProperty("managementGroupId").GetString());
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("subscriptionId").ValueKind);
        Assert.Equal(
            "/providers/Microsoft.Management/managementGroups/corp-prod",
            document.RootElement.GetProperty("scope").GetString());

        stream.Position = 0;

        (AzureExtractorNormalizedManifest? manifest, string? error) =
            AzureExtractorManifestReader.TryReadNormalizedFromZip(stream);

        Assert.Null(error);
        Assert.NotNull(manifest);
        Assert.Equal(string.Empty, manifest!.SubscriptionId);
    }

    [Fact]
    public void BuildZip_preserves_diagnostic_log_categories_and_enabled_states()
    {
        byte[] bytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [], false, DateTimeOffset.UtcNow,
            diagnosticSettings:
            [
                new HostedAzureArmDiagnosticSettingRecord(
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.EventGrid/topics/topic",
                    "diag", "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/ws", null, null)
                {
                    Logs = [new("DeliveryFailures", null, true), new("PublishFailures", null, false)],
                },
            ]);
        using MemoryStream stream = new(bytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream entry = archive.GetEntry(AzureExtractorPackageZipEntryNames.DiagnosticSettings)!.Open();
        using JsonDocument document = JsonDocument.Parse(entry);
        var logs = AzureInventoryDiagnosticLogCategory.Read(document.RootElement[0]);
        Assert.NotNull(logs);
        Assert.Equal(2, logs!.Count);
        Assert.Equal("DeliveryFailures", logs[0].Category);
        Assert.True(logs[0].Enabled);
        Assert.Equal("PublishFailures", logs[1].Category);
        Assert.False(logs[1].Enabled);
    }

    [Fact]
    public void BuildZip_writes_policy_and_diagnostic_companion_entries()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            policyAssignments:
            [
                new HostedAzureArmPolicyAssignmentRecord(
                    "/providers/Microsoft.Management/managementGroups/corp",
                    "/providers/Microsoft.Authorization/policyDefinitions/audit-storage",
                    "assign1",
                    "/providers/Microsoft.Management/managementGroups/corp/providers/Microsoft.Authorization/policyAssignments/assign1"),
            ],
            diagnosticSettings:
            [
                new HostedAzureArmDiagnosticSettingRecord(
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
                    "diag-to-law",
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/ws1",
                    null,
                    null),
            ]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream policyStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.PolicyAssignments)!.Open();
        using StreamReader policyReader = new(policyStream);
        using JsonDocument policyDocument = JsonDocument.Parse(policyReader.ReadToEnd());
        Assert.Equal("assign1", policyDocument.RootElement[0].GetProperty("name").GetString());

        using Stream diagnosticStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.DiagnosticSettings)!.Open();
        using StreamReader diagnosticReader = new(diagnosticStream);
        using JsonDocument diagnosticDocument = JsonDocument.Parse(diagnosticReader.ReadToEnd());
        Assert.Equal("diag-to-law", diagnosticDocument.RootElement[0].GetProperty("name").GetString());
    }

    [Fact]
    public void BuildZip_writes_defender_summary_companion_entries()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            defenderSummaries:
            [
                new HostedAzureArmDefenderSummaryRecord
                {
                    ResourceId = "/subscriptions/11111111-1111-1111-1111-111111111111",
                    SecureScore = 72,
                },
            ]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream defenderStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.DefenderSummary)!.Open();
        using StreamReader defenderReader = new(defenderStream);
        using JsonDocument defenderDocument = JsonDocument.Parse(defenderReader.ReadToEnd());
        Assert.Equal(72, defenderDocument.RootElement[0].GetProperty("secureScore").GetInt32());
    }

    [Fact]
    public void BuildZip_writes_adf_linked_service_companion_entries()
    {
        AzureInventoryAdfLinkedServiceRow row = new()
        {
            FactoryResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1",
            LinkedServiceResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1/linkedservices/BlobLS",
            LinkedServiceName = "BlobLS",
            LinkedServiceType = "AzureBlobStorage",
            TargetHost = "sa1.blob.core.windows.net",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            adfLinkedServices: [row]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream adfStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfLinkedServices)!.Open();
        using StreamReader adfReader = new(adfStream);
        using JsonDocument adfDocument = JsonDocument.Parse(adfReader.ReadToEnd());
        Assert.Equal("BlobLS", adfDocument.RootElement[0].GetProperty("linkedServiceName").GetString());
    }

    [Fact]
    public void BuildZip_writes_adf_extended_metadata_companion_entries()
    {
        const string factoryId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";

        AzureInventoryAdfTriggerRow trigger = new()
        {
            FactoryResourceId = factoryId,
            TriggerResourceId = $"{factoryId}/triggers/ScheduleTrigger",
            TriggerName = "ScheduleTrigger",
            TriggerType = "ScheduleTrigger",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        AzureInventoryAdfIntegrationRuntimeRow integrationRuntime = new()
        {
            FactoryResourceId = factoryId,
            IntegrationRuntimeResourceId = $"{factoryId}/integrationruntimes/AutoResolveIntegrationRuntime",
            Name = "AutoResolveIntegrationRuntime",
            Kind = "Managed",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        AzureInventoryAdfDataflowRow dataflow = new()
        {
            FactoryResourceId = factoryId,
            DataflowResourceId = $"{factoryId}/dataflows/df1",
            DataflowName = "df1",
            SourceLinkedServiceNames = ["BlobLS"],
            SinkLinkedServiceNames = ["SqlLS"],
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            adfTriggers: [trigger],
            adfIntegrationRuntimes: [integrationRuntime],
            adfDataflows: [dataflow]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream triggerStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfTriggers)!.Open();
        using StreamReader triggerReader = new(triggerStream);
        using JsonDocument triggerDocument = JsonDocument.Parse(triggerReader.ReadToEnd());
        Assert.Equal("ScheduleTrigger", triggerDocument.RootElement[0].GetProperty("triggerName").GetString());

        using Stream runtimeStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfIntegrationRuntimes)!.Open();
        using StreamReader runtimeReader = new(runtimeStream);
        using JsonDocument runtimeDocument = JsonDocument.Parse(runtimeReader.ReadToEnd());
        Assert.Equal("AutoResolveIntegrationRuntime", runtimeDocument.RootElement[0].GetProperty("name").GetString());

        using Stream dataflowStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfDataflows)!.Open();
        using StreamReader dataflowReader = new(dataflowStream);
        using JsonDocument dataflowDocument = JsonDocument.Parse(dataflowReader.ReadToEnd());
        Assert.Equal("df1", dataflowDocument.RootElement[0].GetProperty("dataflowName").GetString());
    }

    [Fact]
    public void BuildZip_writes_adf_dataset_and_pipeline_flow_companion_entries()
    {
        AzureInventoryAdfDatasetRow dataset = new()
        {
            FactoryResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1",
            DatasetResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1/datasets/SourceDs",
            DatasetName = "SourceDs",
            LinkedServiceName = "BlobLS",
        };

        AzureInventoryAdfPipelineFlowRow flow = new()
        {
            FactoryResourceId = dataset.FactoryResourceId,
            PipelineResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1/pipelines/p1",
            PipelineName = "p1",
            ActivityName = "CopyBlob",
            ActivityType = "Copy",
            FlowDirection = AzureInventoryAdfPipelineFlowDirection.Read,
            DatasetName = "SourceDs",
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            adfDatasets: [dataset],
            adfPipelineFlows: [flow]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream datasetStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfDatasets)!.Open();
        using StreamReader datasetReader = new(datasetStream);
        using JsonDocument datasetDocument = JsonDocument.Parse(datasetReader.ReadToEnd());
        Assert.Equal("SourceDs", datasetDocument.RootElement[0].GetProperty("datasetName").GetString());

        using Stream flowStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.AdfPipelineFlows)!.Open();
        using StreamReader flowReader = new(flowStream);
        using JsonDocument flowDocument = JsonDocument.Parse(flowReader.ReadToEnd());
        Assert.Equal("Read", flowDocument.RootElement[0].GetProperty("flowDirection").GetString());
    }

    [Fact]
    public void BuildZip_writes_diagram_enrichment_companion_entries()
    {
        const string topicId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.EventGrid/topics/orders";
        const string workflowId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Logic/workflows/notify";
        const string namespaceId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/ehns1";

        AzureInventoryEventGridSubscriptionRow eventGridSubscription = new()
        {
            SourceResourceId = topicId,
            SubscriptionName = "to-storage",
            DestinationKind = "StorageQueue",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        AzureInventoryLogicAppConnectionRow logicAppConnection = new()
        {
            WorkflowResourceId = workflowId,
            WorkflowName = "notify",
            ConnectionName = "azureblob",
            ConnectionResourceId =
                "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Web/connections/azureblob",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        AzureInventoryMessagingAssociationRow messagingAssociation = new()
        {
            ParentResourceId = namespaceId,
            ChildResourceId = $"{namespaceId}/eventhubs/orders",
            ChildName = "orders",
            ChildType = AzureInventoryMessagingAssociationTypes.EventHub,
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            eventGridSubscriptions: [eventGridSubscription],
            logicAppConnections: [logicAppConnection],
            messagingAssociations: [messagingAssociation]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream eventGridStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.EventGridSubscriptions)!.Open();
        using StreamReader eventGridReader = new(eventGridStream);
        using JsonDocument eventGridDocument = JsonDocument.Parse(eventGridReader.ReadToEnd());
        Assert.Equal("to-storage", eventGridDocument.RootElement[0].GetProperty("subscriptionName").GetString());

        using Stream logicAppStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.LogicAppConnections)!.Open();
        using StreamReader logicAppReader = new(logicAppStream);
        using JsonDocument logicAppDocument = JsonDocument.Parse(logicAppReader.ReadToEnd());
        Assert.Equal("azureblob", logicAppDocument.RootElement[0].GetProperty("connectionName").GetString());

        using Stream messagingStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.MessagingAssociations)!.Open();
        using StreamReader messagingReader = new(messagingStream);
        using JsonDocument messagingDocument = JsonDocument.Parse(messagingReader.ReadToEnd());
        Assert.Equal("orders", messagingDocument.RootElement[0].GetProperty("childName").GetString());
    }

    [Fact]
    public void BuildZip_round_trips_service_bus_forward_target_names()
    {
        const string namespaceId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.ServiceBus/namespaces/sbns";

        AzureInventoryMessagingAssociationRow topic = new()
        {
            ParentResourceId = namespaceId,
            ChildResourceId = $"{namespaceId}/topics/orders",
            ChildName = "orders",
            ChildType = AzureInventoryMessagingAssociationTypes.ServiceBusTopic,
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
            ForwardToName = "archive",
            ForwardDeadLetteredMessagesToName = "deadletters",
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            messagingAssociations: [topic]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream messagingStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.MessagingAssociations)!.Open();
        using StreamReader messagingReader = new(messagingStream);
        using JsonDocument messagingDocument = JsonDocument.Parse(messagingReader.ReadToEnd());

        bool parsed = AzureInventoryMessagingAssociationParser.TryParse(
            messagingDocument.RootElement[0],
            out AzureInventoryMessagingAssociationRow? row,
            out string? error);

        Assert.True(parsed, error);
        Assert.Equal("archive", row!.ForwardToName);
        Assert.Equal("deadletters", row.ForwardDeadLetteredMessagesToName);
        Assert.Null(row.CaptureStorageAccountId);
    }

    [Fact]
    public void BuildZip_writes_paas_child_association_companion_entries()
    {
        const string serverId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";

        AzureInventoryPaasChildAssociationRow association = new()
        {
            ParentResourceId = serverId,
            ChildResourceId = $"{serverId}/databases/appdb",
            ChildName = "appdb",
            ChildType = AzureInventoryPaasChildAssociationTypes.SqlDatabase,
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            paasChildAssociations: [association]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream paasStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.PaasChildAssociations)!.Open();
        using StreamReader paasReader = new(paasStream);
        using JsonDocument paasDocument = JsonDocument.Parse(paasReader.ReadToEnd());
        Assert.Equal("appdb", paasDocument.RootElement[0].GetProperty("childName").GetString());
    }

    [Fact]
    public void BuildZip_writes_service_connector_and_app_setting_companion_entries()
    {
        const string appId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Web/sites/app1";
        const string sqlId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";

        AzureInventoryServiceConnectorLinkRow serviceConnectorLink = new()
        {
            SourceResourceId = appId,
            LinkerName = "sql-link",
            LinkerResourceId = $"{appId}/providers/Microsoft.ServiceLinker/linkers/sql-link",
            TargetResourceId = sqlId,
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        AzureInventoryAppSettingHostRow appSettingHost = new()
        {
            SiteResourceId = appId,
            SettingName = "SqlConnection",
            Host = "sql1.database.windows.net",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            serviceConnectorLinks: [serviceConnectorLink],
            appSettingHosts: [appSettingHost]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream connectorStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.ServiceConnectorLinks)!.Open();
        using StreamReader connectorReader = new(connectorStream);
        using JsonDocument connectorDocument = JsonDocument.Parse(connectorReader.ReadToEnd());
        Assert.Equal("sql-link", connectorDocument.RootElement[0].GetProperty("linkerName").GetString());

        Assert.NotNull(archive.GetEntry(AzureExtractorPackageZipEntryNames.AppSettingsHosts));
    }

    [Fact]
    public void BuildZip_manifest_includes_app_settings_not_collected_warning_when_requested()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            collectionWarnings:
            [
                AzureInventoryRelationshipCompletenessWarningCodes.AppSettingsNotCollectedHostedGetOnly,
            ]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream manifestStream = archive.GetEntry("manifest.json")!.Open();
        using StreamReader reader = new(manifestStream);
        using JsonDocument document = JsonDocument.Parse(reader.ReadToEnd());

        string[] warnings = document.RootElement.GetProperty("warnings")
            .EnumerateArray()
            .Select(element => element.GetString())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();

        Assert.Contains(AzureInventoryRelationshipCompletenessWarningCodes.AppSettingsNotCollectedHostedGetOnly, warnings);
        Assert.Null(archive.GetEntry(AzureExtractorPackageZipEntryNames.AppSettingsHosts));
    }

    [Fact]
    public void BuildZip_replaces_classified_secrets_before_the_package_is_written()
    {
        const string connectionSecret = "Server=sql.example;Password=package-hunter";
        const string connectionId = "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Web/connections/blob";
        string connections = $$"""
            { "blob": { "connectionId": "{{connectionId}}", "parameterValues": { "accessKey": "package-access-key" } } }
            """;
        HostedAzureArmResourceRecord resource = new(
            "Microsoft.Web/sites",
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Web/sites/app1",
            "app1",
            "eastus",
            null,
            null,
            new Dictionary<string, object?>
            {
                ["connectionString"] = connectionSecret,
                ["parameters.$connections.value"] = connections,
                ["provisioningState"] = "Succeeded",
            });

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [resource],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"));

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream resourcesStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.Resources)!.Open();
        using StreamReader reader = new(resourcesStream);
        string resourcesJson = reader.ReadToEnd();

        Assert.Contains(AzureExtractorPackageSecretPathCatalog.Placeholder, resourcesJson, StringComparison.Ordinal);
        Assert.Contains(connectionId, resourcesJson, StringComparison.Ordinal);
        Assert.Contains("Succeeded", resourcesJson, StringComparison.Ordinal);
        Assert.DoesNotContain(connectionSecret, resourcesJson, StringComparison.Ordinal);
        Assert.DoesNotContain("package-hunter", resourcesJson, StringComparison.Ordinal);
        Assert.DoesNotContain("package-access-key", resourcesJson, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildZip_writes_forensic_arm_resource_documents_entry()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string document =
            """{"id":"ARM","type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded","supportsHttpsTrafficOnly":true}}""";
        AzureInventoryForensicArmResourceDocumentRow forensicRow = new()
        {
            ResourceId = armId,
            ResourceType = "Microsoft.Storage/storageAccounts",
            CaptureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.List,
            Status = AzureInventoryForensicArmResourceDocumentStatuses.Succeeded,
            DocumentJson = document,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            forensicArmResourceDocuments: [forensicRow]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream forensicStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments)!.Open();
        using StreamReader reader = new(forensicStream);
        string forensicJson = reader.ReadToEnd();

        Assert.Contains(armId, forensicJson, StringComparison.Ordinal);
        Assert.Contains("supportsHttpsTrafficOnly", forensicJson, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildZip_writes_spilled_forensic_arm_document_to_package_entry()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string document =
            """{"id":"ARM","type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded","padding":"xxxxxxxxxx"}}""";
        string spillEntry = AzureInventoryForensicArmResourceDocumentSpillPaths.BuildEntryPath(armId);
        AzureInventoryForensicArmResourceDocumentRow forensicRow = new()
        {
            ResourceId = armId,
            ResourceType = "Microsoft.Storage/storageAccounts",
            CaptureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet,
            Status = AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage,
            DocumentJson = document,
            PackageSpillEntry = spillEntry,
        };

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            forensicArmResourceDocuments: [forensicRow]);

        using MemoryStream stream = new(zipBytes);
        AzureExtractorPackageInventoryReadResult inventory = AzureExtractorPackageInventoryReader.TryReadFromZip(stream);

        Assert.True(inventory.Succeeded);
        Assert.True(inventory.ForensicArmResourceDocumentsFilePresent);
        AzureInventoryForensicArmResourceDocumentRow resolved = Assert.Single(inventory.ForensicArmResourceDocuments);
        Assert.Equal(armId, resolved.ResourceId);
        Assert.Equal(spillEntry, resolved.PackageSpillEntry);
        Assert.Contains("padding", resolved.DocumentJson, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendManifestWarnings_merges_warnings_without_dropping_entries()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            Array.Empty<HostedAzureArmResourceRecord>(),
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            collectionWarnings: ["existing-warning"]);

        byte[] patched = HostedAzureExtractorZipBuilder.AppendManifestWarnings(
            zipBytes,
            [AzureInventoryComprehensiveCollectionWarningCodes.PackageByteSizeLarge]);

        using MemoryStream stream = new(patched);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream manifestStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Open();
        using StreamReader reader = new(manifestStream);
        string manifestJson = reader.ReadToEnd();

        Assert.Contains("existing-warning", manifestJson, StringComparison.Ordinal);
        Assert.Contains(AzureInventoryComprehensiveCollectionWarningCodes.PackageByteSizeLarge, manifestJson, StringComparison.Ordinal);
        Assert.NotNull(archive.GetEntry(AzureExtractorPackageZipEntryNames.Resources));
    }
}
