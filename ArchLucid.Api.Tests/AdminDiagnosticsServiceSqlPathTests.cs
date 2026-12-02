using System.Data.Common;
using System.Globalization;

using ArchLucid.Api.Services.Admin;
using ArchLucid.Api.Tests.Support;
using ArchLucid.Application;
using ArchLucid.Application.Common;
using ArchLucid.Application.DataConsistency;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Core.Pagination;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.DataConsistency;
using ArchLucid.Persistence.Coordination.Retrieval;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Admin;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

/// <summary>SQL-backed branches of <see cref="AdminDiagnosticsService" /> using <see cref="ScriptedDbCommand" /> + <see cref="SequencedCommandDbConnection" />.</summary>
[Trait("Suite", "Core")]
public sealed class AdminDiagnosticsServiceSqlPathTests
{
    private sealed record ReadResult(IReadOnlyList<string> ComparisonStrings, IReadOnlyList<Guid> GuidRows)
    {
        public static ReadResult Empty() => new([], []);

        public static ReadResult Strings(params string[] values) => new(values, []);

        /// <returns>Candidate rows surfaced as <see cref="DbDataReader.GetGuid"/>.</returns>
        public static ReadResult OnlyGuids(params Guid[] ids) => new([], ids);
    }

    private sealed class ScriptedSqlSession(Mock<IDbConnectionFactory> factoryProxy)
    {
        private readonly List<Func<DbCommand>> _commandFactories = new();

        public IDbConnectionFactory Factory => factoryProxy.Object;

        public void EnqueueParameterizedReader(ReadResult result, Action<ScriptedDbCommand>? sideEffect = null)
        {
            _commandFactories.Add(() => BuildReaderCommand(result, sideEffect));
        }

        public void EnqueueNonQuery(int rowsAffected, Action<ScriptedDbCommand>? sideEffect = null)
        {
            _commandFactories.Add(() =>
                BuildNonQueryCommand(Task.FromResult(rowsAffected), sideEffect));
        }

        public void EnqueueFaultingNonQuery(Exception fault, Action<ScriptedDbCommand>? sideEffect = null)
        {
            _commandFactories.Add(() =>
                BuildNonQueryCommand(Task.FromException<int>(fault), sideEffect));
        }

        public void EnqueueFaultingReader(Exception fault, Action<ScriptedDbCommand>? sideEffect = null)
        {
            _commandFactories.Add(() =>
            {
                ScriptedDbCommand command = new(CreateParameterTemplate)
                {
                    ReaderAsync = _ => Task.FromException<DbDataReader>(fault)
                };

                sideEffect?.Invoke(command);

                return command;
            });
        }

        public SequencedCommandDbConnection Activate()
        {
            Queue<DbCommand> scripted = new();

            foreach (Func<DbCommand> maker in _commandFactories)
                scripted.Enqueue(maker());

            SequencedCommandDbConnection connection = new(scripted);

            ConfigureTenantOpen(factoryProxy, connection);

            return connection;
        }
    }

    [Fact]
    public async Task GetDataConsistencyOrphanCountsAsync_sqlPath_maps_execute_scalar_pipeline()
    {
        List<object?> scalarSequence = [11L, 22, Convert.ToDecimal(33), Convert.ToDecimal(44)];

        Mock<IDbConnectionFactory> factory = new();

        ScalarConnection(factory, scalarSequence);

        AdminDiagnosticsService sut = CreateDiagnosticsService(factory.Object);

        DataConsistencyOrphanCounts counts =
            await sut.GetDataConsistencyOrphanCountsAsync(CancellationToken.None);

        DataConsistencyOrphanCounts expected = new(
            ComparisonRecordsLeftRunIdOrphans: 0,
            ComparisonRecordsRightRunIdOrphans: 0,
            GoldenManifestsRunIdOrphans: 11,
            FindingsSnapshotsRunIdOrphans: 22,
            ContextSnapshotsRunIdOrphans: 33,
            GraphSnapshotsRunIdOrphans: 44);

        Assert.Equal(expected, counts);
    }

    [Fact]
    public async Task GetDataConsistencyOrphanCountsAsync_sqlPath_null_scalar_maps_to_zero()
    {
        // ExecuteCountAsync falls through to Convert.ToInt64 when the scalar is not long (including DB null).
        List<object?> scalarSequence = [null, 7L, 8L, 9L];

        Mock<IDbConnectionFactory> factory = new();

        ScalarConnection(factory, scalarSequence);

        AdminDiagnosticsService sut = CreateDiagnosticsService(factory.Object);

        DataConsistencyOrphanCounts counts =
            await sut.GetDataConsistencyOrphanCountsAsync(CancellationToken.None);

        DataConsistencyOrphanCounts expected = new(0, 0, 0, 7, 8, 9);

        Assert.Equal(expected, counts);
    }

    [Fact]
    public async Task RemediateOrphanComparisonRecordsAsync_dryRun_sql_reads_candidates_without_audit()
    {
        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Strings("comparison-key-42"));

        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        OrphanComparisonRemediationResult result =
            await sut.RemediateOrphanComparisonRecordsAsync(true, 5, CancellationToken.None);

        Assert.True(result.DryRun);
        Assert.Equal(1, result.RowCount);
        Assert.Single(result.ComparisonRecordIds);
        Assert.Equal("comparison-key-42", result.ComparisonRecordIds[0]);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateOrphanComparisonRecordsAsync_execute_sql_audits_deleted_rows()
    {
        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Strings("audit-target"));
        session.EnqueueParameterizedReader(ReadResult.Strings("audit-target"));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        OrphanComparisonRemediationResult result =
            await sut.RemediateOrphanComparisonRecordsAsync(false, 55, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(1, result.RowCount);
        Assert.Single(result.ComparisonRecordIds);

        audit.Verify(
            svc => svc.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.ComparisonRecordOrphansRemediated
                    && DataJsonFragments(
                        auditEvent.DataJson,
                        "\"dryRun\":false",
                        "\"deletedCount\":1",
                        "audit-target")),
                It.IsAny<IArchLucidUnitOfWork>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(1, transaction.CommitCalls);
        Assert.Equal(0, transaction.RollbackCalls);
    }

    [Fact]
    public async Task RemediateOrphanComparisonRecordsAsync_execute_sql_when_no_candidates_skips_transaction()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Empty());

        SequencedCommandDbConnection connection = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateOrphanComparisonRecordsAsync(false, 10, CancellationToken.None);

        Assert.False(connection.HasScheduledBeginTransaction);
    }

    [Fact]
    public async Task RemediateOrphanComparisonRecordsAsync_execute_sql_fault_on_delete_reader_rolls_back()
    {
        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Strings("will-fail-delete"));
        session.EnqueueFaultingReader(new InvalidOperationException("delete reader fault"));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.RemediateOrphanComparisonRecordsAsync(false, 3, CancellationToken.None));

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(0, transaction.CommitCalls);
        Assert.Equal(1, transaction.RollbackCalls);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateOrphanComparisonRecordsAsync_execute_sql_empty_delete_output_skips_audit_but_commits()
    {
        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Strings("candidate-with-no-output"));
        session.EnqueueParameterizedReader(ReadResult.Empty());

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        OrphanComparisonRemediationResult result =
            await sut.RemediateOrphanComparisonRecordsAsync(false, 12, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(0, result.RowCount);
        Assert.Empty(result.ComparisonRecordIds);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(1, transaction.CommitCalls);
        Assert.Equal(0, transaction.RollbackCalls);
    }

    [Fact]
    public async Task RemediateOrphanGoldenManifestsAsync_dryRun_sql_projects_manifest_candidates()
    {
        Guid manifestId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(manifestId));

        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        OrphanGoldenManifestRemediationResult result =
            await sut.RemediateOrphanGoldenManifestsAsync(true, 9, CancellationToken.None);

        Assert.True(result.DryRun);
        Assert.Equal(1, result.RowCount);
        Assert.Single(result.ManifestIds);
        Assert.Equal(manifestId.ToString("D", CultureInfo.InvariantCulture), result.ManifestIds[0]);
    }

    [Fact]
    public async Task RemediateOrphanGoldenManifestsAsync_execute_sql_commits_bundle_delete_then_manifest_delete()
    {
        Guid manifestId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(manifestId));
        session.EnqueueNonQuery(1);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(manifestId));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        OrphanGoldenManifestRemediationResult result =
            await sut.RemediateOrphanGoldenManifestsAsync(false, 4, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(1, result.RowCount);

        audit.Verify(
            svc => svc.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.GoldenManifestOrphansRemediated
                    && DataJsonFragments(
                        auditEvent.DataJson,
                        "\"dryRun\":false",
                        manifestId.ToString("D", CultureInfo.InvariantCulture))),
                It.IsAny<IArchLucidUnitOfWork>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(1, transaction.CommitCalls);
        Assert.Equal(0, transaction.RollbackCalls);
    }

    [Fact]
    public async Task RemediateOrphanGoldenManifests_execute_sql_fault_during_bundle_delete_rolls_transaction_back()
    {
        Guid manifestId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(manifestId));
        session.EnqueueFaultingNonQuery(new InvalidOperationException("bundle delete fault"));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.RemediateOrphanGoldenManifestsAsync(false, 2, CancellationToken.None));

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(0, transaction.CommitCalls);
        Assert.Equal(1, transaction.RollbackCalls);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateOrphanGoldenManifests_execute_sql_when_no_candidates_skips_transaction()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Empty());

        SequencedCommandDbConnection connection = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateOrphanGoldenManifestsAsync(false, 8, CancellationToken.None);

        Assert.False(connection.HasScheduledBeginTransaction);
    }

    [Fact]
    public async Task RemediateOrphanFindingsSnapshotsAsync_dryRun_sql_projects_snapshot_candidates()
    {
        Guid snapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(snapshotId));

        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        OrphanFindingsSnapshotRemediationResult result =
            await sut.RemediateOrphanFindingsSnapshotsAsync(true, 11, CancellationToken.None);

        Assert.True(result.DryRun);
        Assert.Equal(1, result.RowCount);
        Assert.Single(result.FindingsSnapshotIds);
        Assert.Equal(snapshotId.ToString("D", CultureInfo.InvariantCulture), result.FindingsSnapshotIds[0]);
    }

    [Fact]
    public async Task RemediateOrphanFindingsSnapshots_execute_sql_when_no_candidates_skips_transaction()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Empty());

        SequencedCommandDbConnection connection = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateOrphanFindingsSnapshotsAsync(false, 7, CancellationToken.None);

        Assert.False(connection.HasScheduledBeginTransaction);
    }

    [Fact]
    public async Task RemediateOrphanFindingsSnapshots_execute_sql_fault_on_delete_reader_rolls_back()
    {
        Guid snapshotId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(snapshotId));
        session.EnqueueFaultingReader(new InvalidOperationException("findings delete reader fault"));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.RemediateOrphanFindingsSnapshotsAsync(false, 5, CancellationToken.None));

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(0, transaction.CommitCalls);
        Assert.Equal(1, transaction.RollbackCalls);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateOrphanFindingsSnapshotsAsync_execute_sql_logs_findings_audit()
    {
        Guid snapshotId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        Mock<IAuditService> audit = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(snapshotId));
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(snapshotId));

        SequencedCommandDbConnection connection = session.Activate();

        RecordingDbTransaction transaction = AttachTransaction(connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object);

        OrphanFindingsSnapshotRemediationResult result =
            await sut.RemediateOrphanFindingsSnapshotsAsync(false, 6, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(1, result.RowCount);

        audit.Verify(
            svc => svc.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.FindingsSnapshotOrphansRemediated
                    && DataJsonFragments(
                        auditEvent.DataJson,
                        "\"dryRun\":false",
                        snapshotId.ToString("D", CultureInfo.InvariantCulture))),
                It.IsAny<IArchLucidUnitOfWork>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.False(connection.HasScheduledBeginTransaction);
        Assert.Equal(1, transaction.CommitCalls);
        Assert.Equal(0, transaction.RollbackCalls);
    }

    [Fact]
    public async Task RemediateOrphan_comparison_clamps_MaxRows_to_MaxListingTake()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedDbCommand? capture = null;

        ScriptedSqlSession session = new(factoryOuter);

        session.EnqueueParameterizedReader(
            ReadResult.Empty(),
            scripted => capture = scripted);

        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateOrphanComparisonRecordsAsync(true, 50_000, CancellationToken.None);

        Assert.NotNull(capture);

        DbParameter? maxRowsParameter = FindParameter(capture!.Parameters, "@MaxRows");

        Assert.NotNull(maxRowsParameter);
        Assert.Equal(
            PaginationDefaults.MaxListingTake,
            Convert.ToInt32(maxRowsParameter.Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task RemediateOrphan_findings_clamps_MaxRows_to_MaxListingTake()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedDbCommand? capture = null;

        ScriptedSqlSession session = new(factoryOuter);

        session.EnqueueParameterizedReader(
            ReadResult.Empty(),
            scripted => capture = scripted);

        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateOrphanFindingsSnapshotsAsync(true, 50_000, CancellationToken.None);

        Assert.NotNull(capture);

        DbParameter? maxRowsParameter = FindParameter(capture!.Parameters, "@MaxRows");

        Assert.NotNull(maxRowsParameter);
        Assert.Equal(
            PaginationDefaults.MaxListingTake,
            Convert.ToInt32(maxRowsParameter.Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task GetDataConsistencyStaleInFlightSnapshotAsync_sqlPath_maps_count_and_sample_guids()
    {
        Guid sampleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        Mock<IDbConnectionFactory> factoryOuter = new();
        Queue<DbCommand> queue = new();

        queue.Enqueue(new ScriptedDbCommand(CreateParameterTemplate)
        {
            ScalarAsync = _ => Task.FromResult<object?>(3L)
        });
        queue.Enqueue(BuildReaderCommand(ReadResult.OnlyGuids(sampleId), null));

        SequencedCommandDbConnection connection = new(queue);
        ConfigureTenantOpen(factoryOuter, connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(factoryOuter.Object);

        DataConsistencyStaleInFlightSnapshot snapshot =
            await sut.GetDataConsistencyStaleInFlightSnapshotAsync(10, CancellationToken.None);

        Assert.Equal(3, snapshot.Count);
        Assert.Equal([sampleId.ToString("D")], snapshot.SampleRunIds);
    }

    [Fact]
    public async Task RemediateStaleInFlightRunsAsync_dryRun_sql_reads_candidates_without_audit_or_archive()
    {
        Guid candidateId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Mock<IAuditService> audit = new();
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(candidateId));
        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object, runs);

        StaleInFlightRemediationResult result =
            await sut.RemediateStaleInFlightRunsAsync(true, 5, CancellationToken.None);

        Assert.True(result.DryRun);
        Assert.Equal(1, result.CandidateCount);
        Assert.Equal([candidateId.ToString("D")], result.CandidateRunIds);
        Assert.Empty(result.ArchivedRunIds);
        Assert.Empty(result.Failed);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        runs.Verify(
            r => r.ArchiveRunsByIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateStaleInFlightRunsAsync_execute_archives_and_audits_staleInFlight()
    {
        Guid candidateId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        Mock<IAuditService> audit = new();
        Mock<IRunRepository> runs = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(candidateId));
        _ = session.Activate();

        RunArchiveByIdsResult archiveResult = new()
        {
            SucceededRunIds = [candidateId],
            ArchivedRuns =
            [
                new ArchivedRunScopeRow
                {
                    RunId = candidateId,
                    TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ScopeProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333")
                }
            ],
            Failed = [],
            ChildCascade = new RunArchiveChildCascadeCounts { GoldenManifests = 1 }
        };

        _ = runs
            .Setup(r => r.ArchiveRunsByIdsAsync(
                It.Is<IReadOnlyList<Guid>>(list => list.Count == 1 && list[0] == candidateId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(archiveResult);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object, runs);

        StaleInFlightRemediationResult result =
            await sut.RemediateStaleInFlightRunsAsync(false, 25, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(1, result.CandidateCount);
        Assert.Equal([candidateId.ToString("D")], result.CandidateRunIds);
        Assert.Equal([candidateId.ToString("D")], result.ArchivedRunIds);
        Assert.Empty(result.Failed);

        audit.Verify(
            svc => svc.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.ManifestArchived
                    && DataJsonFragments(
                        auditEvent.DataJson,
                        "\"staleInFlight\"",
                        "\"updatedRuns\":1",
                        candidateId.ToString("D"))),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RemediateStaleInFlightRunsAsync_execute_when_no_candidates_skips_archive()
    {
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Empty());
        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, runs: runs);

        StaleInFlightRemediationResult result =
            await sut.RemediateStaleInFlightRunsAsync(false, 10, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(0, result.CandidateCount);
        Assert.Empty(result.CandidateRunIds);
        Assert.Empty(result.ArchivedRunIds);

        runs.Verify(
            r => r.ArchiveRunsByIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateStaleInFlightRunsAsync_clamps_MaxRows_to_MaxListingTake()
    {
        Mock<IDbConnectionFactory> factoryOuter = new();
        ScriptedDbCommand? capture = null;
        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.Empty(), scripted => capture = scripted);
        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory);

        _ = await sut.RemediateStaleInFlightRunsAsync(true, 50_000, CancellationToken.None);

        Assert.NotNull(capture);
        DbParameter? maxRowsParameter = FindParameter(capture!.Parameters, "@MaxRows");
        Assert.NotNull(maxRowsParameter);
        Assert.Equal(
            PaginationDefaults.MaxListingTake,
            Convert.ToInt32(maxRowsParameter.Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task GetDataConsistencyMissingArchitectureRequestSnapshotAsync_sqlPath_maps_count_and_sample_guids()
    {
        Guid sampleId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

        Mock<IDbConnectionFactory> factoryOuter = new();
        Queue<DbCommand> queue = new();

        queue.Enqueue(new ScriptedDbCommand(CreateParameterTemplate)
        {
            ScalarAsync = _ => Task.FromResult<object?>(2L)
        });
        queue.Enqueue(BuildReaderCommand(ReadResult.OnlyGuids(sampleId), null));

        SequencedCommandDbConnection connection = new(queue);
        ConfigureTenantOpen(factoryOuter, connection);

        AdminDiagnosticsService sut = CreateDiagnosticsService(factoryOuter.Object);

        DataConsistencyMissingArchitectureRequestSnapshot snapshot =
            await sut.GetDataConsistencyMissingArchitectureRequestSnapshotAsync(10, CancellationToken.None);

        Assert.Equal(2, snapshot.Count);
        Assert.Equal([sampleId.ToString("D")], snapshot.SampleRunIds);
    }

    [Fact]
    public async Task RemediateMissingArchitectureRequestRunsAsync_dryRun_sql_reads_candidates_without_audit_or_archive()
    {
        Guid candidateId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        Mock<IAuditService> audit = new();
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(candidateId));
        _ = session.Activate();

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object, runs);

        MissingArchitectureRequestRemediationResult result =
            await sut.RemediateMissingArchitectureRequestRunsAsync(true, 5, CancellationToken.None);

        Assert.True(result.DryRun);
        Assert.Equal(1, result.CandidateCount);
        Assert.Equal([candidateId.ToString("D")], result.CandidateRunIds);
        Assert.Empty(result.ArchivedRunIds);
        Assert.Empty(result.Failed);

        audit.Verify(
            svc => svc.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        runs.Verify(
            r => r.ArchiveRunsByIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemediateMissingArchitectureRequestRunsAsync_execute_archives_and_audits()
    {
        Guid candidateId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        Mock<IAuditService> audit = new();
        Mock<IRunRepository> runs = new();
        Mock<IDbConnectionFactory> factoryOuter = new();

        ScriptedSqlSession session = new(factoryOuter);
        session.EnqueueParameterizedReader(ReadResult.OnlyGuids(candidateId));
        _ = session.Activate();

        RunArchiveByIdsResult archiveResult = new()
        {
            SucceededRunIds = [candidateId],
            ArchivedRuns =
            [
                new ArchivedRunScopeRow
                {
                    RunId = candidateId,
                    TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ScopeProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333")
                }
            ],
            Failed = [],
            ChildCascade = new RunArchiveChildCascadeCounts { GoldenManifests = 0 }
        };

        _ = runs
            .Setup(r => r.ArchiveRunsByIdsAsync(
                It.Is<IReadOnlyList<Guid>>(list => list.Count == 1 && list[0] == candidateId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(archiveResult);

        AdminDiagnosticsService sut = CreateDiagnosticsService(session.Factory, audit.Object, runs);

        MissingArchitectureRequestRemediationResult result =
            await sut.RemediateMissingArchitectureRequestRunsAsync(false, 25, CancellationToken.None);

        Assert.False(result.DryRun);
        Assert.Equal(1, result.CandidateCount);
        Assert.Equal([candidateId.ToString("D")], result.ArchivedRunIds);

        audit.Verify(
            svc => svc.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.ManifestArchived
                    && DataJsonFragments(
                        auditEvent.DataJson,
                        "\"missingArchitectureRequest\"",
                        "\"updatedRuns\":1",
                        candidateId.ToString("D"))),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static void ScalarConnection(Mock<IDbConnectionFactory> factoryProxy,
        IReadOnlyList<object?> scalarSequence)
    {
        Queue<DbCommand> queue = new();

        foreach (object? scalar in scalarSequence)
        {
            ScriptedDbCommand shell = new(CreateParameterTemplate)
            {
                ScalarAsync = _ => Task.FromResult(scalar)
            };

            queue.Enqueue(shell);
        }

        SequencedCommandDbConnection connection = new(queue);

        ConfigureTenantOpen(factoryProxy, connection);
    }

    private static void ConfigureTenantOpen(Mock<IDbConnectionFactory> factory, DbConnection connection) =>
        factory.Setup(f => f.CreateOpenTenantConnectionAsync(It.IsAny<CancellationToken>()))
            .Returns(async (CancellationToken ct) =>
            {
                await connection.OpenAsync(ct);
                return connection;
            });

    private static RecordingDbTransaction AttachTransaction(SequencedCommandDbConnection connection)
    {
        RecordingDbTransaction transaction = new();

        connection.QueueNextBeginTransaction(transaction);

        return transaction;
    }

    private static DbCommand BuildReaderCommand(
        ReadResult result,
        Action<ScriptedDbCommand>? sideEffect)
    {
        ScriptedDbCommand command = new(CreateParameterTemplate)
        {
            ReaderAsync = _ =>
            {
                DbDataReader reader = BuildReader(result);

                return Task.FromResult(reader);
            }
        };

        sideEffect?.Invoke(command);

        return command;
    }

    private static DbCommand BuildNonQueryCommand(
        Task<int> outcome,
        Action<ScriptedDbCommand>? sideEffect)
    {
        ScriptedDbCommand command = new(CreateParameterTemplate)
        {
            NonQueryAsync = _ => outcome
        };

        sideEffect?.Invoke(command);

        return command;
    }

    private static DbDataReader BuildReader(ReadResult result)
    {
        if (result.ComparisonStrings.Count > 0)
            return new ScriptedTabularDbDataReader(result.ComparisonStrings);

        return new ScriptedTabularDbDataReader(result.GuidRows);
    }

    private static DbParameter CreateParameterTemplate()
    {
        Mock<DbParameter> parameter = new(MockBehavior.Loose);

        parameter.SetupAllProperties();

        return parameter.Object;
    }

    private static DbParameter? FindParameter(DbParameterCollection parameters, string name)
    {
        foreach (DbParameter candidate in parameters)
        {
            if (string.Equals(candidate.ParameterName, name, StringComparison.OrdinalIgnoreCase))
                return candidate;
        }

        return null;
    }

    private static bool DataJsonFragments(string? json, params string[] fragments)
    {
        if (json is null)
            return false;

        foreach (string fragment in fragments)
        {
            if (!json.Contains(fragment, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    [Fact]
    public async Task Legacy_usage_summary_rejects_per_tenant_mode_before_opening_a_catalog()
    {
        var factory = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var subject = CreateDiagnosticsService(factory.Object, topologyMode: SqlTopologyMode.SystemWithPerTenantCatalogs);

        await Assert.ThrowsAsync<ConflictException>(() => subject.GetCrossTenantUsageRollupAsync(CancellationToken.None));
        factory.VerifyNoOtherCalls();
    }

    private static AdminDiagnosticsService CreateDiagnosticsService(
        IDbConnectionFactory connectionFactory,
        IAuditService? audit = null,
        Mock<IRunRepository>? runs = null,
        SqlTopologyMode topologyMode = SqlTopologyMode.SingleCatalog)
    {
        Mock<IAdminOutboxSnapshotReader> outboxSnapshot = new();
        Mock<IIntegrationEventOutboxRepository> integration = new();
        Mock<IHostLeaderLeaseRepository> hostLeases = new();
        Mock<IRunRepository> runRepository = runs ?? new Mock<IRunRepository>();

        ArchLucidOptions options = new()
        {
            StorageProvider = "Sql"
        };

        IAuditService auditService = audit ?? new Mock<IAuditService>().Object;

        Mock<IActorContext> actor = new();

        actor.Setup(ctx => ctx.GetActor()).Returns("sql-path-test");

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")
        });

        return AdminDiagnosticsServiceTestFactory.Create(
            connectionFactory,
            Options.Create(options),
            auditService,
            actor.Object,
            scopeProvider.Object,
            CacheTelemetryProvider(),
            outboxSnapshot.Object,
            integration.Object,
            hostLeases.Object,
            runRepository.Object,
            topologyMode);
    }

    private static IOptionsMonitor<MissingArchitectureRequestAutoRemediationOptions>
        MissingArchitectureRequestOptionsMonitor()
    {
        Mock<IOptionsMonitor<MissingArchitectureRequestAutoRemediationOptions>> monitor = new();
        monitor.Setup(m => m.CurrentValue).Returns(new MissingArchitectureRequestAutoRemediationOptions());

        return monitor.Object;
    }

    private static ICacheTelemetrySnapshotProvider CacheTelemetryProvider()
    {
        Mock<ICacheTelemetrySnapshotProvider> cacheTelemetry = new();

        _ = cacheTelemetry.Setup(c => c.GetSnapshot()).Returns(new CacheTelemetrySnapshot());

        return cacheTelemetry.Object;
    }
}
