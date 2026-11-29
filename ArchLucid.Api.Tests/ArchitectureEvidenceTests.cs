using System.Text.Json;

using ArchLucid.Api.Tests.TestDtos;

using FluentAssertions;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Tests for Architecture Evidence.
/// </summary>
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class ArchitectureEvidenceTests
{
    [SkippableFact]
    public async Task GetRunEvidence_ReturnsEvidencePackageAfterExecute()
    {
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        await factory.EnsureServicesStartedAsync();
        using HttpClient client = factory.CreateClient();
        IntegrationTestSqlClientBootstrap.WireDefaultSqlIntegrationScopeHeaders(client);
        JsonSerializerOptions jsonOptions = IntegrationTestBase.CreateApiJsonOptions();
        CreatedRunForTest created = await AgentTaskSqlIntegrationFixture.CreateAndExecuteAsync(
            factory, client, nameof(ArchitectureEvidenceTests), jsonOptions);
        AgentEvidencePackageResponse payload = await created.GetEvidenceAsync(client, jsonOptions);
        payload.Evidence.RunId.Should().Be(created.RunId);
        payload.Evidence.SystemName.Should().Be($"<untrusted_input>{created.SystemName}</untrusted_input>");
        payload.Evidence.Request.Description.Should().Contain("secure Azure RAG system");
        payload.Evidence.Policies.Should().NotBeEmpty();
        payload.Evidence.ServiceCatalog.Should().NotBeEmpty();
    }
}
