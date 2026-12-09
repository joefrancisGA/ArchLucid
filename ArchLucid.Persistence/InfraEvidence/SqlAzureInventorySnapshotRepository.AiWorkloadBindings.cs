using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Configuration;

using Dapper;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed partial class SqlAzureInventorySnapshotRepository
{
    public async Task<IReadOnlyList<AzureAiWorkloadIdentityBindingRecord>> ListMaterializedAiWorkloadIdentityBindingsAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty)
        {
            return [];
        }

        const string sql = """
                           SELECT WorkloadAzureResourceId, AiWorkloadKind, HasIdentityBinding,
                               IdentityAzureResourceId, BindingProvenance, EntraDirectGroupNodeIdsJson
                           FROM dbo.AzureAiWorkloadIdentityBindings
                           WHERE TenantId = @TenantId
                               AND SnapshotId = @SnapshotId
                           ORDER BY WorkloadAzureResourceId ASC;
                           """;

        using System.Data.IDbConnection conn =
            await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<AiWorkloadBindingRow> rows = await conn.QueryAsync<AiWorkloadBindingRow>(
            new CommandDefinition(
                sql,
                new { scope.TenantId, SnapshotId = snapshotId },
                commandTimeout: DapperCommandTimeoutSeconds.Report,
                cancellationToken: cancellationToken));

        return rows
            .Select(row => new AzureAiWorkloadIdentityBindingRecord
            {
                WorkloadAzureResourceId = row.WorkloadAzureResourceId,
                AiWorkloadKind = row.AiWorkloadKind,
                HasIdentityBinding = row.HasIdentityBinding,
                IdentityAzureResourceId = row.IdentityAzureResourceId,
                IdentityBindingProvenance = row.BindingProvenance.HasValue
                    ? SecurityEvidenceSqlEnum.RequireOrdinal<ProvenanceKind>(
                        row.BindingProvenance.Value,
                        nameof(row.BindingProvenance)).ToString()
                    : null,
                EntraDirectGroupNodeIds = DeserializeEntraDirectGroupNodeIds(row.EntraDirectGroupNodeIdsJson),
            })
            .ToList();
    }

    private static string? SerializeEntraDirectGroupNodeIds(IReadOnlyList<string> groupNodeIds)
    {
        ArgumentNullException.ThrowIfNull(groupNodeIds);

        if (groupNodeIds.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(groupNodeIds);
    }

    private static IReadOnlyList<string> DeserializeEntraDirectGroupNodeIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(json) ?? [];
    }

    private sealed class AiWorkloadBindingRow
    {
        public string WorkloadAzureResourceId
        {
            get;
            init;
        } = string.Empty;

        public string AiWorkloadKind
        {
            get;
            init;
        } = string.Empty;

        public bool HasIdentityBinding
        {
            get;
            init;
        }

        public string? IdentityAzureResourceId
        {
            get;
            init;
        }

        public int? BindingProvenance
        {
            get;
            init;
        }

        public string? EntraDirectGroupNodeIdsJson
        {
            get;
            init;
        }
    }
}