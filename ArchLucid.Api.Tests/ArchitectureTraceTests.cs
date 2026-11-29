using System.Text.Json;

using ArchLucid.Api.Models;
using ArchLucid.Api.Tests.TestDtos;

using FluentAssertions;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Tests for Architecture Trace.
/// </summary>
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class ArchitectureTraceTests
{
    [SkippableFact]
    public async Task GetRunTraces_ReturnsPromptAndRawResponseAfterExecute()
    {
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        await factory.EnsureServicesStartedAsync();
        using HttpClient client = factory.CreateClient();
        IntegrationTestSqlClientBootstrap.WireDefaultSqlIntegrationScopeHeaders(client);
        JsonSerializerOptions jsonOptions = IntegrationTestBase.CreateApiJsonOptions();
        CreatedRunForTest created = await AgentTaskSqlIntegrationFixture.CreateAndExecuteAsync(
            factory, client, nameof(ArchitectureTraceTests), jsonOptions);
        AgentExecutionTraceResponse payload = await created.GetTracesAsync(client, jsonOptions);
        payload.Traces.Should().NotBeEmpty();
        payload.Traces.Should().Contain(t => !string.IsNullOrWhiteSpace(t.TraceId));
        payload.Traces.Should().Contain(t => t.ParseSucceeded);
    }
}
