using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;

using ArchLucid.Persistence.Sql;
using ArchLucid.Persistence.Telemetry;
using ArchLucid.Persistence.Tenancy.Diagnostics;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Sql;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PersistenceReportingRegressionTests
{
    [Fact]
    public void Trace_page_queries_break_creation_time_ties_with_the_trace_key()
    {
        foreach (string sql in new[]
                 {
                     AgentExecutionTraceQueryShapes.SelectTraceJsonPagedByRunId,
                     AgentExecutionTraceQueryShapes.SelectSummariesPagedByRunId,
                 })
        {
            Assert.Contains("ORDER BY t.CreatedUtc ASC, t.TraceId ASC", sql, StringComparison.Ordinal);
            Assert.Contains("OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY", sql, StringComparison.Ordinal);
            Assert.Contains("run_scope.TenantId = @TenantId", sql, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("r")]
    [InlineData("rInner")]
    [InlineData("dbo.Runs")]
    public void Demo_predicate_allows_a_missing_request_id_for_each_read_alias(string alias)
    {
        string sql = DemoRunSqlPredicates.ExcludeShowcaseDemoRuns(alias);
        Assert.Contains($"COALESCE({alias}.ArchitectureRequestId, N'') <> N'request-contoso-demo'", sql, StringComparison.Ordinal);
        Assert.Contains($"COALESCE({alias}.ArchitectureRequestId, N'') NOT LIKE N'req-contoso-demo-%'", sql, StringComparison.Ordinal);
        Assert.Contains($"COALESCE({alias}.ArchitectureRequestId, N'') NOT LIKE N'req-trial-welcome-%'", sql, StringComparison.Ordinal);
        Assert.Contains($"{alias}.IsSample = 0", sql, StringComparison.Ordinal);
        Assert.Contains($"{alias}.IsPublicShowcase = 0", sql, StringComparison.Ordinal);
        Assert.Contains($"{alias}.IsDemoWelcomeRun = 0", sql, StringComparison.Ordinal);
        Assert.Contains($"{alias}.RunId NOT IN (@CanonicalShowcaseRunBaselineId, @CanonicalShowcaseRunHardenedId)", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_list_projection_keeps_persisted_summary_fields_without_the_provenance_lob()
    {
        const string sql = RunListWarningFlagSql.SelectRunColumns;
        Assert.Contains("r.IsSample", sql, StringComparison.Ordinal);
        Assert.Contains("r.ArchitectureId", sql, StringComparison.Ordinal);
        Assert.Contains("r.WorkingCareerRehearsalDoor", sql, StringComparison.Ordinal);
        Assert.Contains("r.ExecutePostureCapturedUtc", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("EngineProvenanceJson", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void Funnel_archive_uses_one_typed_argument_for_large_event_lists()
    {
        long[] eventIds = Enumerable.Range(0, 2_150).Select(i => (long)int.MaxValue + i + 1).ToArray();
        using CancellationTokenSource cancellation = new();

        CommandDefinition command = SqlFirstTenantFunnelArchivalBatchStore.BuildDeleteByEventIdsCommand(
            eventIds, cancellation.Token);
        Assert.Contains("WHERE EventId IN (SELECT Id FROM OPENJSON(@EventIdsJson) WITH (Id bigint '$'))",
            command.CommandText, StringComparison.Ordinal);
        object parameters = Assert.IsAssignableFrom<object>(command.Parameters);
        System.Reflection.PropertyInfo property = Assert.Single(parameters.GetType().GetProperties());
        Assert.Equal("EventIdsJson", property.Name);
        string json = Assert.IsType<string>(property.GetValue(parameters));
        Assert.Equal(eventIds, JsonSerializer.Deserialize<long[]>(json));
        Assert.Equal(cancellation.Token, command.CancellationToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cohort_mapping_keeps_trial_start_and_optional_utc_last_activity(bool hasActivity)
    {
        DateTimeOffset now = new(2026, 12, 2, 16, 0, 0, TimeSpan.Zero);
        DateTimeOffset start = now.AddDays(-3);
        DateTimeOffset activity = now.AddMinutes(-90);
        Guid tenantId = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();
        using SqlCommand parameterFactory = new();
        Mock<DbCommand> command = new();
        command.SetupProperty(x => x.CommandText);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        command.Protected().Setup<Task<DbDataReader>>(
                "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(), ItExpr.Is<CancellationToken>(ct => ct == cancellation.Token))
            .Returns(() =>
            {
                string sql = command.Object.CommandText;
                bool usesStartAlias = sql.Contains("t.TrialStartUtc AS TrialStartedUtc", StringComparison.Ordinal);
                bool convertsUtc = sql.Contains("TODATETIMEOFFSET(activity.LastActivityUtc, '+00:00') AS LastActivityUtc", StringComparison.Ordinal);
                using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                rows.Columns.Add("TenantId", typeof(Guid));
                rows.Columns.Add("OrganizationName", typeof(string));
                rows.Columns.Add(usesStartAlias ? "TrialStartedUtc" : "TrialStartUtc", typeof(DateTimeOffset));
                rows.Columns.Add("LastActivityUtc", convertsUtc ? typeof(DateTimeOffset) : typeof(DateTime));
                object activityValue = hasActivity
                    ? convertsUtc ? (object)activity : activity.UtcDateTime
                    : DBNull.Value;
                rows.Rows.Add(tenantId, "Synthetic cohort", start, activityValue);
                return Task.FromResult<DbDataReader>(rows.CreateDataReader());
            });
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(command.Object);

        var row = Assert.Single(await DapperTrialFunnelOperationalMetricsReader.LoadCohortRowsAsync(
            connection.Object, now.AddDays(-30), [], now, false, cancellation.Token));
        Assert.Equal(start, row.TrialStartedUtc);
        Assert.Equal(3, row.DaysInTrial);
        Assert.Equal(hasActivity ? activity : null, row.LastMeaningfulActivityUtc);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("17")]
    [InlineData("\"not an object\"")]
    public void Funnel_latency_skips_valid_json_that_is_not_an_object(string json)
    {
        Assert.False(TrialFunnelOperationalSummaryBuilder.TryReadSignupToCommitSeconds(json, out double seconds));
        Assert.Equal(0, seconds);
    }

    [Fact]
    public void Funnel_latency_keeps_valid_positive_samples()
    {
        Assert.True(TrialFunnelOperationalSummaryBuilder.TryReadSignupToCommitSeconds(
            """{"signupToCommitSeconds": 42.5}""", out double seconds));
        Assert.Equal(42.5, seconds);
    }
}
