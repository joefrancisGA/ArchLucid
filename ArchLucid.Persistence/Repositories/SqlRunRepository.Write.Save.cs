using System.Data;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.Persistence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Sql;
using ArchLucid.Persistence.Transactions;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Repositories;

public sealed partial class SqlRunRepository
{

    public async Task SaveAsync(
        RunRecord run,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(run);
        PersistenceTenantScope.RequireEntityTenant(run.TenantId);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        const string sql = RunRepositorySql.Insert;

        object insertParams = RunRecordParameters.Insert(run);

        if (connection is not null)
        {
            // Trial quota consumption and run creation must commit or roll back together.
            // A caller-owned connection without a transaction could consume the allowance
            // even when the subsequent run INSERT fails.
            if (RunRepositoryCore.ShouldConsumeTrialRunAllowanceOnCreate(run) && transaction is null)
                throw new InvalidOperationException(
                    "Trial run creation requires a caller-owned transaction when a connection is supplied.");

            if (RunRepositoryCore.ShouldConsumeTrialRunAllowanceOnCreate(run))
                await _tenantRepository.TryIncrementActiveTrialRunAsync(run.TenantId, ct, connection, transaction).ConfigureAwait(false);

            byte[] stamp = await connection.QuerySingleAsync<byte[]>(
                new CommandDefinition(sql, insertParams, transaction, cancellationToken: ct)).ConfigureAwait(false);
            run.RowVersion = stamp;

            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
        await using SqlTransaction tran = (SqlTransaction)await owned.BeginTransactionAsync(ct).ConfigureAwait(false);

        try
        {
            if (RunRepositoryCore.ShouldConsumeTrialRunAllowanceOnCreate(run))
                await _tenantRepository.TryIncrementActiveTrialRunAsync(run.TenantId, ct, owned, tran).ConfigureAwait(false);

            byte[] ownedStamp =
                await owned.QuerySingleAsync<byte[]>(new CommandDefinition(sql, insertParams, tran, cancellationToken: ct)).ConfigureAwait(false);
            await tran.CommitAsync(ct).ConfigureAwait(false);
            run.RowVersion = ownedStamp;
        }
        catch
        {
            await tran.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task UpdateAsync(
        RunRecord run,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(run);
        PersistenceTenantScope.RequireEntityTenant(run.TenantId);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        const string sql = RunRepositorySql.Update;

        if (connection is not null)
        {
            await EnsureCommittedRunHeaderAnchorsUnchangedAsync(connection, transaction, run, ct).ConfigureAwait(false);
            await ApplyUpdateAsync(connection, transaction, run, sql, ct).ConfigureAwait(false);

            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
        await using SqlTransaction ownedTransaction =
            (SqlTransaction)await owned.BeginTransactionAsync(ct).ConfigureAwait(false);
        await EnsureCommittedRunHeaderAnchorsUnchangedAsync(owned, ownedTransaction, run, ct).ConfigureAwait(false);
        await ApplyUpdateAsync(owned, ownedTransaction, run, sql, ct).ConfigureAwait(false);
        await ownedTransaction.CommitAsync(ct).ConfigureAwait(false);
    }

    private static async Task EnsureCommittedRunHeaderAnchorsUnchangedAsync(
        IDbConnection connection,
        IDbTransaction? transaction,
        RunRecord run,
        CancellationToken ct)
    {
        RunRecord? persisted = await LoadRunForAnchorGuardAsync(connection, transaction, run, ct).ConfigureAwait(false);
        CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, run);
    }

    private static async Task<RunRecord?> LoadRunForAnchorGuardAsync(
        IDbConnection connection,
        IDbTransaction? transaction,
        RunRecord run,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        return await connection.QuerySingleOrDefaultAsync<RunRecord>(
            new CommandDefinition(
                transaction is null
                    ? RunRepositorySql.SelectAnchorGuardByScopedId
                    : RunRepositorySql.SelectAnchorGuardForUpdateByScopedId,
                RunRecordParameters.AnchorGuardKey(run),
                transaction,
                cancellationToken: ct)).ConfigureAwait(false);
    }

    private static async Task ApplyUpdateAsync(
        IDbConnection connection,
        IDbTransaction? transaction,
        RunRecord run,
        string sql,
        CancellationToken ct)
    {
        byte[]? newStamp;

        try
        {
            newStamp = await connection.QuerySingleOrDefaultAsync<byte[]>(
                new CommandDefinition(
                    sql,
                    RunRecordParameters.Update(run),
                    transaction,
                    cancellationToken: ct)).ConfigureAwait(false);
        }
        catch (SqlException ex) when (ex.Number == CommittedRunHeaderAnchorRegistry.TriggerErrorNumber)
        {
            throw new RunEvidenceAnchorImmutableException(run.RunId);
        }

        if (newStamp is null)
        {
            if (run.RowVersion is not null)
                throw new RunConcurrencyConflictException(run.RunId);

            throw new InvalidOperationException($"Run '{run.RunId:D}' was not found for update.");
        }

        run.RowVersion = newStamp;
    }

    /// <inheritdoc />
    public async Task MarkAuthorityPipelineCommittedAsync(
        ScopeContext scope,
        Guid runId,
        Guid goldenManifestId,
        DateTime completedUtc,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);

        if (runId == Guid.Empty)
            throw new ArgumentException("Run id is required.", nameof(runId));

        if (goldenManifestId == Guid.Empty)
            throw new ArgumentException("Golden manifest id is required.", nameof(goldenManifestId));

        object args = new
        {
            RunId = runId,
            scope.TenantId,
            scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            CommittedStatus = nameof(ArchitectureRunStatus.Committed),
            CompletedUtc = completedUtc,
            GoldenManifestId = goldenManifestId,
        };

        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        CommandDefinition command = new(
            RunRepositorySql.MarkAuthorityPipelineCommitted,
            args,
            connection is null ? null : transaction,
            cancellationToken: ct);

        int affectedRows;
        if (connection is not null)
        {
            affectedRows = await connection.ExecuteScalarAsync<int>(command).ConfigureAwait(false);
        }
        else
        {
            await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
            affectedRows = await owned.ExecuteScalarAsync<int>(command).ConfigureAwait(false);
        }

        if (affectedRows == 0)
            throw new RunConcurrencyConflictException(runId);
    }

    /// <inheritdoc />
    public async Task<bool> TrySetOperatorGovernanceDispositionAsync(
        ScopeContext scope,
        Guid runId,
        string decision,
        string? rationale,
        string actorUserId,
        DateTime occurredUtc,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        RunRepositoryCore.ValidateOperatorGovernanceDispositionArgs(runId, decision, actorUserId);

        object args = RunRecordParameters.ForOperatorGovernanceDisposition(
            scope,
            runId,
            decision,
            rationale,
            actorUserId,
            occurredUtc);

        if (connection is not null)
        {
            int enlistedRows = await connection.ExecuteAsync(
                new CommandDefinition(
                    RunRepositorySql.UpdateOperatorGovernanceDisposition,
                    args,
                    transaction,
                    cancellationToken: ct)).ConfigureAwait(false);

            return enlistedRows > 0;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);

        int rows = await owned.ExecuteAsync(
            new CommandDefinition(
                RunRepositorySql.UpdateOperatorGovernanceDisposition,
                args,
                cancellationToken: ct)).ConfigureAwait(false);

        return rows > 0;
    }
}
