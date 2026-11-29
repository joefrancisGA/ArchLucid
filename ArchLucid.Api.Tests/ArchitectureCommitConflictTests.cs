using System.Net;
using System.Text.Json;

using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Api.Tests;

/// <summary>TB-1007: queued Authority work is not a task-owned run and must not be finalized early.</summary>
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Trait(HarnessGoldenPathGuardConstants.RouteProtocolTraitCategory, HarnessGoldenPathGuardConstants.RouteProtocolTraitValue)]
[Collection("ArchLucidEnvMutation")]
public sealed class ArchitectureCommitConflictTests
{
    private static readonly JsonSerializerOptions JsonOptions = IntegrationTestBase.CreateApiJsonOptions();

    [SkippableFact]
    public async Task CommitBeforeExecute_Returns409Conflict()
    {
        await using LifecycleSqlApiFactory factory = new(queueAuthority: true);
        await factory.EnsureServicesStartedAsync();
        factory.Services.GetServices<IHostedService>().Should()
            .NotContain(service => service is AuthorityPipelineWorkHostedService);
        using HttpClient client = factory.CreateClient();
        IntegrationTestSqlClientBootstrap.WireDefaultSqlIntegrationScopeHeaders(client);
        using HttpResponseMessage create = await client.PostArchitectureRequestForTestAsync(
            TestRequestIds.ForScenario(nameof(ArchitectureCommitConflictTests)));
        factory.AssertNoSqlServerFailure(create);
        CreateRunResponseDto created = await create.ReadJsonForTestAsync<CreateRunResponseDto>(JsonOptions);
        string runId = created.Run.RunId;

        await AssertUnsealedAndNotStartedAsync(factory, Guid.Parse(runId));

        FinalizeReadinessResult readiness = await client.GetFinalizeReadinessAsync(runId, JsonOptions);
        readiness.ReadyToFinalize.Should().BeFalse();
        readiness.Blocks.Should().Contain(block => block.Code == "lifecycle_phase_incomplete");
        readiness.Blocks.Should().NotContain(block => block.Code == "run_already_committed");
        await AssertUnsealedAndNotStartedAsync(factory, Guid.Parse(runId));

        // Call the production route directly. Do not let setup advance the pending pipeline or rewrite pins.
        using HttpResponseMessage response = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(runId), null);
        using JsonDocument problem = await response.AssertProblemForTestAsync(
            HttpStatusCode.Conflict, expectedTypeUri: ProblemTypes.Conflict);
        problem.RootElement.GetProperty("detail").GetString().Should().ContainEquivalentOf("execute");

        await AssertUnsealedAndNotStartedAsync(factory, Guid.Parse(runId));
    }

    private static async Task AssertUnsealedAndNotStartedAsync(ArchLucidApiFactory factory, Guid runId)
    {
        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository repository = services.ServiceProvider.GetRequiredService<IRunRepository>();
        repository.Should().BeOfType<SqlRunRepository>();
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };

        RunRecord? row = await repository.GetByIdAsync(scope, runId, CancellationToken.None);
        row.Should().NotBeNull("create must persist this run in the disposable SQL catalog");
        row!.GoldenManifestId.Should().BeNull("this case must never exercise sealed-run idempotency");
        row.ContextSnapshotId.Should().BeNull("the API-only host must leave the queued pipeline pending");
        row.GraphSnapshotId.Should().BeNull();
        row.FindingsSnapshotId.Should().BeNull();
        row.DecisionTraceId.Should().BeNull();
        row.ArtifactBundleId.Should().BeNull();
        IRunStageOutcomesRepository stages = services.ServiceProvider.GetRequiredService<IRunStageOutcomesRepository>();
        (await stages.ListByRunIdAsync(runId)).Should().BeEmpty();
        IAuditRepository audit = services.ServiceProvider.GetRequiredService<IAuditRepository>();
        IReadOnlyList<AuditEvent> events = await audit.GetByScopeAsync(
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, 100, CancellationToken.None);
        events.Should().ContainSingle(entry => entry.RunId == runId && entry.EventType == AuditEventTypes.RunStarted);
    }
}
