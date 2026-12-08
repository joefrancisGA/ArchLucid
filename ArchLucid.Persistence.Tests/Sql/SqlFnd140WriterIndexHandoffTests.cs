using System.Text.RegularExpressions;

using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.TestSupport;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

using static ArchLucid.Persistence.Tests.Sql.ConditionalApprovalBasisCodecTests;

namespace ArchLucid.Persistence.Tests.Sql;

/// <summary>
/// FND-140 SQL integration: trusted writer append + FND-137 index maintainer handoff on disposable SQL.
/// </summary>
[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
[Trait("Suite", "Fnd140")]
public sealed class SqlFnd140WriterIndexHandoffTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Trusted_writer_append_refreshes_sql_revalidation_bindings()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey scope = NewScope();
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = NewBasis(scope, riskExceptionId);
        basis = basis with { FindingId = "finding-a", CompensatingControlId = "control-a", ResourceId = Guid.NewGuid() };

        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlRiskExceptionRepository repository = new(factory);

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await repository.CreateAsync(LegacyRow(basis));

        await ReplayMigrations(connection);

        IConditionalApprovalWriterSqlConnectionFactory writerFactory =
            new ConditionalApprovalWriterSqlConnectionFactory(fixture.ConnectionString);
        SqlRiskExceptionConditionalApprovalWriter writer = new(writerFactory);
        await writer.AppendBasisAsync(basis);

        ConditionalApprovalHistoryRead read = await repository.ReadLatestAsync(scope, riskExceptionId, basis.FindingId);
        read.Status.Should().Be(ConditionalApprovalHistoryStatus.Recorded);
        read.Basis.Should().NotBeNull();

        SqlConditionalRiskAcceptanceRevalidationIndexStore indexStore = new(factory);
        ConditionalRiskAcceptanceRevalidationIndexMaintainer maintainer =
            new(repository, indexStore);

        await maintainer.RefreshRecordedBasisAsync(scope, riskExceptionId, basis.FindingId);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> bindings =
            await indexStore.ListBindingsAsync(scope);
        bindings.Should().ContainSingle();
        bindings[0].RiskExceptionId.Should().Be(riskExceptionId);
        bindings[0].FindingId.Should().Be("finding-a");
        bindings[0].ControlId.Should().Be("control-a");

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> selected =
            await indexStore.ListBindingsForTouchesAsync(scope, ["finding-a"], [], [], [], CancellationToken.None);

        selected.Should().ContainSingle();
        selected[0].RiskExceptionId.Should().Be(riskExceptionId);

        RiskExceptionConditionalApprovalRecordedPublisher publisher =
            new(new ConditionalRiskAcceptanceRevalidationApprovalRecordedListener(maintainer));
        await publisher.PublishRecordedAsync(scope, riskExceptionId, basis.FindingId);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> afterPublisher =
            await indexStore.ListBindingsAsync(scope);
        afterPublisher.Should().ContainSingle();
    }

    private static RiskExceptionRecord LegacyRow(RiskExceptionConditionalApprovalBasis basis) => new()
    {
        RiskExceptionId = basis.RiskExceptionId,
        TenantId = basis.TenantId,
        WorkspaceId = basis.WorkspaceId,
        ProjectId = basis.ProjectId,
        FindingId = basis.FindingId,
        OwnerUserId = basis.OwnerUserId,
        CreatedByUserId = "legacy-creator",
        CreatedAtUtc = basis.ApprovedUtc.AddDays(-1),
        ExpiresAtUtc = basis.ExpiresUtc,
        EvidenceRef = "legacy-evidence",
        Rationale = "legacy rationale",
        Status = RiskExceptionStatus.Active,
    };

    private static async Task ReplayMigrations(SqlConnection connection)
    {
        foreach (string migration in new[]
                 {
                     "450_RiskExceptionConditionalApprovalHistory.sql",
                     "451_RiskExceptionConditionalApprovalRuntimeRole.sql",
                     "457_RiskExceptionConditionalApprovalWriterRole.sql",
                     "456_RiskExceptionConditionalRevalidationIndex.sql",
                 })
        {
            await ReplayMigration(connection, migration);
        }
    }

    private static async Task ReplayMigration(SqlConnection connection, string migration)
    {
        System.Reflection.Assembly assembly = typeof(SqlRiskExceptionRepository).Assembly;
        string name = assembly.GetManifestResourceNames().Single(value =>
            value.EndsWith("." + migration, StringComparison.Ordinal));
        using StreamReader reader = new(assembly.GetManifestResourceStream(name)!);

        foreach (string batch in Regex.Split(await reader.ReadToEndAsync(), @"(?im)^[ \t]*GO[ \t]*\r?$"))
        {
            if (!string.IsNullOrWhiteSpace(batch))
                await connection.ExecuteAsync(batch);
        }
    }
}