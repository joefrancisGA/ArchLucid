using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Tests.Data.Repositories;

[Trait("Category", "Unit")]
public sealed class InMemoryAgentExecutionTraceRunIdParityTests
{
    private static readonly Guid Run = Guid.Parse("dff35e2f-985f-4c63-b6ef-6564cb51659d");

    [Fact]
    public async Task RestartClearsPriorRetriesWrittenUnderAnEquivalentRunId()
    {
        var repo = new InMemoryAgentExecutionTraceRepository();
        await repo.CreateAsync(Trace(Run.ToString("D").ToUpperInvariant(), "earlier-retry", 2));
        await repo.CreateAsync(Trace(Run.ToString("N"), "new-start", 0));

        var results = await repo.GetByRunIdAsync(new ScopeContext(), Run.ToString("D"));

        Assert.Equal("new-start", Assert.Single(results).TraceId);
    }

    [Fact]
    public async Task SameRetryIndexReplacesItsAliasWithoutRemovingOtherAttempts()
    {
        var repo = new InMemoryAgentExecutionTraceRepository();
        await repo.CreateAsync(Trace(Run.ToString("N"), "start", 0));
        await repo.CreateAsync(Trace(Run.ToString("D"), "older-retry", 2));
        await repo.CreateAsync(Trace(Run.ToString("B"), "replacement-retry", 2));

        var results = await repo.GetByRunIdAsync(new ScopeContext(), Run.ToString("N"));

        Assert.Equal(2, results.Count);
        Assert.Contains(results, trace => trace.TraceId == "start");
        Assert.Contains(results, trace => trace.TraceId == "replacement-retry");
        Assert.DoesNotContain(results, trace => trace.TraceId == "older-retry");
    }

    [Fact]
    public async Task RestartDoesNotRemoveAnotherGuidWithTheSameTask()
    {
        var repo = new InMemoryAgentExecutionTraceRepository();
        string otherRun = "43da045be72b46a99824ca1b4259ddcb";
        await repo.CreateAsync(Trace(otherRun, "other-run", 2));
        await repo.CreateAsync(Trace(Run.ToString("N"), "new-start", 0));

        var results = await repo.GetByRunIdAsync(new ScopeContext(), otherRun);

        Assert.Equal("other-run", Assert.Single(results).TraceId);
    }

    [Fact]
    public async Task NonGuidRunKeysRemainOrdinal()
    {
        var repo = new InMemoryAgentExecutionTraceRepository();
        await repo.CreateAsync(Trace("work-1", "lowercase", 2));
        await repo.CreateAsync(Trace("WORK-1", "uppercase", 0));

        var results = await repo.GetByRunIdAsync(new ScopeContext(), "work-1");

        Assert.Equal("lowercase", Assert.Single(results).TraceId);
    }

    private static AgentExecutionTrace Trace(string runId, string traceId, int attemptIndex) =>
        new()
        {
            RunId = runId,
            TraceId = traceId,
            TaskId = "task-1",
            AgentType = AgentType.Topology,
            AttemptIndex = attemptIndex,
            CreatedUtc = new DateTime(2026, 12, 4, 20, 0, 0, DateTimeKind.Utc)
        };
}
