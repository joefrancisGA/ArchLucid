using ArchLucid.Application.DataConsistency;
using ArchLucid.Core.Configuration;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.DataConsistency;
[Trait("Category", "Unit")]

public sealed class DataConsistencyReconciliationServiceTests
{
    [Fact]
    public void CompletedUtc_comparison_preserves_sql_utc_ticks_and_detects_real_drift()
    {
        DateTime utc = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
        DateTime hydratedSqlUtc = DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);

        Assert.True(DataConsistencyReconciliationService.NullableUtcEquals(utc, hydratedSqlUtc));
        Assert.True(DataConsistencyReconciliationService.NullableUtcEquals(utc.ToLocalTime(), hydratedSqlUtc));
        Assert.False(DataConsistencyReconciliationService.NullableUtcEquals(utc, hydratedSqlUtc.AddMinutes(1)));
        Assert.False(DataConsistencyReconciliationService.NullableUtcEquals(null, hydratedSqlUtc));
        Assert.True(DataConsistencyReconciliationService.NullableUtcEquals(null, null));
    }

    [SkippableFact]
    public async Task RunReconciliationAsync_when_storage_is_in_memory_skips_sql_and_is_healthy()
    {
        Mock<IDbConnectionFactory> connectionFactory = new(MockBehavior.Strict);
        Mock<IRunRepository> runRepository = new(MockBehavior.Strict);
        Mock<IArchLucidStorageMode> storage = new();
        storage.Setup(s => s.IsInMemory).Returns(true);

        DataConsistencyReconciliationService sut = new(
            connectionFactory.Object,
            runRepository.Object,
            storage.Object,
            NullLogger<DataConsistencyReconciliationService>.Instance);

        DataConsistencyReport report = await sut.RunReconciliationAsync(CancellationToken.None);

        report.IsHealthy.Should().BeTrue();
        report.Findings.Should().ContainSingle(f => f.Severity == DataConsistencyFindingSeverity.Info);
        connectionFactory.Verify(f => f.CreateConnection(), Times.Never);
        connectionFactory.Verify(f => f.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
