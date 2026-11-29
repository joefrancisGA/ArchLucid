using System.Net;
using System.Text.Json;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.Runs.Coordination;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

/// <summary>
///     TB-1007 task-loop seed. Persist a fresh run with real scheduled tasks and an evidence binding,
///     without enqueueing Authority work or copying anything from a sealed run.
/// </summary>
internal static class AgentTaskSqlIntegrationFixture
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    internal static async Task<CreatedRunForTest> CreateAndExecuteAsync(
        LifecycleSqlApiFactory factory, HttpClient client, string scenario, JsonSerializerOptions jsonOptions)
    {
        string requestId = TestRequestIds.ForScenario(scenario);
        ArchitectureRequest request = JsonSerializer.Deserialize<ArchitectureRequest>(
            JsonSerializer.Serialize(TestRequestFactory.CreateArchitectureRequest(requestId), jsonOptions), jsonOptions)
            ?? throw new InvalidOperationException("The test request could not be bound.");
        Guid runId = Guid.NewGuid();
        string formattedRunId = runId.ToString("N");

        using (IServiceScope services = factory.Services.CreateScope())
        using (AmbientScopeContext.Push(Scope))
        {
            IServiceProvider provider = services.ServiceProvider;
            await provider.GetRequiredService<IArchitectureRequestRepository>().CreateAsync(request);
            await provider.GetRequiredService<IRunRepository>().SaveAsync(
                new RunRecord
                {
                    RunId = runId,
                    TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId,
                    ScopeProjectId = Scope.ProjectId,
                    ProjectId = "default",
                    CreatedUtc = DateTime.UtcNow,
                    CreatedByUserId = "dev-user",
                    ArchitectureRequestId = requestId,
                    LegacyRunStatus = nameof(ArchitectureRunStatus.TasksGenerated),
                },
                CancellationToken.None);

            EvidenceBundle bundle = RunStarterTaskFactory.BuildEvidenceBundle(request);
            await provider.GetRequiredService<IEvidenceBundleRepository>()
                .CreateForRunAsync(bundle, Scope, runId);
            IReadOnlyList<AgentTask> tasks = RunStarterTaskFactory.BuildStarterTasks(
                formattedRunId, bundle, request, []);
            await provider.GetRequiredService<IAgentTaskRepository>()
                .CreateManyAsync(tasks, CancellationToken.None);
        }

        // Reject a 409 or empty queued-Authority resume rather than treating it as agent execution.
        using HttpResponseMessage execute = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.ExecuteReviewRelativeUrl(formattedRunId), null);
        factory.AssertNoSqlServerFailure(execute);
        ExecuteRunResponseDto result = await execute.ReadJsonForTestAsync<ExecuteRunResponseDto>(jsonOptions);
        execute.StatusCode.Should().Be(HttpStatusCode.OK);
        result.Results.Should().NotBeEmpty("the AgentTask loop must actually execute");
        return new CreatedRunForTest(formattedRunId, requestId);
    }
}
