using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Data.Infrastructure;

using Dapper;

namespace ArchLucid.Persistence.Governance;

public sealed partial class ArchitectureDecisionRegisterReader
{
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Runtime-composed filter SQL; GoldenManifests scope bound via @TenantId/@WorkspaceId parameters.")]
    public async Task<IReadOnlyList<ArchitectureDecisionRegisterEntry>> ListAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid? projectId,
        int maxRows,
        ArchitectureDecisionRegisterQueryOptions? filters,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        if (workspaceId == Guid.Empty)
            throw new ArgumentException("Workspace id is required.", nameof(workspaceId));

        if (maxRows <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxRows));

        string projectFilter = projectId.HasValue ? " AND m.ProjectId = @ProjectId" : string.Empty;

        DynamicParameters parameters = new();
        parameters.Add("TenantId", tenantId);
        parameters.Add("WorkspaceId", workspaceId);

        if (projectId.HasValue)
            parameters.Add("ProjectId", projectId);

        parameters.Add("MaxRows", maxRows);

        string filterSql = AppendFilterParameters(filters, parameters);

        string sql = $"""
                      SELECT TOP (@MaxRows)
                             d.DecisionId,
                             d.Category,
                             d.Title,
                             d.SelectedOption,
                             d.Rationale,
                             d.Confidence,
                             d.ConfidenceSource,
                             m.ManifestId,
                             m.RunId,
                             m.FindingsSnapshotId,
                             m.CreatedUtc AS RecordedAtUtc
                      FROM dbo.GoldenManifestDecisions AS d
                      INNER JOIN dbo.GoldenManifests AS m ON m.ManifestId = d.ManifestId
                      WHERE m.TenantId = @TenantId AND m.WorkspaceId = @WorkspaceId{projectFilter}{filterSql}
                      """
            + PersistenceTenantScope.AndTripleWhere(PersistenceTenantScope.TrustedJobScope)
            + " ORDER BY m.CreatedUtc DESC, d.SortOrder ASC, m.ManifestId DESC;";

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<DecisionRow> rows = await conn.QueryAsync<DecisionRow>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        List<ArchitectureDecisionRegisterEntry> decisions = MapDecisionRows(rows);

        if (decisions.Count == 0)
            return decisions;

        List<Guid> manifestIds = decisions.Select(static d => d.ManifestId).Distinct().ToList();

        const string evidenceSql = """
                                   SELECT el.ManifestId, el.DecisionId, el.FindingId,
                                      CAST(CASE WHEN EXISTS (
                                          SELECT 1 FROM dbo.FindingsSnapshots AS fs
                                          INNER JOIN dbo.FindingRecords AS fr ON fr.FindingsSnapshotId = fs.FindingsSnapshotId
                                          INNER JOIN dbo.FindingProperties AS fp ON fp.FindingRecordId = fr.FindingRecordId
                                          WHERE fs.FindingsSnapshotId = m.FindingsSnapshotId AND fs.RunId = m.RunId
                                            AND fr.FindingId = el.FindingId
                                            AND fr.TenantId = m.TenantId AND fr.WorkspaceId = m.WorkspaceId AND fr.ProjectId = m.ProjectId
                                            AND fp.TenantId = m.TenantId AND fp.WorkspaceId = m.WorkspaceId AND fp.ProjectId = m.ProjectId
                                            AND fp.PropertyKey COLLATE Latin1_General_100_BIN2 = @TemporalHoldKey
                                            AND DATALENGTH(fp.PropertyKey) = DATALENGTH(CONVERT(nvarchar(200), @TemporalHoldKey))
                                      ) THEN 1 ELSE 0 END AS bit) AS HasTemporalHold
                                   FROM dbo.GoldenManifestDecisionEvidenceLinks AS el
                                   INNER JOIN dbo.GoldenManifests AS m ON m.ManifestId = el.ManifestId
                                      AND m.TenantId = el.TenantId AND m.WorkspaceId = el.WorkspaceId AND m.ProjectId = el.ProjectId
                                   WHERE el.ManifestId IN @ManifestIds AND m.TenantId = @TenantId AND m.WorkspaceId = @WorkspaceId
                                     AND (@ProjectId IS NULL OR m.ProjectId = @ProjectId)
                                   ORDER BY el.ManifestId, el.DecisionId, el.SortOrder;
                                   """;

        IEnumerable<EvidenceRow> evidence = await conn.QueryAsync<EvidenceRow>(
            new CommandDefinition(evidenceSql, new { ManifestIds = manifestIds, TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId,
                TemporalHoldKey = FindingTemporalConclusionHold.PropertyKey }, cancellationToken: cancellationToken));

        return EnrichWithEvidence(decisions, evidence);
    }
}
