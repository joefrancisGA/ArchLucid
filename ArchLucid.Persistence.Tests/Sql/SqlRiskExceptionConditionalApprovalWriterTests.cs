using System.Text.RegularExpressions;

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

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
public sealed class SqlRiskExceptionConditionalApprovalWriterTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task AppendBasis_persists_revision_readable_by_repository()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey scope = NewScope();
        RiskExceptionConditionalApprovalBasis basis = NewBasis(scope, Guid.NewGuid());
        SqlRiskExceptionRepository repo = new(new TestSqlConnectionFactory(fixture.ConnectionString));

        await repo.CreateAsync(LegacyRow(basis));

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await ReplayMigrations(connection);

        IConditionalApprovalWriterSqlConnectionFactory writerFactory =
            new ConditionalApprovalWriterSqlConnectionFactory(fixture.ConnectionString);
        SqlRiskExceptionConditionalApprovalWriter writer = new(writerFactory);

        await writer.AppendBasisAsync(basis);

        ConditionalApprovalHistoryRead read = await repo.ReadLatestAsync(scope, basis.RiskExceptionId, basis.FindingId);
        read.Status.Should().Be(ConditionalApprovalHistoryStatus.Recorded);
        read.Basis.Should().Be(basis);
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
                 })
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
}