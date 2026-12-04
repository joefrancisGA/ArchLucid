using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

using Dapper;

namespace ArchLucid.Persistence.Data.Repositories;

public sealed partial class SqlRiskExceptionRepository : IRiskExceptionConditionalApprovalReader
{
    public async Task<ConditionalApprovalHistoryRead> ReadLatestAsync(ProjectScopeKey scope, Guid riskExceptionId,
        string findingId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();
        if (riskExceptionId == Guid.Empty || !ConditionalApprovalBasisCodec.ValidText(findingId, 200))
            return new(ConditionalApprovalHistoryStatus.NotFound);

        const string sql = """
            SELECT r.FindingId, a.Revision, a.PreviousRevision, a.SchemaVersion, a.BasisJson, a.BasisHash
            FROM dbo.RiskExceptions r
            OUTER APPLY
            (
                SELECT TOP (1) a.Revision, a.PreviousRevision, a.SchemaVersion, a.BasisJson, a.BasisHash
                FROM dbo.RiskExceptionConditionalApprovals a
                WHERE a.RiskExceptionId = r.RiskExceptionId
                  AND a.TenantId = r.TenantId AND a.WorkspaceId = r.WorkspaceId
                  AND a.ProjectId = r.ProjectId AND a.FindingId = r.FindingId
                ORDER BY a.Revision DESC
            ) a
            WHERE r.RiskExceptionId = @RiskExceptionId AND r.TenantId = @TenantId
              AND r.WorkspaceId = @WorkspaceId AND r.ProjectId = @ProjectId AND r.FindingId = @FindingId;
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ConditionalApprovalRow>(
            new CommandDefinition(sql, new
            {
                RiskExceptionId = riskExceptionId, scope.TenantId, scope.WorkspaceId, scope.ProjectId, FindingId = findingId,
            }, cancellationToken: cancellationToken));
        if (row is null || !string.Equals(row.FindingId, findingId, StringComparison.Ordinal))
            return new(ConditionalApprovalHistoryStatus.NotFound);
        if (row.Revision is not int revision)
            return new(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis);

        var basis = ConditionalApprovalBasisCodec.Read(scope, riskExceptionId, findingId, revision,
            row.PreviousRevision, row.SchemaVersion, row.BasisJson, row.BasisHash);
        return basis is null
            ? new(ConditionalApprovalHistoryStatus.Unverified)
            : new(ConditionalApprovalHistoryStatus.Recorded, basis);
    }

    private sealed class ConditionalApprovalRow
    {
        public string FindingId { get; init; } = "";
        public int? Revision { get; init; }
        public int? PreviousRevision { get; init; }
        public int? SchemaVersion { get; init; }
        public string? BasisJson { get; init; }
        public byte[]? BasisHash { get; init; }
    }
}
