using ArchLucid.Core.Scoping;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Integration-only helper to simulate catalog tampering of a sealed manifest hash
///     (run-detail page bundle HTTP contract golden tests).
/// </summary>
internal static class HarnessGoldenManifestStoredHashTamperSupport
{
    internal static async Task CorruptStoredManifestHashForScopedRunAsync(
        ArchLucidApiFactory factory,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrWhiteSpace(factory.SqlConnectionString);

        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.GoldenManifests SET ManifestHash=REPLICATE('0', 64)
            WHERE RunId=@id AND TenantId=@tenant AND WorkspaceId=@workspace AND ProjectId=@project;
            """;
        command.Parameters.AddWithValue("@id", runId);
        command.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        command.Parameters.AddWithValue("@workspace", ScopeIds.DefaultWorkspace);
        command.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);

        int rows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        if (rows != 1)
        {
            throw new InvalidOperationException(
                $"Expected to corrupt exactly one golden manifest row for run '{runId:D}' but updated {rows}.");
        }
    }
}