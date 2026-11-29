using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>
/// Shared on-demand product projection. Callers must already be authorized to read each named run or snapshot.
/// This service adds exact scope and source checks, not a public access grant or a new collection path.
/// </summary>
public sealed class OperationalDependencyGraphQuery(
    IRunRepository runs, IGraphSnapshotRepository graphs, IAzureInventorySnapshotRepository inventory)
{
    public Task<OperationalDependencyGraph?> ReadForArchitectureRunAsync(
        ScopeContext scope, Guid runId, CancellationToken cancellationToken = default) =>
        ReadArchitectureAsync(CaptureScope(scope), runId, expectedGraphId: null, cancellationToken);

    public Task<OperationalDependencyGraph?> ReadForArchitectureRunAsync(
        ScopeContext scope, OperationalArchitectureEvidencePin expected, CancellationToken cancellationToken = default) =>
        expected.GraphSnapshotId == Guid.Empty ? Task.FromResult<OperationalDependencyGraph?>(null)
            : ReadArchitectureAsync(CaptureScope(scope), expected.RunId, expected.GraphSnapshotId, cancellationToken);

    public Task<OperationalDependencyGraph?> ReadForSecureNowInventoryAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken cancellationToken = default, string? publicAccessTarget = null,
        bool includeDnsLinkCatalog = false, string? dnsLinkId = null) =>
        ReadInventoryAsync(CaptureScope(scope), snapshotId, cancellationToken, publicAccessTarget, includeDnsLinkCatalog, dnsLinkId);

    /// <summary>
    /// Adds explicitly selected, independently authorized architecture declarations to captured inventory.
    /// Sources remain separate and are not claimed to be contemporaneous, complete, or equivalent in authority.
    /// </summary>
    public async Task<OperationalDependencyGraph?> ReadForSecureNowInventoryAsync(
        ScopeContext scope, Guid snapshotId, OperationalArchitectureEvidencePin declarations,
        CancellationToken cancellationToken = default, string? publicAccessTarget = null,
        bool includeDnsLinkCatalog = false, string? dnsLinkId = null)
    {
        OperationalDependencyScope requested = CaptureScope(scope);
        cancellationToken.ThrowIfCancellationRequested();
        if (!requested.IsComplete || snapshotId == Guid.Empty || declarations.GraphSnapshotId == Guid.Empty)
            return null;

        OperationalDependencyGraph? architecture = await ReadArchitectureAsync(
            requested, declarations.RunId, declarations.GraphSnapshotId, cancellationToken);
        if (architecture is null)
            return null;

        OperationalDependencyGraph? captured = await ReadInventoryAsync(requested, snapshotId, cancellationToken, publicAccessTarget, includeDnsLinkCatalog, dnsLinkId);
        cancellationToken.ThrowIfCancellationRequested();
        return captured is null ? null : OperationalDependencyProjection.AttachArchitectureDeclarations(captured, architecture);
    }

    private async Task<OperationalDependencyGraph?> ReadArchitectureAsync(
        OperationalDependencyScope scope, Guid runId, Guid? expectedGraphId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!scope.IsComplete || runId == Guid.Empty)
            return null;

        RunRecord? run = await runs.GetByIdAsync(scope.ToScopeContext(), runId, cancellationToken);
        if (run is null || run.RunId != runId || run.ArchivedUtc is not null
            || new OperationalDependencyScope(run.TenantId, run.WorkspaceId, run.ScopeProjectId) != scope
            || run.GraphSnapshotId is not Guid graphId || graphId == Guid.Empty
            || (expectedGraphId is not null && graphId != expectedGraphId)
            || run.ContextSnapshotId is not Guid contextId || contextId == Guid.Empty)
        {
            return null;
        }

        GraphSnapshot? graph = await graphs.GetByIdAsync(scope.ToScopeContext(), graphId, cancellationToken);
        return graph is { SchemaVersion: 1 } && graph.GraphSnapshotId == graphId
            && graph.RunId == runId && graph.ContextSnapshotId == contextId
            ? OperationalDependencyProjection.FromArchitecture(scope, graph, cancellationToken) : null;
    }

    private async Task<OperationalDependencyGraph?> ReadInventoryAsync(
        OperationalDependencyScope scope, Guid snapshotId, CancellationToken cancellationToken, string? publicAccessTarget, bool includeDnsLinkCatalog, string? dnsLinkId)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!scope.IsComplete || snapshotId == Guid.Empty)
            return null;

        AzureInventorySnapshotDetailReadModel? snapshot = await inventory.TryGetCanonicalSnapshotDetailAsync(
            scope.ToScopeContext(), snapshotId, cancellationToken);
        if (snapshot?.Header is not { } header || header.SnapshotId != snapshotId
            || new OperationalDependencyScope(header.TenantId, header.WorkspaceId, header.ProjectId) != scope)
        {
            return null;
        }

        return OperationalDependencyProjection.FromInventory(scope, snapshot, cancellationToken, publicAccessTarget, includeDnsLinkCatalog, dnsLinkId);
    }

    private static OperationalDependencyScope CaptureScope(ScopeContext scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
    }
}
