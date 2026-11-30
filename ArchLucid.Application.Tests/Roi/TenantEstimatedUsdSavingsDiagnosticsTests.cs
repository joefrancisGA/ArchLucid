using ArchLucid.Application.Roi;
using ArchLucid.Capabilities.Cost;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Roi;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Roi;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantEstimatedUsdSavingsDiagnosticsTests
{
    [Fact]
    public async Task Optional_reservation_diagnostics_failure_does_not_erase_snapshot_savings()
    {
        var (resolver, snapshotId, coverage) = CreateResolver();
        coverage.Setup(p => p.GetCoverageAsync("resource-1", CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Diagnostic provider was unavailable."));

        Assert.Equal(125m, await resolver.ResolveFromFindingsSnapshotIdAsync(snapshotId, CancellationToken.None));
        coverage.Verify(p => p.GetCoverageAsync("resource-1", CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Reservation_diagnostics_still_propagate_caller_cancellation()
    {
        var (resolver, snapshotId, coverage) = CreateResolver();
        using CancellationTokenSource caller = new();
        coverage.Setup(p => p.GetCoverageAsync("resource-1", caller.Token))
            .Callback(() => caller.Cancel())
            .Returns(() => Task.FromCanceled<decimal>(caller.Token));

        OperationCanceledException ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => resolver.ResolveFromFindingsSnapshotIdAsync(snapshotId, caller.Token));

        Assert.Equal(caller.Token, ex.CancellationToken);
    }

    private static (TenantEstimatedUsdSavingsResolver Resolver, Guid SnapshotId, Mock<IReservationCoverageProvider> Coverage)
        CreateResolver()
    {
        Guid snapshotId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(p => p.GetCurrentScope()).Returns(scope);
        Mock<IFindingsSnapshotRepository> snapshots = new();
        snapshots.Setup(r => r.GetByIdAsync(scope, snapshotId, It.IsAny<CancellationToken>())).ReturnsAsync(
            new FindingsSnapshot
            {
                TotalEstimatedSavings = 125m,
                Findings = [new Finding { Properties = new() { ["resourceId"] = "resource-1" } }],
            });
        Mock<ITenantCostSettingsRepository> settings = new();
        settings.Setup(r => r.TryGetAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantCostSettingsRecord?)null);
        Mock<IReservationCoverageProvider> coverage = new();
        Mock<ILogger<TenantEstimatedUsdSavingsResolver>> logger = new();
        logger.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);

        return (new TenantEstimatedUsdSavingsResolver(
            snapshots.Object, settings.Object, scopes.Object, coverage.Object,
            Options.Create(new ValueReportComputationOptions()), logger.Object), snapshotId, coverage);
    }
}
