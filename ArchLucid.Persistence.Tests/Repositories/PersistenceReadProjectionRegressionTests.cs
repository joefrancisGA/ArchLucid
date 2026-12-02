using System.Data;
using System.Data.Common;
using System.Globalization;

using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Identity;
using ArchLucid.Persistence.Governance.Posture;
using ArchLucid.Persistence.GraphSnapshots;
using ArchLucid.Persistence.Identity;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Category", "Unit")]
public sealed class PersistenceReadProjectionRegressionTests
{
    private static DateTime StoredUtc => new DateTime(2026, 12, 2, 16, 10, 11).AddTicks(7);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostureReadsNullableDatetime2AsUtc(bool populated)
    {
        using DataTable findings = new() { Locale = CultureInfo.InvariantCulture };
        using DataTable packs = new() { Locale = CultureInfo.InvariantCulture };
        using DataTable footer = new() { Locale = CultureInfo.InvariantCulture };
        findings.Columns.Add("PillarId", typeof(string));
        packs.Columns.Add("PillarId", typeof(string));
        footer.Columns.Add("LatestSnapshotCreatedUtc", typeof(DateTime));
        footer.Columns.Add("CriticalCount", typeof(int));
        footer.Rows.Add(populated ? StoredUtc : DBNull.Value, 3);

        using CancellationTokenSource cancellation = new();
        using SqlCommand parameters = new();
        Mock<DbCommand> command = new();
        command.SetupProperty(c => c.CommandText);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameters.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        command.Protected().Setup<Task<DbDataReader>>(
                "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(),
                ItExpr.Is<CancellationToken>(actual => actual == cancellation.Token))
            .Returns(() => Task.FromResult<DbDataReader>(new DataTableReader([findings, packs, footer])));
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(command.Object);

        var result = await SqlArchitecturePostureReader.ReadBatchAsync(
            connection.Object, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), cancellation.Token);

        Assert.Equal(3, result.ReviewIntegrity.CriticalCount);
        if (populated)
            AssertStoredTime(result.LatestSnapshotCreatedUtc);
        else
            Assert.Null(result.LatestSnapshotCreatedUtc);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MergeLegacyEdgeMetadata_FillsOnlyMissingKeys(bool hasRelationalProperties)
    {
        GraphEdge relational = new()
        {
            EdgeId = "e",
            Label = "Current label",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };
        if (hasRelationalProperties)
            relational.Properties.Add("Ownership", "Current");

        GraphEdge legacy = new()
        {
            EdgeId = "e",
            Label = "Previous label",
            Properties = new Dictionary<string, string>
            {
                ["ownership"] = "Legacy",
                ["notes"] = "Retain these notes"
            }
        };

        GraphSnapshotRelationalRead.MergeLegacyEdgeMetadata(relational, legacy);

        Assert.Equal("Current label", relational.Label);
        Assert.Equal(hasRelationalProperties ? "Current" : "Legacy", relational.Properties["ownership"]);
        Assert.Equal("Retain these notes", relational.Properties.GetValueOrDefault("notes"));
        Assert.Equal(2, relational.Properties.Count);
    }

    [Fact]
    public void AuthenticationIdentityHydration_InterpretsStorageClockAsUtc()
    {
        var result = AuthenticationIdentityRepositoryCore.MapFromStorage(
            Guid.NewGuid(), Guid.NewGuid(), "GoogleIdentity", "https://identity.example.test", "test-user",
            null, null, false, null, null, StoredUtc, StoredUtc, null);

        AssertStoredTime(result.CreatedUtc);
        AssertStoredTime(result.LastAuthenticatedUtc);
        Assert.Null(result.DisabledUtc);
    }

    [Fact]
    public void RecoveryGrantHydration_InterpretsStorageClockAsUtc()
    {
        var result = PlatformTenantAuthRecoveryGrantRepositoryCore.MapFromStorage(
            Guid.NewGuid(), Guid.NewGuid(), "example.test", "fixture", "fixture-reference", "fixture-actor",
            StoredUtc, StoredUtc, StoredUtc, "fixture-reviewer", null);

        AssertStoredTime(result.GrantedUtc);
        AssertStoredTime(result.ExpiresUtc);
        AssertStoredTime(result.RevokedUtc);
        Assert.Null(result.TenantNotifiedUtc);
    }

    private static void AssertStoredTime(DateTimeOffset? value)
    {
        Assert.NotNull(value);
        Assert.Equal(TimeSpan.Zero, value.Value.Offset);
        Assert.Equal(StoredUtc.Ticks, value.Value.UtcTicks);
    }
}
