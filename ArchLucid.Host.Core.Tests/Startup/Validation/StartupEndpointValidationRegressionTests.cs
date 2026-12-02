using ArchLucid.Host.Core.Startup.Validation.Rules;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Host.Core.Tests.Startup.Validation;

[Trait("Category", "Unit")]
public sealed class StartupEndpointValidationRegressionTests
{
    [Theory]
    [InlineData(null, "https://example.queue.core.windows.net", "jobs", "ArtifactLargePayload:AzureBlobServiceUri")]
    [InlineData("https://example.blob.core.windows.net", null, "", "BackgroundJobs:QueueName")]
    [InlineData("https://storage.example.test", null, "jobs", "BackgroundJobs:QueueServiceUri")]
    [InlineData("https://example.blob.core.windows.net", "not-a-uri", "jobs", "BackgroundJobs:QueueServiceUri")]
    [InlineData("not-a-uri", "https://example.queue.core.windows.net", "jobs", "ArtifactLargePayload:AzureBlobServiceUri")]
    [InlineData("https://example.blob.core.windows.net", null, "jobs", null)]
    [InlineData("https://storage.example.test", "https://queue.example.test", "jobs", null)]
    public void Durable_jobs_validate_the_endpoints_and_queue_used_by_composition(
        string? blobEndpoint,
        string? queueEndpoint,
        string queueName,
        string? expectedErrorKey)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ArchLucid:StorageProvider"] = "Sql",
                ["BackgroundJobs:Mode"] = "Durable",
                ["BackgroundJobs:QueueName"] = queueName,
                ["BackgroundJobs:QueueServiceUri"] = queueEndpoint,
                ["ArtifactLargePayload:BlobProvider"] = "AzureBlob",
                ["ArtifactLargePayload:AzureBlobServiceUri"] = blobEndpoint,
            }).Build();
        List<string> errors = [];

        BackgroundJobsRules.Collect(configuration, errors);

        AssertErrors(errors, expectedErrorKey);
    }

    [Theory]
    [InlineData(null, "not-a-uri", "Grpc", "Observability:Otlp:Endpoint")]
    [InlineData("true", "not-a-uri", "Grpc", "Observability:Otlp:Endpoint")]
    [InlineData(null, "https://otel.example.test", "Udp", "Observability:Otlp:Protocol")]
    [InlineData("true", null, "Grpc", "Observability:Otlp:Endpoint")]
    [InlineData("false", "not-a-uri", "Udp", null)]
    [InlineData(null, null, "Udp", null)]
    [InlineData(null, "https://otel.example.test", "HttpProtobuf", null)]
    public void Otlp_validation_matches_endpoint_activation_and_respects_the_kill_switch(
        string? enabled,
        string? endpoint,
        string protocol,
        string? expectedErrorKey)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Observability:Otlp:Enabled"] = enabled,
                ["Observability:Otlp:Endpoint"] = endpoint,
                ["Observability:Otlp:Protocol"] = protocol,
            }).Build();
        List<string> errors = [];

        ObservabilityRules.CollectOtlp(configuration, errors);

        AssertErrors(errors, expectedErrorKey);
    }

    private static void AssertErrors(List<string> errors, string? expectedErrorKey)
    {
        if (expectedErrorKey is null)
        {
            Assert.Empty(errors);
            return;
        }

        Assert.Contains(expectedErrorKey, Assert.Single(errors), StringComparison.Ordinal);
    }
}
