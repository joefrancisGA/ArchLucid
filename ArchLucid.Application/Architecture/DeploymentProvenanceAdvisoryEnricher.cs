using ArchLucid.ContextIngestion.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Context;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public sealed class DeploymentProvenanceAdvisoryEnricher(
    IArchitectureInventoryBindingRepository bindingRepository,
    IAdvisoryTerraformRepresentationRepository advisoryTerraformRepository,
    IAzureInventorySnapshotRepository inventorySnapshotRepository) : IDeploymentProvenanceAdvisoryEnricher
{
    private readonly IArchitectureInventoryBindingRepository _bindingRepository =
        bindingRepository ?? throw new ArgumentNullException(nameof(bindingRepository));

    private readonly IAdvisoryTerraformRepresentationRepository _advisoryTerraformRepository =
        advisoryTerraformRepository ?? throw new ArgumentNullException(nameof(advisoryTerraformRepository));

    private readonly IAzureInventorySnapshotRepository _inventorySnapshotRepository =
        inventorySnapshotRepository ?? throw new ArgumentNullException(nameof(inventorySnapshotRepository));

    public async Task EnrichAsync(
        ContextSnapshot snapshot,
        ContextIngestionRequest request,
        RunRecord run,
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(scope);

        IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs =
            DeploymentProvenanceGraphSnapshotCodec.ReadFromSnapshot(snapshot);

        if (graphs.Count == 0)
        {
            return;
        }

        Guid? inventorySnapshotId = await ResolveInventorySnapshotIdAsync(
                request,
                run,
                scope,
                cancellationToken)
            .ConfigureAwait(false);

        if (!inventorySnapshotId.HasValue || inventorySnapshotId.Value == Guid.Empty)
        {
            return;
        }

        IReadOnlyList<AdvisoryTerraformResourceMappingRecord> mappings =
            await _advisoryTerraformRepository
                .ListMappingsBySnapshotIdAsync(scope, inventorySnapshotId.Value, cancellationToken)
                .ConfigureAwait(false);

        AzureInventorySnapshotDetailReadModel? inventoryDetail = await _inventorySnapshotRepository
            .TryGetSnapshotDetailAsync(scope, inventorySnapshotId.Value, cancellationToken)
            .ConfigureAwait(false);

        List<DeploymentConfigurationProvenanceGraph> enrichedGraphs = [];

        foreach (DeploymentConfigurationProvenanceGraph graph in graphs)
        {
            DeploymentConfigurationProvenanceGraph enriched =
                DeploymentConfigurationProvenanceAdvisoryJoiner.ApplyAdvisoryMappings(graph, mappings);
            enriched = DeploymentConfigurationProvenanceInventoryJoiner.ApplyInventoryResources(enriched, inventoryDetail);
            enriched = DeploymentConfigurationProvenanceFourRealityAnnotator.Apply(enriched, inventoryDetail);
            enrichedGraphs.Add(enriched);
        }

        snapshot.SourceHashes[ContextScopeMetadataKeys.DeploymentProvenanceGraphs] =
            DeploymentProvenanceGraphSnapshotCodec.Serialize(enrichedGraphs);
        snapshot.SourceHashes[ContextScopeMetadataKeys.AdvisoryTerraformInventorySnapshotId] =
            inventorySnapshotId.Value.ToString("D");
    }

    private async Task<Guid?> ResolveInventorySnapshotIdAsync(
        ContextIngestionRequest request,
        RunRecord run,
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        if (request.AdvisoryTerraformInventorySnapshotId is Guid explicitSnapshot
            && explicitSnapshot != Guid.Empty)
        {
            return explicitSnapshot;
        }

        if (!run.ArchitectureId.HasValue || run.ArchitectureId.Value == Guid.Empty)
        {
            return null;
        }

        ArchitectureInventoryBindingRecord? binding = await _bindingRepository
            .TryGetByArchitectureIdAsync(scope, run.ArchitectureId.Value, cancellationToken)
            .ConfigureAwait(false);

        if (binding is null || binding.SnapshotId == Guid.Empty)
        {
            return null;
        }

        return binding.SnapshotId;
    }
}