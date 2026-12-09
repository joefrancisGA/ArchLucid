using ArchLucid.ArtifactSynthesis.Classifiers;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests.Classifiers;

[Trait("Category", "Unit")]
public sealed class AzureInventorySecurityBaselineClassifierTests
{
    [Theory]
    [InlineData("{\"disableLocalAuth\":false}", "Enabled")]
    [InlineData("{\"disableLocalAuth\":true}", "Disabled")]
    [InlineData("{\"disableLocalAuth\":\"false\"}", "Enabled")]
    [InlineData("{\"disableLocalAuth\":\"TRUE\"}", "Disabled")]
    [InlineData("{\"properties.disableLocalAuth\":true}", "Disabled")]
    [InlineData("{}", "InsufficientEvidence")]
    [InlineData("{\"disableLocalAuth\":null}", "InsufficientEvidence")]
    [InlineData("{\"disableLocalAuth\":\"unknown\"}", "InsufficientEvidence")]
    [InlineData("{\"disableLocalAuth\":true,\"properties.disableLocalAuth\":false}", "InsufficientEvidence")]
    [InlineData("{\"disableLocalAuth\":true,\"disableLocalAuth\":false}", "InsufficientEvidence")]
    public void EvaluateEventGridLocalAuthentication_requires_consistent_explicit_evidence(
        string propertiesJson, string expected)
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(propertiesJson);
        AzureInventorySecurityBaselineClassifier.EvaluateEventGridLocalAuthentication(document.RootElement)
            .ToString().Should().Be(expected);
    }

    [Theory]
    [InlineData("topics", "false", "local authentication is enabled")]
    [InlineData("domains", "false", "local authentication is enabled")]
    [InlineData("topics", "null", "Insufficient evidence")]
    [InlineData("domains", "true", null)]
    [InlineData("systemTopics", "false", null)]
    public void ClassifyFromResourcesJson_respects_event_grid_applicability(
        string segment, string value, string? expectedMessage)
    {
        string json = $$"""
            [{"resourceType":"Microsoft.EventGrid/{{segment}}","resourceId":"resource1","properties":{"disableLocalAuth":{{value}} } }]
            """;
        var findings = AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json);

        if (expectedMessage is null)
        {
            findings.Should().BeEmpty();
            return;
        }

        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("event-grid-local-authentication");
        findings[0].Message.Should().Contain(expectedMessage);
    }

    [Theory]
    [InlineData("{\"publicNetworkAccess\":true}", "ManagementEndpointExposed")]
    [InlineData("{\"namedValues\":[{\"properties\":{\"value\":\"inline-secret\"}}]}", "InlineCredentialRisk")]
    [InlineData("{\"publicNetworkAccess\":false,\"virtualNetworkType\":\"Internal\",\"identity\":{\"type\":\"SystemAssigned\"}}", "InsufficientEvidence")]
    [InlineData("{\"publicNetworkAccess\":false,\"virtualNetworkType\":\"Internal\",\"identity\":{\"type\":\"SystemAssigned\"},\"namedValues\":[]}", "SatisfiedForReviewedScope")]
    [InlineData("{}", "InsufficientEvidence")]
    public void EvaluateApiManagementCredentialPosture_distinguishes_inline_and_exposure_without_reading_secrets(
        string propertiesJson, string expected)
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(propertiesJson);
        AzureInventorySecurityBaselineClassifier.EvaluateApiManagementCredentialPosture(document.RootElement)
            .ToString().Should().Be(expected);
    }

    [Fact]
    public void ClassifyFromResourcesJson_flags_apim_inline_named_values()
    {
        const string json =
            """
            [
              {
                "resourceType": "Microsoft.ApiManagement/service",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1",
                "properties": {
                  "publicNetworkAccess": false,
                  "virtualNetworkType": "Internal",
                  "identity": { "type": "SystemAssigned" },
                  "namedValues": [
                    { "name": "inline-issuer", "properties": { "value": "inline" } }
                  ]
                }
              }
            ]
            """;
        var findings = AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json);
        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("api-management-credential-posture");
        findings[0].Message.Should().Contain("inline secrets");
        findings[0].InlineNamedValueNames.Should().Equal("inline-issuer");
    }

    [Fact]
    public void CollectInlineNamedValueNames_returns_names_only_and_never_secret_values()
    {
        const string propertiesJson =
            """
            {
              "namedValues": [
                { "name": "issuer-token", "properties": { "value": "must-not-appear" } },
                { "properties": { "displayName": "backup-key", "value": "also-hidden" } },
                { "name": "kv-bound", "properties": { "keyVault": { "secretIdentifier": "https://vault/secrets/x" } } }
              ]
            }
            """;
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(propertiesJson);
        IReadOnlyList<string> names = AzureInventorySecurityBaselineClassifier.CollectInlineNamedValueNames(document.RootElement);

        names.Should().Equal("issuer-token", "backup-key");
        string serialized = System.Text.Json.JsonSerializer.Serialize(names);
        serialized.Should().NotContain("must-not-appear");
        serialized.Should().NotContain("also-hidden");
    }

    [Fact]
    public void ClassifyFromResourcesJson_emits_insufficient_evidence_when_named_values_not_collected()
    {
        const string json =
            """
            [
              {
                "resourceType": "Microsoft.ApiManagement/service",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1",
                "properties": {
                  "publicNetworkAccess": false,
                  "virtualNetworkType": "Internal",
                  "identity": { "type": "SystemAssigned" }
                }
              }
            ]
            """;
        IReadOnlyList<InventorySecurityBaselineFinding> findings =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json);

        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("api-management-credential-posture");
        findings[0].Message.Should().Contain("Insufficient evidence");
    }

    [Fact]
    public void ClassifyFromResourcesJson_omits_isolated_machine_learning_workspace_with_managed_network_and_identity()
    {
        const string json =
            """
            [
              {
                "resourceType": "Microsoft.MachineLearningServices/workspaces",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1",
                "properties": {
                  "publicNetworkAccess": false,
                  "managedNetwork": { "isolationMode": "AllowOnlyApprovedOutbound" },
                  "identity": { "type": "SystemAssigned" }
                }
              }
            ]
            """;
        AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json).Should().BeEmpty();
    }

    [Fact]
    public void ClassifyFromResourcesJson_flags_machine_learning_workspace_with_public_network()
    {
        const string json =
            """
            [
              {
                "resourceType": "Microsoft.MachineLearningServices/workspaces",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1",
                "properties": {
                  "publicNetworkAccess": true
                }
              }
            ]
            """;
        var findings = AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json);
        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("network-isolation");
        findings[0].Message.Should().Contain("public network access");
    }

    [Fact]
    public void ClassifyFromResourcesJson_flags_storage_account_with_blob_public_access()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/publicsa",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        IReadOnlyList<InventorySecurityBaselineFinding> findings =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson);

        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("data-protection");
        findings[0].ResourceId.Should().Contain("publicsa");
    }

    [Fact]
    public void ClassifyFromResourcesJson_flags_nsg_with_open_admin_ingress()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Network/networkSecurityGroups",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1",
                "properties": {
                  "securityRules": [
                    {
                      "properties": {
                        "access": "Allow",
                        "direction": "Inbound",
                        "sourceAddressPrefix": "*",
                        "destinationPortRange": "3389"
                      }
                    }
                  ]
                }
              }
            ]
            """;

        IReadOnlyList<InventorySecurityBaselineFinding> findings =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson);

        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("network-isolation");
    }

    [Fact]
    public void ClassifyFromResourcesJson_flags_sql_server_with_weak_tls()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Sql/servers",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1",
                "properties": {
                  "minimalTlsVersion": "1.0"
                }
              }
            ]
            """;

        IReadOnlyList<InventorySecurityBaselineFinding> findings =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson);

        findings.Should().ContainSingle();
        findings[0].ControlFamily.Should().Be("encryption");
    }

    [Fact]
    public void ClassifyFromResourcesJson_returns_empty_for_compliant_rows()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/safe",
                "properties": {
                  "allowBlobPublicAccess": false
                }
              }
            ]
            """;

        AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson).Should().BeEmpty();
    }

    [Fact]
    public void ClassifyFromResourcesJson_does_not_flag_non_admin_port_ranges()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Network/networkSecurityGroups",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1",
                "properties": {
                  "securityRules": [
                    {
                      "properties": {
                        "access": "Allow",
                        "direction": "Inbound",
                        "sourceAddressPrefix": "*",
                        "destinationPortRange": "1022-1050"
                      }
                    }
                  ]
                }
              }
            ]
            """;

        AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson).Should().BeEmpty();
    }

    [Fact]
    public void ClassifyFromResourcesJson_marks_name_fallback_on_message()
    {
        const string resourcesJson =
            """
            [
              {
                "resourceType": "Microsoft.Storage/storageAccounts",
                "name": "publicsa",
                "properties": {
                  "allowBlobPublicAccess": true
                }
              }
            ]
            """;

        IReadOnlyList<InventorySecurityBaselineFinding> findings =
            AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(resourcesJson);

        findings.Should().ContainSingle();
        findings[0].ResourceId.Should().Be("publicsa");
        findings[0].Message.Should().Contain("Resource id was not stored; name was used to locate the row.");
    }
}
