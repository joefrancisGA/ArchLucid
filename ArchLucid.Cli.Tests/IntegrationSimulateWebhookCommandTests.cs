using System.Text.Json;

using ArchLucid.Cli.Commands;
using ArchLucid.Core.Integration;

namespace ArchLucid.Cli.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class IntegrationSimulateWebhookCommandTests
{
    [Theory]
    [InlineData(IntegrationEventTypes.SeatReservationReleasedV1, "No synthetic payload is wired")]
    [InlineData(IntegrationEventTypes.TrialLifecycleEmailV1, "No synthetic payload is wired")]
    [InlineData(IntegrationEventTypes.BillingMarketplaceWebhookReceivedV1, "No synthetic payload is wired")]
    [InlineData("unknown-event", "Unknown event type alias")]
    public async Task Invalid_or_unsupported_type_returns_structured_usage_error(string eventType, string expectedMessage)
    {
        bool previousJson = CliExecutionContext.JsonOutput;
        TextWriter previousError = Console.Error;
        using StringWriter error = new();

        try
        {
            CliExecutionContext.JsonOutput = true;
            Console.SetError(error);

            int exitCode = await IntegrationSimulateWebhookCommand.RunAsync(
                ["--event-type", eventType, "--target-url", "https://example.invalid/webhook"]);

            Assert.Equal(CliExitCode.UsageError, exitCode);
            using JsonDocument json = JsonDocument.Parse(error.ToString());
            Assert.False(json.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal(exitCode, json.RootElement.GetProperty("exitCode").GetInt32());
            Assert.Equal("invalid_event_type", json.RootElement.GetProperty("error").GetString());
            Assert.Contains(expectedMessage, json.RootElement.GetProperty("message").GetString());
        }
        finally
        {
            Console.SetError(previousError);
            CliExecutionContext.JsonOutput = previousJson;
        }
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("file:///tmp/webhook.json")]
    public async Task Invalid_target_url_returns_structured_usage_error(string targetUrl)
    {
        bool previousJson = CliExecutionContext.JsonOutput;
        TextWriter previousError = Console.Error;
        using StringWriter error = new();

        try
        {
            CliExecutionContext.JsonOutput = true;
            Console.SetError(error);

            int exitCode = await IntegrationSimulateWebhookCommand.RunAsync(
                ["--event-type", "RunCompleted", "--target-url", targetUrl]);

            Assert.Equal(CliExitCode.UsageError, exitCode);
            using JsonDocument json = JsonDocument.Parse(error.ToString());
            Assert.Equal(exitCode, json.RootElement.GetProperty("exitCode").GetInt32());
            Assert.Equal("invalid_url", json.RootElement.GetProperty("error").GetString());
        }
        finally
        {
            Console.SetError(previousError);
            CliExecutionContext.JsonOutput = previousJson;
        }
    }
}
