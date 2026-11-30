using System.Data;

using ArchLucid.Application.Integration;
using ArchLucid.Application.Operator;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Orchestration.Pipeline;

/// <summary>Publishes batched high-severity findings integration events when a snapshot is sealed.</summary>
internal static class FindingsIntegrationEventPublishing
{
    internal static async Task TryPublishHighSeverityCapturedAsync(
        IIntegrationEventOutboxRepository integrationEventOutbox,
        IIntegrationEventPublisher integrationEventPublisher,
        IOptionsMonitor<IntegrationEventsOptions> integrationEventsOptions,
        ILogger logger,
        FindingsSnapshot findingsSnapshot,
        ScopeContext scope,
        IAuthorityQueryService authorityQueryService,
        IManifestHashService manifestHashService,
        string publicBaseUrl,
        Guid? architectureId,
        Guid? goldenManifestId,
        IDbConnection? connection,
        IDbTransaction? transaction,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(integrationEventOutbox);
        ArgumentNullException.ThrowIfNull(integrationEventPublisher);
        ArgumentNullException.ThrowIfNull(integrationEventsOptions);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(findingsSnapshot);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(authorityQueryService);
        ArgumentNullException.ThrowIfNull(manifestHashService);

        string normalizedBaseUrl = NormalizePublicSiteBaseUrl(publicBaseUrl);
        object[] findingRows = BuildFindingRows(
            findingsSnapshot.RunId, findingsSnapshot.Findings, normalizedBaseUrl, architectureId);

        if (findingRows.Length == 0)
            return;

        // Findings seal before decisioning assigns the first golden manifest.
        // Keep strict hash verification for a manifest already linked on the run header.
        string? manifestHash = goldenManifestId is { } id && id != Guid.Empty
            ? await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashAsync(
                findingsSnapshot.RunId,
                scope,
                authorityQueryService,
                manifestHashService,
                cancellationToken)
            : null;

        object payload = new
        {
            schemaVersion = 1,
            tenantId = scope.TenantId,
            workspaceId = scope.WorkspaceId,
            projectId = scope.ProjectId,
            runId = findingsSnapshot.RunId,
            findingsSnapshotId = findingsSnapshot.FindingsSnapshotId,
            highSeverityCount = findingRows.Length,
            manifestHash,
            findings = findingRows,
        };

        string messageId =
            $"{findingsSnapshot.RunId:D}:{findingsSnapshot.FindingsSnapshotId:D}:{IntegrationEventTypes.FindingsHighSeverityCapturedV1}";

        await OutboxAwareIntegrationEventPublishing.TryPublishOrEnqueueAsync(
            integrationEventOutbox,
            integrationEventPublisher,
            integrationEventsOptions.CurrentValue,
            logger,
            IntegrationEventTypes.FindingsHighSeverityCapturedV1,
            payload,
            messageId,
            findingsSnapshot.RunId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            connection,
            transaction,
            cancellationToken);
    }

    private static bool IsHighSeverity(FindingSeverity severity) =>
        severity >= FindingSeverity.Error;

    private static object[] BuildFindingRows(
        Guid runId,
        IReadOnlyList<Finding> findings,
        string publicBaseUrl,
        Guid? architectureId)
    {
        List<object> rows = [];
        string runHex = runId.ToString("D");

        foreach (Finding finding in findings)
        {
            if (!IsHighSeverity(finding.Severity) || string.IsNullOrWhiteSpace(finding.FindingId))
                continue;

            string findingId = finding.FindingId.Trim();
            string relativePath = WorkingOperatorReviewLinks.BuildFindingInspectRelativePath(runHex, findingId, architectureId);
            string deepLinkUrl = $"{publicBaseUrl}{relativePath}";

            rows.Add(new
            {
                findingId,
                title = finding.Title,
                severity = finding.Severity.ToString(),
                category = finding.Category,
                deepLinkUrl,
            });
        }

        return [.. rows];
    }

    private static string NormalizePublicSiteBaseUrl(string? raw)
    {
        const string fallback = "https://archlucid.net";

        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        string trimmed = raw.Trim().TrimEnd('/');

        return trimmed.Length == 0 ? fallback : trimmed;
    }
}
