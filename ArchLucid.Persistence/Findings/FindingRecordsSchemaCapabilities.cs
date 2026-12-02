using System.Data;

using Dapper;

namespace ArchLucid.Persistence.Findings;

/// <summary>
///     Probes <c>dbo.FindingRecords</c> for TB-382 insight-density columns (migration 255). Reads avoid
///     selecting columns that are not present so partially migrated databases do not throw SQL 207.
/// </summary>
internal static class FindingRecordsSchemaCapabilities
{
    internal static async Task<bool> HasInsightDensityColumnsAsync(IDbConnection connection, CancellationToken ct)
    {
        // Catalogs can be on different migration levels, and a live catalog can migrate between reads.
        const string sql = """
                           SELECT CASE
                               WHEN COL_LENGTH(N'dbo.FindingRecords', N'InsightDensityScore') IS NOT NULL
                                AND COL_LENGTH(N'dbo.FindingRecords', N'Treatment') IS NOT NULL
                                AND COL_LENGTH(N'dbo.FindingRecords', N'Classification') IS NOT NULL
                                AND COL_LENGTH(N'dbo.FindingRecords', N'WhyThisIsNotGeneric') IS NOT NULL
                                AND COL_LENGTH(N'dbo.FindingRecords', N'PrincipalArchitectValue') IS NOT NULL
                                AND COL_LENGTH(N'dbo.FindingRecords', N'DecisionConsequence') IS NOT NULL THEN 1
                               ELSE 0
                           END;
                           """;

        int flag = await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, cancellationToken: ct));

        return flag == 1;
    }
}
