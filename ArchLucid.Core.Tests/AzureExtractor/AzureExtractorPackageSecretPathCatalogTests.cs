using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureExtractorPackageSecretPathCatalogTests
{
    private const string ConnectionSecret = "Server=sql.example;Password=hunter2";

    private const string AppSettingSecret = "AccountKey=abc123secret";

    private const string LogicAppAccessKey = "logic-app-access-key-value";

    [Fact]
    public void RedactProperties_replaces_connection_string_and_omits_the_original_value()
    {
        Dictionary<string, object?> properties = new(StringComparer.Ordinal)
        {
            ["connectionString"] = ConnectionSecret,
            ["primaryConnectionString"] = ConnectionSecret,
            ["connectionState"] = "Connected",
            ["provisioningState"] = "Succeeded",
        };

        IReadOnlyDictionary<string, object?> redacted =
            AzureExtractorPackageSecretPathCatalog.RedactProperties(properties);

        redacted["connectionString"].Should().Be(AzureExtractorPackageSecretPathCatalog.Placeholder);
        redacted["primaryConnectionString"].Should().Be(AzureExtractorPackageSecretPathCatalog.Placeholder);
        redacted["connectionState"].Should().Be("Connected");
        redacted["provisioningState"].Should().Be("Succeeded");
        string packed = string.Join('\n', redacted.Values);

        packed.Should().NotContain(ConnectionSecret);
        packed.Should().NotContain("hunter2");
    }

    [Fact]
    public void RedactProperties_replaces_logic_app_connection_secrets_and_keeps_the_connection_id()
    {
        const string connectionId = "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Web/connections/blob";
        string connections = $$"""
            {
              "blob": {
                "connectionId": "{{connectionId}}",
                "connectionName": "blob",
                "parameterValues": {
                  "accountName": "logs",
                  "accessKey": "{{LogicAppAccessKey}}"
                }
              }
            }
            """;
        Dictionary<string, object?> properties = new(StringComparer.Ordinal)
        {
            ["parameters.$connections.value"] = connections,
        };

        IReadOnlyDictionary<string, object?> redacted =
            AzureExtractorPackageSecretPathCatalog.RedactProperties(properties);
        string json = (string)redacted["parameters.$connections.value"]!;

        json.Should().Contain(connectionId);
        json.Should().Contain("logs");
        json.Should().Contain(AzureExtractorPackageSecretPathCatalog.Placeholder);
        json.Should().NotContain(LogicAppAccessKey);
    }

    [Fact]
    public void RedactProperties_replaces_app_setting_secrets_and_keeps_non_secret_settings()
    {
        const string keyVaultReference = "@Microsoft.KeyVault(SecretUri=https://kv1.vault.azure.net/secrets/cert)";
        string appSettings = $$"""
            [
              { "name": "SQL_PASSWORD", "value": "{{AppSettingSecret}}" },
              { "name": "WEBSITE_NODE_DEFAULT_VERSION", "value": "1" },
              { "name": "passwordlessAuth", "value": "enabled" },
              { "name": "VaultRef", "value": "{{keyVaultReference}}" }
            ]
            """;
        Dictionary<string, object?> properties = new(StringComparer.Ordinal)
        {
            ["appSettings"] = appSettings,
        };

        IReadOnlyDictionary<string, object?> redacted =
            AzureExtractorPackageSecretPathCatalog.RedactProperties(properties);
        string json = (string)redacted["appSettings"]!;

        json.Should().Contain(AzureExtractorPackageSecretPathCatalog.Placeholder);
        json.Should().Contain("WEBSITE_NODE_DEFAULT_VERSION");
        json.Should().Contain("\"value\":\"1\"");
        json.Should().Contain("\"value\":\"enabled\"");
        json.Should().Contain(keyVaultReference);
        json.Should().NotContain(AppSettingSecret);
        json.Should().NotContain("abc123secret");
    }

    [Fact]
    public void RedactProperties_returns_an_empty_bag_when_properties_are_null()
    {
        IReadOnlyDictionary<string, object?> redacted =
            AzureExtractorPackageSecretPathCatalog.RedactProperties(null);

        redacted.Should().BeEmpty();
    }

    [Fact]
    public void Shared_redactor_still_uses_the_hash_and_snapshot_token()
    {
        AzureExtractorSensitivePropertyRedactor.RedactValue("super-secret")
            .Should()
            .Be("[REDACTED]");
    }

    [Fact]
    public void RedactArmResourceDocument_replaces_connection_string_in_properties()
    {
        const string secret = "Password=forensic-hunter";
        string arm = $$"""
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Web/sites/app1", "type": "Microsoft.Web/sites", "properties": { "connectionString": "{{secret}}" } }
            """;

        string redacted = AzureExtractorPackageSecretPathCatalog.RedactArmResourceDocument(arm);

        redacted.Should().Contain(AzureExtractorPackageSecretPathCatalog.Placeholder);
        redacted.Should().NotContain(secret);
    }
}
