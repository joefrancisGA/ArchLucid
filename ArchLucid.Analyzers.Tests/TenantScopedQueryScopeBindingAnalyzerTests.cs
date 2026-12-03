using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace ArchLucid.Analyzers.Tests;

[Trait("Category", "Unit")]
public sealed class TenantScopedQueryScopeBindingAnalyzerTests
{
    private const string SharedStubs = """

namespace ArchLucid.Core.Tenancy
{
    public enum TenantScopeExemptReason
    {
        AcceptedResidual = 0,
        SystemPlaneOnly = 1,
        Operational = 2,
    }

    [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Method, Inherited = true)]
    public sealed class TenantScopeExemptAttribute : System.Attribute
    {
        public TenantScopeExemptAttribute(TenantScopeExemptReason reason, string justification) { }
    }
}

namespace Dapper
{
    public static partial class SqlMapper
    {
        public static System.Collections.Generic.IEnumerable<T> Query<T>(
            System.Data.IDbConnection cnn,
            string sql,
            object? param = null,
            System.Data.IDbTransaction? transaction = null,
            bool buffered = true,
            int? commandTimeout = null,
            System.Data.CommandType? commandType = null) =>
            throw null!;

        public static System.Threading.Tasks.Task<GridReader> QueryMultipleAsync(
            this System.Data.IDbConnection cnn,
            string sql,
            object? param = null) =>
            throw null!;

        public static async System.Collections.Generic.IAsyncEnumerable<T> QueryUnbufferedAsync<T>(
            this System.Data.IDbConnection cnn,
            string sql,
            object? param = null,
            System.Data.IDbTransaction? transaction = null,
            int? commandTimeout = null,
            System.Data.CommandType? commandType = null)
        {
            await System.Threading.Tasks.Task.CompletedTask;
            yield break;
        }

        public static System.Threading.Tasks.Task<int> ExecuteAsync(
            this System.Data.IDbConnection cnn,
            CommandDefinition command) =>
            throw null!;

        public sealed class GridReader : System.IAsyncDisposable
        {
            public System.Threading.Tasks.ValueTask DisposeAsync() => default;
        }
    }

    public sealed class CommandDefinition
    {
        public CommandDefinition(
            string command,
            object? parameters = null,
            System.Data.IDbTransaction? transaction = null,
            int? commandTimeout = null,
            System.Data.CommandType? commandType = null,
            System.Data.CommandBehavior flags = System.Data.CommandBehavior.Default,
            System.Threading.CancellationToken cancellationToken = default)
        {
        }
    }
}

""";

    private const string RegistryJson = """
        {
          "scopeTripleOnRow": ["dbo.Runs"],
          "tenantIdOnRow": ["dbo.TenantSettings"]
        }
        """;

    [Fact]
    public async Task ARCH006_reports_unscoped_static_sql_on_scoped_table()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class UnscopedRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(
            connection,
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 68)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_command_definition_named_command_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using Dapper;

public sealed class CommandDefinitionRunsRepository
{
    public void Load(IDbConnection connection, CancellationToken cancellationToken)
    {
        _ = new CommandDefinition(
            cancellationToken: cancellationToken,
            command: "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 88, 77)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_execute_async_command_definition()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using Dapper;

public sealed class ExecuteAsyncCommandDefinitionRunsRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(
            new CommandDefinition(
                "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
                cancellationToken: cancellationToken));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(87, 13, 89, 54)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_execute_async_split_local_command_definition()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using Dapper;

public sealed class ExecuteAsyncSplitLocalCommandDefinitionRunsRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        CommandDefinition command;
        command = new(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(87, 19, 89, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_execute_async_local_command_definition()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using Dapper;

public sealed class ExecuteAsyncLocalCommandDefinitionRunsRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        CommandDefinition command = new(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 37, 88, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_target_typed_command_definition()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class TargetTypedCommandDefinitionRunsRepository
{
    public void Load(IDbConnection connection)
    {
        const string sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        CommandDefinition command = new(sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 37, 86, 45)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006a_reports_unanalyzable_sql_for_bracketed_table_reference()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class BracketedDynamicRunsRepository
{
    public void Load(IDbConnection connection, string filterColumn)
    {
        _ = SqlMapper.Query<int>(
            connection,
            "SELECT RunId FROM [dbo].[Runs] WHERE " + filterColumn + " IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 81)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006b_reports_empty_exemption_justification()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Probe
{
using ArchLucid.Core.Tenancy;

[TenantScopeExempt(TenantScopeExemptReason.Operational, "")]
public sealed class BadExemptionRepository
{
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.EmptyExemptionJustificationRule)
            .WithSpan(80, 2, 80, 60)
            .WithArguments("ArchLucid.Persistence.Probe.BadExemptionRepository");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_static_sql_for_query_multiple_async()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class QueryMultipleRunsRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection)
    {
        await using SqlMapper.GridReader _ = await connection.QueryMultipleAsync(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 52, 86, 68)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006a_reports_unanalyzable_sql_when_scoped_table_referenced()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class DynamicRunsRepository
{
    public void Load(IDbConnection connection, string filterColumn)
    {
        _ = SqlMapper.Query<int>(
            connection,
            "SELECT RunId FROM dbo.Runs WHERE " + filterColumn + " IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 77)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_local_assigned_in_nested_block()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class NestedBlockLocalRunsRepository
{
    public void Load(IDbConnection connection, bool includeArchived)
    {
        string sql;

        if (includeArchived)
        {
            sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        }
        else
        {
            sql = "SELECT 1";
        }

        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(96, 13, 96, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_field_built_with_compound_assignment()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class CompoundAssignmentRunsRepository
{
    private string unscopedRunsSql;

    public void Load(IDbConnection connection)
    {
        unscopedRunsSql += "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, unscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_auto_property_assigned_in_instance_method()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class AutoPropertyRunsRepository
{
    private string UnscopedRunsSql { get; set; } = string.Empty;

    public void Load(IDbConnection connection)
    {
        UnscopedRunsSql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_field_assigned_in_instance_method()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class MethodFieldRunsRepository
{
    private string unscopedRunsSql;

    public void Load(IDbConnection connection)
    {
        unscopedRunsSql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, unscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_field_assigned_in_constructor()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class ConstructorFieldRunsRepository
{
    private readonly string unscopedRunsSql;

    public ConstructorFieldRunsRepository()
    {
        unscopedRunsSql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
    }

    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, unscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(92, 13, 92, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_local_assigned_after_declaration()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class SplitLocalRunsRepository
{
    public void Load(IDbConnection connection)
    {
        string sql;
        sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(87, 13, 87, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_non_const_local_variable()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class LocalVariableRunsRepository
{
    public void Load(IDbConnection connection)
    {
        string sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 86, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006a_reports_unanalyzable_sql_when_non_const_local_variable_references_scoped_table()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class DynamicLocalRunsRepository
{
    public void Load(IDbConnection connection, string filterColumn)
    {
        string sql = "SELECT RunId FROM dbo.Runs WHERE " + filterColumn + " IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 86, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_when_const_head_concatenated_with_runtime_filter()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class ConstHeadConcatRunsRepository
{
    private const string RunsSelectHead = "SELECT RunId FROM dbo.Runs WHERE ";

    public void Load(IDbConnection connection, string filterColumn)
    {
        string sql = RunsSelectHead + filterColumn + " IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_when_interpolated_string_retains_literal_segments_with_runtime_hole()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System;
using System.Data;
using Dapper;

public sealed class InterpolatedLiteralRunsRepository
{
    public void Load(IDbConnection connection, Guid tenantId)
    {
        _ = SqlMapper.Query<int>(
            connection,
            $"SELECT RunId FROM dbo.Runs WHERE TenantId = {tenantId}");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 88, 71)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_when_string_concat_merges_runtime_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System;
using System.Data;
using Dapper;

public sealed class StringConcatRunsRepository
{
    public void Load(IDbConnection connection, string filterColumn)
    {
        _ = SqlMapper.Query<int>(
            connection,
            string.Concat("SELECT RunId FROM dbo.Runs WHERE ", filterColumn, " IS NULL"));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 88, 90)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_static_readonly_field()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class StaticReadonlyRunsRepository
{
    private static readonly string UnscopedRunsSql =
        "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";

    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_property_with_initializer()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class PropertyInitializedRunsRepository
{
    private string UnscopedRunsSql { get; } =
        "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";

    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_does_not_analyze_stored_procedure_name_when_command_type_is_stored_procedure()
    {
        const string executeAsyncStub = """

namespace Dapper
{
    public static partial class SqlMapper
    {
        public static System.Threading.Tasks.Task<int> ExecuteAsync(
            System.Data.IDbConnection cnn,
            string sql,
            object? param = null,
            System.Data.IDbTransaction? transaction = null,
            int? commandTimeout = null,
            System.Data.CommandType? commandType = null) =>
            throw null!;
    }
}
""";

        const string testCode = SharedStubs + executeAsyncStub +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class StoredProcedureRunsRepository
{
    public System.Threading.Tasks.Task LoadAsync(IDbConnection connection)
    {
        return SqlMapper.ExecuteAsync(
            connection,
            "usp_LoadRuns",
            commandType: CommandType.StoredProcedure);
    }
}
}
""";

        await RunPersistenceAnalyzerTestAsync(testCode);
    }

    [Fact]
    public async Task ARCH006_reports_primary_key_delete_on_triple_scoped_table()
    {
        const string executeAsyncStub = """

namespace Dapper
{
    public static partial class SqlMapper
    {
        public static System.Threading.Tasks.Task<int> ExecuteAsync(
            System.Data.IDbConnection cnn,
            string sql,
            object? param = null) =>
            throw null!;
    }
}
""";

        const string testCode = SharedStubs + executeAsyncStub +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class RunsRepository
{
    public System.Threading.Tasks.Task DeleteAsync(IDbConnection connection, int runId)
    {
        return SqlMapper.ExecuteAsync(
            connection,
            "DELETE FROM dbo.Runs WHERE RunId = @runId");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(96, 16, 98, 57)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006a_reports_unanalyzable_sql_for_string_format_table_reference()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class StringFormatRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(
            connection,
            string.Format("SELECT RunId FROM {0}", "dbo.Runs"));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 64)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_ternary_local_initializer()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class TernaryRunsRepository
{
    public void Load(IDbConnection connection, bool includeArchived)
    {
        string sql = includeArchived
            ? "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL"
            : "SELECT 1";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_string_format_with_format_provider()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Globalization;
using Dapper;

public sealed class FormatProviderRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(
            connection,
            string.Format(
                CultureInfo.InvariantCulture,
                "SELECT RunId FROM {0} WHERE ArchivedUtc IS NULL",
                "dbo.Runs"));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 91, 29)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_null_coalescing_at_query_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class NullCoalescingQueryArgumentRunsRepository
{
    public void Load(IDbConnection connection, string? configured)
    {
        _ = SqlMapper.Query<int>(
            connection,
            configured ?? "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 82)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_when_interpolation_hole_uses_string_format_with_runtime_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System;
using System.Data;
using Dapper;

public sealed class InterpolatedStringFormatHoleRunsRepository
{
    public void Load(IDbConnection connection, Guid tenantId)
    {
        _ = SqlMapper.Query<int>(
            connection,
            $"SELECT RunId FROM dbo.Runs WHERE {string.Format("{0} = @TenantId", tenantId)}");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 13, 88, 94)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_ternary_method_return_at_query_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class TernaryFactoryReturnRunsRepository
{
    private static string BuildSql(bool full, string filterColumn) =>
        full
            ? "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL"
            : "SELECT RunId FROM dbo.Runs WHERE " + filterColumn + " IS NULL";

    public void Load(IDbConnection connection, bool full)
    {
        _ = SqlMapper.Query<int>(connection, BuildSql(full, "ArchivedUtc"));
    }
}
}
""";

        DiagnosticResult expectedOne = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(90, 13, 90, 76)
            .WithArguments("dbo.Runs");

        DiagnosticResult expectedTwo = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(90, 13, 90, 76)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expectedOne, expectedTwo);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_property_value_copied_to_local_before_query()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class PropertyCopiedToLocalRunsRepository
{
    private sealed class SqlHolder
    {
        public string Sql { get; set; } = string.Empty;
    }

    public void Load(IDbConnection connection)
    {
        SqlHolder holder = new();
        holder.Sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        string sql = holder.Sql;
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(93, 13, 93, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_nested_null_coalescing_at_query_argument()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class NestedNullCoalescingQueryArgumentRunsRepository
{
    public void Load(IDbConnection connection, string? configuredA, string? configuredB)
    {
        _ = SqlMapper.Query<int>(
            connection,
            (configuredA ?? configuredB) ?? "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 87, 100)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_query_multiple_async_with_string_join()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System;
using System.Data;
using Dapper;

public sealed class QueryMultipleJoinRunsRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection)
    {
        await using SqlMapper.GridReader _ = await connection.QueryMultipleAsync(
            string.Join(";", "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL", "SELECT 1"));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(86, 52, 87, 98)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_property_built_with_compound_assignment()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class PropertyCompoundAssignmentRunsRepository
{
    private sealed class SqlBuilder
    {
        public string Sql { get; set; } = string.Empty;
    }

    public void Load(IDbConnection connection)
    {
        SqlBuilder builder = new();
        builder.Sql = "SELECT RunId";
        builder.Sql += " FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, builder.Sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(93, 13, 93, 58)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_conditional_literal_arm_when_other_arm_uses_scope_helper()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Sql
{
    public static class RunChildRunScopeSql
    {
        public static string AndTripleWhere(string sql) => sql;
    }
}

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using ArchLucid.Persistence.Sql;
using Dapper;

public sealed class ConditionalScopeHelperRunsRepository
{
    public void Load(IDbConnection connection, bool useScopeHelper)
    {
        string sql = useScopeHelper
            ? RunChildRunScopeSql.AndTripleWhere("SELECT 1")
            : "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(97, 13, 97, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_conditional_literal_arm_when_other_arm_uses_scope_helper_and_sql_is_concatenated_with_static_suffix()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Sql
{
    public static class RunChildRunScopeSql
    {
        public static string AndTripleWhere(string sql) => sql;
    }
}

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using ArchLucid.Persistence.Sql;
using Dapper;

public sealed class ConditionalScopeHelperConcatSuffixRunsRepository
{
    public void Load(IDbConnection connection, bool useScopeHelper)
    {
        string sql = (useScopeHelper
                ? RunChildRunScopeSql.AndTripleWhere("SELECT 1")
                : "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL")
            + " ORDER BY CreatedUtc DESC";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(98, 13, 98, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }


    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_switch_expression_when_other_arm_uses_scope_helper_and_sql_is_concatenated_with_static_suffix()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Sql
{
    public static class RunChildRunScopeSql
    {
        public static string AndTripleWhere(string sql) => sql;
    }
}

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using ArchLucid.Persistence.Sql;
using Dapper;

public sealed class SwitchScopeHelperConcatSuffixRunsRepository
{
    public void Load(IDbConnection connection, bool useScopeHelper)
    {
        string sql = (useScopeHelper switch
            {
                true => RunChildRunScopeSql.AndTripleWhere("SELECT 1"),
                false => "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            })
            + " ORDER BY CreatedUtc DESC";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(100, 13, 100, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_string_concat_conditional_literal_arm_when_other_arm_uses_scope_helper_and_sql_includes_static_suffix()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Sql
{
    public static class RunChildRunScopeSql
    {
        public static string AndTripleWhere(string sql) => sql;
    }
}

namespace ArchLucid.Persistence.Repositories
{
using System;
using System.Data;
using ArchLucid.Persistence.Sql;
using Dapper;

public sealed class StringConcatConditionalScopeHelperSuffixRunsRepository
{
    public void Load(IDbConnection connection, bool useScopeHelper)
    {
        string sql = string.Concat(
            useScopeHelper
                ? RunChildRunScopeSql.AndTripleWhere("SELECT 1")
                : "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            " ORDER BY CreatedUtc DESC");
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(100, 13, 100, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_string_concat_of_two_conditionals_when_second_literal_arm_uses_dbo_runs()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Sql
{
    public static class RunChildRunScopeSql
    {
        public static string AndTripleWhere(string sql) => sql;
    }
}

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using ArchLucid.Persistence.Sql;
using Dapper;

public sealed class StringConcatTwoConditionalsRunsRepository
{
    public void Load(IDbConnection connection, bool useScopeHelper, bool useScopeHelper2)
    {
        string sql = string.Concat(
            useScopeHelper
                ? RunChildRunScopeSql.AndTripleWhere("SELECT 1")
                : "SELECT 1",
            useScopeHelper2
                ? RunChildRunScopeSql.AndTripleWhere("SELECT 2")
                : "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL");
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(101, 13, 101, 50)
            .WithArguments("dbo.Runs");

        DiagnosticResult expectedSecond = expected;

        await RunPersistenceAnalyzerTestAsync(testCode, expected, expectedSecond);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_property_assigned_before_command_definition()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Dapper;

public sealed class PropertyAssignedCommandDefinitionRunsRepository
{
    private sealed class SqlHolder
    {
        public string Sql { get; set; } = string.Empty;
    }

    public async Task LoadAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        SqlHolder holder = new();
        holder.Sql = "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        await connection.ExecuteAsync(new CommandDefinition(holder.Sql, cancellationToken: cancellationToken));
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(94, 39, 94, 110)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_null_coalescing_local_initializer()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class NullCoalescingRunsRepository
{
    public void Load(IDbConnection connection)
    {
        string? configured = null;
        string sql = configured ?? "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(87, 13, 87, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_switch_expression_local_initializer()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class SwitchExpressionRunsRepository
{
    public void Load(IDbConnection connection, bool includeArchived)
    {
        string sql = includeArchived switch
        {
            true => "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            false => "SELECT 1",
        };
        _ = SqlMapper.Query<int>(connection, sql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(90, 13, 90, 50)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_local_function_returning_sql()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class LocalFunctionRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, GetRunsSql());
    }

    private static string GetRunsSql() =>
        "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 13, 85, 59)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_nested_local_function()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class NestedLocalFunctionRunsRepository
{
    public void Load(IDbConnection connection)
    {
        string GetRunsSql() =>
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";

        _ = SqlMapper.Query<int>(connection, GetRunsSql());
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 59)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_expression_bodied_property()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class ExpressionBodiedPropertyRunsRepository
{
    private static string UnscopedRunsSql =>
        "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";

    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(88, 13, 88, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_sql_for_expression_bodied_property_get_accessor()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class ExpressionBodiedPropertyGetterRunsRepository
{
    private static string UnscopedRunsSql
    {
        get => "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
    }

    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(90, 13, 90, 62)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_does_not_crash_when_sql_field_lives_in_partial_class_sibling_file()
    {
        const string sqlFieldFile =
            """

namespace ArchLucid.Persistence.Repositories
{
public sealed partial class PartialFileRunsRepository
{
    private static readonly string UnscopedRunsSql =
        "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL";
}
}
""";

        const string queryFile =
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed partial class PartialFileRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = SqlMapper.Query<int>(connection, UnscopedRunsSql);
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan("Query.cs", 11, 13, 11, 62)
            .WithArguments("dbo.Runs");

        CSharpAnalyzerTest<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier> test = new()
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
            SolutionTransforms = { MarkAssemblyAsArchLucidPersistence },
            TestState =
            {
                AdditionalFiles =
                {
                    ("tenant_scoped_tables.v1.json", Microsoft.CodeAnalysis.Text.SourceText.From(RegistryJson)),
                },
                Sources =
                {
                    ("Stubs.cs", SharedStubs),
                    ("SqlField.cs", sqlFieldFile),
                    ("Query.cs", queryFile),
                },
            },
        };

        test.ExpectedDiagnostics.Add(expected);

        await test.RunAsync();
    }

    [Fact]
    public async Task ARCH006b_reports_empty_exemption_justification_on_record_declaration()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Probe
{
using ArchLucid.Core.Tenancy;

[TenantScopeExempt(TenantScopeExemptReason.Operational, "")]
public sealed record BadExemptionRecord;
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.EmptyExemptionJustificationRule)
            .WithSpan(80, 2, 80, 60)
            .WithArguments("ArchLucid.Persistence.Probe.BadExemptionRecord");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_reports_unscoped_static_sql_for_query_unbuffered_async()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class QueryUnbufferedRunsRepository
{
    public async System.Threading.Tasks.Task StreamAsync(IDbConnection connection)
    {
        await foreach (int _ in connection.QueryUnbufferedAsync<int>(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL"))
        {
        }
    }
}
}
""";

        DiagnosticResult expected = CSharpAnalyzerVerifier<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier>
            .Diagnostic(Arch006Descriptor.UnscopedTableRule)
            .WithSpan(85, 33, 86, 68)
            .WithArguments("dbo.Runs");

        await RunPersistenceAnalyzerTestAsync(testCode, expected);
    }

    [Fact]
    public async Task ARCH006_does_not_analyze_command_definition_when_command_type_is_stored_procedure()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class CommandDefinitionStoredProcRunsRepository
{
    public void Load(IDbConnection connection)
    {
        _ = new CommandDefinition(
            "usp_LoadRuns",
            commandType: CommandType.StoredProcedure);
        _ = connection.ExecuteAsync(new CommandDefinition(
            "usp_LoadRuns",
            commandType: CommandType.StoredProcedure));
    }
}
}
""";

        await RunPersistenceAnalyzerTestAsync(testCode);
    }

    [Fact]
    public async Task ARCH006_does_not_analyze_sql_text_on_command_definition_when_command_type_is_stored_procedure()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class CommandDefinitionStoredProcSqlTextRepository
{
    public void Load(IDbConnection connection)
    {
        _ = new CommandDefinition(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            commandType: CommandType.StoredProcedure);
    }
}
}
""";

        await RunPersistenceAnalyzerTestAsync(testCode);
    }

    [Fact]
    public async Task ARCH006_does_not_analyze_execute_async_string_when_command_type_is_stored_procedure()
    {
        const string executeAsyncStub = """

namespace Dapper
{
    public static partial class SqlMapper
    {
        public static System.Threading.Tasks.Task<int> ExecuteAsync(
            this System.Data.IDbConnection cnn,
            string sql,
            object? param = null,
            System.Data.IDbTransaction? transaction = null,
            int? commandTimeout = null,
            System.Data.CommandType? commandType = null) =>
            throw null!;
    }
}
""";

        const string testCode = SharedStubs + executeAsyncStub +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using Dapper;

public sealed class ExecuteAsyncStoredProcSqlRepository
{
    public System.Threading.Tasks.Task LoadAsync(IDbConnection connection)
    {
        return connection.ExecuteAsync(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            commandType: CommandType.StoredProcedure);
    }
}
}
""";

        await RunPersistenceAnalyzerTestAsync(testCode);
    }

    [Fact]
    public async Task ARCH006_does_not_analyze_execute_async_local_command_definition_when_command_type_is_stored_procedure()
    {
        const string testCode = SharedStubs +
            """

namespace ArchLucid.Persistence.Repositories
{
using System.Data;
using System.Threading;
using Dapper;

public sealed class ExecuteAsyncLocalStoredProcCommandDefinitionRepository
{
    public async System.Threading.Tasks.Task LoadAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        CommandDefinition command = new(
            "SELECT RunId FROM dbo.Runs WHERE ArchivedUtc IS NULL",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
}
}
""";

        await RunPersistenceAnalyzerTestAsync(testCode);
    }

    private static async Task RunPersistenceAnalyzerTestAsync(
        string testCode,
        params DiagnosticResult[] expectedDiagnostics)
    {
        CSharpAnalyzerTest<TenantScopedQueryScopeBindingAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = testCode,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
            SolutionTransforms = { MarkAssemblyAsArchLucidPersistence },
            TestState =
            {
                AdditionalFiles =
                {
                    ("tenant_scoped_tables.v1.json", Microsoft.CodeAnalysis.Text.SourceText.From(RegistryJson)),
                },
            },
        };

        test.ExpectedDiagnostics.AddRange(expectedDiagnostics);

        await test.RunAsync();
    }

    private static Solution MarkAssemblyAsArchLucidPersistence(Solution solution, ProjectId projectId) =>
        solution.WithProjectAssemblyName(projectId, "ArchLucid.Persistence");
}
