using ArchLucid.Application;
using ArchLucid.Application.Findings.PortfolioRecurrence;
using ArchLucid.Contracts.Architecture;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class PortfolioRunScanSourceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CollectLatestCommittedSystemsAsync_stops_before_reusing_a_cursor(bool cycle)
    {
        using CancellationTokenSource cts = new();
        CancellationToken token = cts.Token;
        Mock<IRunDetailQueryService> query = new(MockBehavior.Strict);
        AddPage(query, null, [Committed("payments", 3)], true, "page-a", token);
        AddPage(query, "page-a", [Committed("claims", 2)], true, cycle ? "page-b" : "page-a", token);
        if (cycle)
            AddPage(query, "page-b", [Committed("billing", 1)], true, "page-a", token);

        PortfolioRunScanSource source = new(query.Object, NullLogger<PortfolioRunScanSource>.Instance);
        IReadOnlyList<KeyValuePair<string, RunSummary>> result = await source.CollectLatestCommittedSystemsAsync(20, token);

        string[] expected = cycle ? ["payments", "claims", "billing"] : ["payments", "claims"];
        Assert.Equal(expected, result.Select(pair => pair.Key));
        query.Verify(q => q.ListRunSummariesKeysetAsync(null, 100, token), Times.Once);
        query.Verify(q => q.ListRunSummariesKeysetAsync("page-a", 100, token), Times.Once);
        if (cycle)
            query.Verify(q => q.ListRunSummariesKeysetAsync("page-b", 100, token), Times.Once);
        query.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CollectLatestCommittedSystemsAsync_keeps_newest_per_system_across_distinct_pages()
    {
        Mock<IRunDetailQueryService> query = new(MockBehavior.Strict);
        RunSummary newest = Committed("payments", 3);
        AddPage(query, null, [newest], true, "page-a", CancellationToken.None);
        AddPage(query, "page-a", [Committed("PAYMENTS", 2), Committed("claims", 1)], false, null, CancellationToken.None);

        PortfolioRunScanSource source = new(query.Object, NullLogger<PortfolioRunScanSource>.Instance);
        KeyValuePair<string, RunSummary> winner = Assert.Single(await source.CollectLatestCommittedSystemsAsync(1, CancellationToken.None));
        Assert.Same(newest, winner.Value);
    }

    private static void AddPage(Mock<IRunDetailQueryService> query, string? cursor, IReadOnlyList<RunSummary> items,
        bool more, string? next, CancellationToken token) =>
        query.Setup(q => q.ListRunSummariesKeysetAsync(cursor, 100, token)).ReturnsAsync((items, more, next));

    private static RunSummary Committed(string system, int day) => new()
    {
        RunId = Guid.NewGuid().ToString("N"),
        SystemName = system,
        Status = "Committed",
        CreatedUtc = new DateTime(2026, 8, day, 0, 0, 0, DateTimeKind.Utc),
    };
}
