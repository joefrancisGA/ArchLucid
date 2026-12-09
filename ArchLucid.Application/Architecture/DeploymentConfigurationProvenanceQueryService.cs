using ArchLucid.ContextIngestion.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Contracts.Scoping;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public sealed class DeploymentConfigurationProvenanceQueryService(
    IRunRepository runRepository,
    IContextSnapshotRepository contextSnapshotRepository,
    IScopeContextProvider scopeContextProvider) : IDeploymentConfigurationProvenanceQueryService
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IContextSnapshotRepository _contextSnapshotRepository =
        contextSnapshotRepository ?? throw new ArgumentNullException(nameof(contextSnapshotRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    public async Task<DeploymentConfigurationProvenanceResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(runId, out Guid runGuid) || runGuid == Guid.Empty)
        {
            return null;
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunRecord? run = await _runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

        if (run is null || run.ContextSnapshotId is not Guid contextSnapshotId || contextSnapshotId == Guid.Empty)
        {
            return null;
        }

        ReadScopeTriple readScope = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        ContextSnapshot? snapshot = await _contextSnapshotRepository
            .GetByIdAsync(readScope, contextSnapshotId, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            return null;
        }

        IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs =
            DeploymentProvenanceGraphSnapshotCodec.ReadFromSnapshot(snapshot);

        if (graphs.Count == 0)
        {
            return null;
        }

        Guid? advisorySnapshotId = null;

        if (snapshot.SourceHashes.TryGetValue(
                ContextScopeMetadataKeys.AdvisoryTerraformInventorySnapshotId,
                out string? advisorySnapshotIdText)
            && Guid.TryParse(advisorySnapshotIdText, out Guid parsedAdvisorySnapshotId)
            && parsedAdvisorySnapshotId != Guid.Empty)
        {
            advisorySnapshotId = parsedAdvisorySnapshotId;
        }

        return new DeploymentConfigurationProvenanceResponse
        {
            ContextSnapshotId = snapshot.SnapshotId,
            AdvisoryTerraformInventorySnapshotId = advisorySnapshotId,
            Graphs = graphs.ToList(),
        };
    }
}