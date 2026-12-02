using System.Reflection;
using System.Text.RegularExpressions;

using ArchLucid.Persistence.CustomerSuccess;

using Dapper;

namespace ArchLucid.Persistence.Tests.CustomerSuccess;

[Trait("Category", "Unit")]
public sealed class SqlAdminTenantHealthReaderTests
{
    [SkippableFact]
    public void SummarySql_ProjectsBigIntCountsForTheDapperConstructor()
    {
        Type rowType = typeof(SqlAdminTenantHealthReader).GetNestedType(
            "AdminTenantHealthSqlRow", BindingFlags.NonPublic)!;
        SqlMapper.ITypeMap typeMap = SqlMapper.GetTypeMap(rowType);
        string[] columns =
        [
            "TenantId", "WorkspaceId", "ProjectId", "EngagementScore", "GovernanceScore", "RunsLast7d",
            "CommitsLast7d", "TotalRuns", "CommittedRuns", "ComparisonEventsLast30Days", "LastActivityUtc"
        ];
        Type[] types =
        [
            typeof(Guid), typeof(Guid), typeof(Guid), typeof(decimal), typeof(decimal), typeof(long), typeof(long),
            typeof(long), typeof(long), typeof(long), typeof(DateTime)
        ];

        Assert.NotNull(typeMap.FindConstructor(columns, types));
        types[5] = typeof(int);
        Assert.Null(typeMap.FindConstructor(columns, types));

        Assert.Equal(5, Regex.Matches(SqlAdminTenantHealthReader.SummarySql, @"\bCOUNT_BIG\s*\(",
            RegexOptions.IgnoreCase).Count);
    }
}
