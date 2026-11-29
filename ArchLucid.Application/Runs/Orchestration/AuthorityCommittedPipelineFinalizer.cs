using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using System.Data;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Common.Analysis;
using ArchLucid.Application.Integration;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Coordination.Retrieval;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>
///     SQL-backed implementation of <see cref="IAuthorityCommittedPipelineFinalizer" /> (shared by the legacy orchestrator
///     and Durable Task commit activities).
/// </summary>
public sealed class AuthorityCommittedPipelineFinalizer(
    IRunRepository runRepository,
    IRetrievalIndexingOutboxRepository retrievalIndexingOutbox,
    IIntegrationEventPublisher integrationEventPublisher,
    IIntegrationEventOutboxRepository integrationEventOutbox,
    IOptionsMonitor<IntegrationEventsOptions> integrationEventsOptions,
    IOptionsMonitor<PublicSiteOptions> publicSiteOptions,
    IGraphSnapshotProjectionCache graphSnapshotProjectionCache,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IAuditService auditService,
    ILogger<AuthorityCommittedPipelineFinalizer> logger, CoverageEngineeringRecorder? coverageEngineering = null) : IAuthorityCommittedPipelineFinalizer
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IRetrievalIndexingOutboxRepository _retrievalIndexingOutbox =
        retrievalIndexingOutbox ?? throw new ArgumentNullException(nameof(retrievalIndexingOutbox));

    private readonly IIntegrationEventPublisher _integrationEventPublisher =
        integrationEventPublisher ?? throw new ArgumentNullException(nameof(integrationEventPublisher));

    private readonly IIntegrationEventOutboxRepository _integrationEventOutbox =
        integrationEventOutbox ?? throw new ArgumentNullException(nameof(integrationEventOutbox));

    private readonly IOptionsMonitor<IntegrationEventsOptions> _integrationEventsOptions =
        integrationEventsOptions ?? throw new ArgumentNullException(nameof(integrationEventsOptions));

    private readonly IOptionsMonitor<PublicSiteOptions> _publicSiteOptions =
        publicSiteOptions ?? throw new ArgumentNullException(nameof(publicSiteOptions));

    private readonly IGraphSnapshotProjectionCache _graphSnapshotProjectionCache =
        graphSnapshotProjectionCache ?? throw new ArgumentNullException(nameof(graphSnapshotProjectionCache));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly ILogger<AuthorityCommittedPipelineFinalizer> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<RunRecord> FinalizeAsync(
        RunRecord run,
        ContextSnapshot contextSnapshot,
        FindingsSnapshot findingsSnapshot,
        ManifestDocument manifest,
        DecisionTraceDto trace,
        ScopeContext scope,
        IArchLucidUnitOfWork uow,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(contextSnapshot);
        ArgumentNullException.ThrowIfNull(findingsSnapshot);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(uow);

        string integrationMessageId = BuildAuthorityRunCompletedMessageId(run.RunId);
        string publicBaseUrl = NormalizePublicSiteBaseUrl(_publicSiteOptions.CurrentValue.BaseUrl);
        Guid? previousRunId = await TryResolvePreviousCommittedGoldenRunIdAsync(scope, run, ct);
        object[] findingLinks = BuildAuthorityRunCompletedFindingLinks(run.RunId, findingsSnapshot.Findings, publicBaseUrl);
        string manifestHash = RunIntegrationEventManifestHashResolver.ResolvePipelineManifestHashForIntegrationEvent(
            manifest,
            _manifestHashService);
        IntegrationEventCareerPostureFields careerPosture = IntegrationEventCareerHonestyPresenter.Resolve(run);
        object integrationPayload = new
        {
            schemaVersion = 1,
            runId = run.RunId,
            manifestId = manifest.ManifestId,
            manifestHash,
            tenantId = scope.TenantId,
            workspaceId = scope.WorkspaceId,
            projectId = scope.ProjectId,
            previousRunId,
            description = run.Description,
            findings = findingLinks,
            structuralExecutionMode = careerPosture.StructuralExecutionMode,
            workingCareerRehearsalDoor = careerPosture.WorkingCareerRehearsalDoor,
            careerComplete = careerPosture.CareerComplete
        };

        // Promote legacy status so list/export lifecycle resolvers treat the run as Complete
        // (AuthorityRunLifecyclePhaseListResolver requires Committed + GoldenManifestId).
        // Use a narrow SQL/lifecycle write — full UpdateAsync re-compares sealed evidence anchors (TB-310).
        Guid goldenManifestId = run.GoldenManifestId is Guid existingManifest && existingManifest != Guid.Empty
            ? existingManifest
            : manifest.ManifestId;
        DateTime completedUtc = run.CompletedUtc ?? TimeProvider.System.UtcNowDateTime();

        if (uow.SupportsExternalTransaction)
        {
            await _runRepository
                .MarkAuthorityPipelineCommittedAsync(
                    scope,
                    run.RunId,
                    goldenManifestId,
                    completedUtc,
                    ct,
                    uow.Connection,
                    uow.Transaction)
                .ConfigureAwait(false);
        }
        else
        {
            await _runRepository
                .MarkAuthorityPipelineCommittedAsync(scope, run.RunId, goldenManifestId, completedUtc, ct)
                .ConfigureAwait(false);
        }

        if (uow.SupportsExternalTransaction)

            await _retrievalIndexingOutbox.EnqueueAsync(
                run.RunId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                uow.Connection,
                uow.Transaction,
                ct);

        else

            await _retrievalIndexingOutbox.EnqueueAsync(
                run.RunId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                ct);

        IntegrationEventsOptions integrationOptions = _integrationEventsOptions.CurrentValue;
        IDbConnection? eventConnection = uow.SupportsExternalTransaction ? uow.Connection : null;
        IDbTransaction? eventTransaction = uow.SupportsExternalTransaction ? uow.Transaction : null;
        bool enqueueInTransaction =
            integrationOptions.TransactionalOutboxEnabled && eventConnection is not null && eventTransaction is not null;

        if (enqueueInTransaction)
            await PublishCompletionAsync(eventConnection, eventTransaction);

        run.GoldenManifestId = goldenManifestId;
        run.LegacyRunStatus = nameof(ArchitectureRunStatus.Committed);
        run.CompletedUtc = completedUtc;

        AuditEvent completionAudit = new()
        {
            EventType = AuditEventTypes.RunCompleted,
            RunId = run.RunId,
            ManifestId = run.GoldenManifestId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DataJson = JsonSerializer.Serialize(
                new
                {
                    run.GoldenManifestId,
                    run.ArtifactBundleId,
                    run.DecisionTraceId
                },
                AuditJsonSerializationOptions.Instance)
        };

        bool durablePublication = AnalysisRecoveryFenceContext.Current?.Key.Pipeline == "authority";

        if (durablePublication)
            await _auditService.LogAsync(completionAudit, uow, ct);

        ct.ThrowIfCancellationRequested();
        await uow.CommitAsync(ct);

        if (run.GraphSnapshotId is { } graphSnapshotId)
            _graphSnapshotProjectionCache.Invalidate(scope, run.RunId, graphSnapshotId);

        if (uow.SupportsExternalTransaction)
            await _runRepository.EvictCachedRunAsync(scope, run.RunId, CancellationToken.None);

        if (!enqueueInTransaction)
            await PublishCompletionAsync(null, null);

        if (!durablePublication)
            await _auditService.LogAsync(completionAudit, ct);

        if (_logger.IsEnabled(LogLevel.Information))

            _logger.LogInformation(
                "Authority pipeline completed: RunId={RunId}, ManifestId={ManifestId}, ContextSnapshotId={ContextSnapshotId}, FindingsSnapshotId={FindingsSnapshotId}, DecisionTraceId={DecisionTraceId}",
                run.RunId,
                manifest.ManifestId,
                contextSnapshot.SnapshotId,
                findingsSnapshot.FindingsSnapshotId,
                trace is RuleAuditTraceDto ruleAuditTrace ? ruleAuditTrace.RuleAudit.DecisionTraceId : Guid.Empty);


        ArchLucidInstrumentation.AuthorityRunsCompletedTotal.Add(1);

        if (coverageEngineering is not null && findingsSnapshot.ResourceCoverage is not null)
            await coverageEngineering.TryObserveAsync(ProjectScopeKey.From(scope), "authority", run.RunId, completedUtc,
                findingsSnapshot.ResourceCoverage, ct);

        return run;

        Task PublishCompletionAsync(IDbConnection? connection, IDbTransaction? transaction) =>
            OutboxAwareIntegrationEventPublishing.TryPublishOrEnqueueAsync(
                _integrationEventOutbox,
                _integrationEventPublisher,
                integrationOptions,
                _logger,
                IntegrationEventTypes.AuthorityRunCompletedV1,
                integrationPayload,
                integrationMessageId,
                run.RunId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                connection,
                transaction,
                ct);
    }

    private static string BuildAuthorityRunCompletedMessageId(Guid runId)
    {
        return $"{runId:D}:{IntegrationEventTypes.AuthorityRunCompletedV1}";
    }

    private static string NormalizePublicSiteBaseUrl(string? raw)
    {
        const string fallback = "https://archlucid.net";

        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        string trimmed = raw.Trim().TrimEnd('/');

        return trimmed.Length == 0 ? fallback : trimmed;
    }

    private async Task<Guid?> TryResolvePreviousCommittedGoldenRunIdAsync(ScopeContext scope, RunRecord run, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(run);

        IReadOnlyList<RunRecord> recent = await _runRepository.ListByProjectAsync(scope, run.ProjectId, 100, ct);

        int count = recent.Count;

        for (int i = 0; i < count; i++)
        {
            RunRecord candidate = recent[i];

            if (candidate.RunId == run.RunId)
                continue;

            if (candidate.ArchivedUtc is not null)
                continue;

            if (candidate.GoldenManifestId is null)
                continue;

            return candidate.RunId;
        }

        return null;
    }

    private static object[] BuildAuthorityRunCompletedFindingLinks(Guid runId, List<Finding> findings, string publicBaseUrl)
    {
        if (findings.Count == 0)
            return [];

        List<object> rows = [];

        foreach (Finding f in findings)
        {
            if (string.IsNullOrWhiteSpace(f.FindingId))
                continue;

            string id = f.FindingId.Trim();
            string deepLink = $"{publicBaseUrl}/runs/{runId:D}/findings/{Uri.EscapeDataString(id)}";
            rows.Add(new
            {
                findingId = id,
                deepLinkUrl = deepLink,
                severity = f.Severity.ToString()
            });
        }

        return [.. rows];
    }
}
