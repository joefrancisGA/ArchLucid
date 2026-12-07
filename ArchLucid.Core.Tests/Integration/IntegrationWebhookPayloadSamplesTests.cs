using System.Text.Json;

using ArchLucid.Core.Integration;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Integration;

/// <summary>
///     Guards CLI simulate-webhook synthetic payloads against committed integration-event schemas.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class IntegrationWebhookPayloadSamplesTests
{
    [Fact]
    public void CreatePayload_governance_approval_submitted_matches_committed_schema()
    {
        object payload = IntegrationWebhookPayloadSamples.CreatePayload(
            IntegrationEventTypes.GovernanceApprovalSubmittedV1);

        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(payload, IntegrationEventJson.Options);

        using JsonDocument document = JsonDocument.Parse(utf8);
        JsonElement root = document.RootElement;

        string[] required =
        [
            "schemaVersion",
            "tenantId",
            "workspaceId",
            "projectId",
            "approvalRequestId",
            "runId",
            "manifestVersion",
            "sourceEnvironment",
            "targetEnvironment",
            "requestedBy"
        ];

        foreach (string name in required)
        {
            root.TryGetProperty(name, out _).Should().BeTrue($"required property '{name}' must exist");
        }

        root.TryGetProperty("submittedBy", out _).Should().BeFalse("publisher uses requestedBy, not submittedBy");
    }

    [Theory]
    [InlineData(
        IntegrationEventTypes.SeatReservationReleasedV1,
        "seat-reservation-released.v1.schema.json")]
    [InlineData(
        IntegrationEventTypes.TrialLifecycleEmailV1,
        "trial-lifecycle-email.v1.schema.json")]
    [InlineData(
        IntegrationEventTypes.BillingMarketplaceWebhookReceivedV1,
        "billing-marketplace-webhook-received.v1.schema.json")]
    public void CreatePayload_matches_committed_schema_for_recently_wired_types(
        string eventType,
        string schemaFileName)
    {
        byte[] utf8 = IntegrationWebhookPayloadSamples.CreatePayloadUtf8(eventType);

        using JsonDocument payloadDoc = JsonDocument.Parse(utf8);
        AssertRequiredSchemaPropertiesPresent(schemaFileName, payloadDoc.RootElement);
    }

    private static void AssertRequiredSchemaPropertiesPresent(string schemaFileName, JsonElement payloadRoot)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "schemas", "integration-events", schemaFileName);

        File.Exists(path).Should().BeTrue($"schema file must be copied to test output: {path}");

        using JsonDocument schemaDoc = JsonDocument.Parse(File.ReadAllText(path));

        if (!schemaDoc.RootElement.TryGetProperty("required", out JsonElement requiredElement)
            || requiredElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (string? name in requiredElement.EnumerateArray().Select(nameElement => nameElement.GetString()))
        {
            name.Should().NotBeNullOrWhiteSpace();
            payloadRoot.TryGetProperty(name!, out _).Should().BeTrue(
                $"required property '{name}' must exist for {schemaFileName}");
        }
    }
}
