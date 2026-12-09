using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public sealed class SystemicRootCauseCandidateQueryService(
    IDeploymentConfigurationProvenanceQueryService deploymentProvenanceQueryService,
    IRunRepository runRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    IGraphSnapshotRepository graphSnapshotRepository,
    IAzureInventorySnapshotRepository inventorySnapshotRepository,
    ISecurityEvidencePathRepository securityEvidencePathRepository,
    ISecurityEvidenceCutPointRepository securityEvidenceCutPointRepository,
    IScopeContextProvider scopeContextProvider) : ISystemicRootCauseCandidateQueryService
{
    private readonly IDeploymentConfigurationProvenanceQueryService _deploymentProvenanceQueryService =
        deploymentProvenanceQueryService
        ?? throw new ArgumentNullException(nameof(deploymentProvenanceQueryService));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IFindingsSnapshotRepository _findingsSnapshotRepository =
        findingsSnapshotRepository ?? throw new ArgumentNullException(nameof(findingsSnapshotRepository));

    private readonly IGraphSnapshotRepository _graphSnapshotRepository =
        graphSnapshotRepository ?? throw new ArgumentNullException(nameof(graphSnapshotRepository));

    private readonly IAzureInventorySnapshotRepository _inventorySnapshotRepository =
        inventorySnapshotRepository ?? throw new ArgumentNullException(nameof(inventorySnapshotRepository));

    private readonly ISecurityEvidencePathRepository _securityEvidencePathRepository =
        securityEvidencePathRepository ?? throw new ArgumentNullException(nameof(securityEvidencePathRepository));

    private readonly ISecurityEvidenceCutPointRepository _securityEvidenceCutPointRepository =
        securityEvidenceCutPointRepository ?? throw new ArgumentNullException(nameof(securityEvidenceCutPointRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    public async Task<SystemicRootCauseCandidateResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        DeploymentConfigurationProvenanceResponse? provenance =
            await _deploymentProvenanceQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (provenance is null || provenance.Graphs.Count == 0)
        {
            return null;
        }

        IReadOnlyList<SystemicRootCauseCandidate> candidates =
            DeploymentProvenanceSystemicRootCauseAnalyzer.IdentifyCandidates(provenance.Graphs);

        if (candidates.Count == 0)
        {
            return null;
        }

        if (!Guid.TryParse(runId, out Guid runGuid) || runGuid == Guid.Empty)
        {
            return BuildResponse(provenance, candidates);
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunRecord? run = await _runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

        if (run is null)
        {
            return BuildResponse(provenance, candidates);
        }

        GraphSnapshot? graphSnapshot = await TryLoadGraphSnapshotAsync(scope, run, cancellationToken).ConfigureAwait(false);
        FindingsSnapshot? findingsSnapshot = await TryLoadFindingsSnapshotAsync(scope, run, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<AzureInventoryResourceRecord> inventoryResources = [];
        IReadOnlyList<SecurityEvidencePathWithHops> attackPaths = [];
        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints = [];

        if (provenance.AdvisoryTerraformInventorySnapshotId is Guid inventorySnapshotId
            && inventorySnapshotId != Guid.Empty)
        {
            (inventoryResources, attackPaths, cutPoints) = await LoadInventoryAttackPathContextAsync(
                    scope,
                    inventorySnapshotId,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        SystemicRootCauseFindingCorrelator.CorrelationContext correlationContext = new()
        {
            GraphSnapshot = graphSnapshot,
            Findings = findingsSnapshot?.Findings ?? [],
            InventoryResources = inventoryResources,
            AttackPaths = attackPaths,
        };

        List<SystemicRootCauseCandidate> mutableCandidates = candidates.Select(CloneCandidate).ToList();
        SystemicRootCauseFindingCorrelator.ApplyCorrelations(
            mutableCandidates,
            provenance.Graphs,
            correlationContext);

        SystemicRootCauseCausalVerifier.VerificationContext verificationContext = new()
        {
            GraphSnapshot = graphSnapshot,
            Findings = findingsSnapshot?.Findings ?? [],
            CutPoints = cutPoints,
        };

        SystemicRootCauseCausalVerifier.ApplyVerification(
            mutableCandidates,
            provenance.Graphs,
            verificationContext);

        return new SystemicRootCauseCandidateResponse
        {
            ContextSnapshotId = provenance.ContextSnapshotId,
            AdvisoryTerraformInventorySnapshotId = provenance.AdvisoryTerraformInventorySnapshotId,
            FindingsSnapshotId = run.FindingsSnapshotId,
            GraphSnapshotId = run.GraphSnapshotId,
            Candidates = mutableCandidates,
        };
    }

    private static SystemicRootCauseCandidateResponse BuildResponse(
        DeploymentConfigurationProvenanceResponse provenance,
        IReadOnlyList<SystemicRootCauseCandidate> candidates) =>
        new()
        {
            ContextSnapshotId = provenance.ContextSnapshotId,
            AdvisoryTerraformInventorySnapshotId = provenance.AdvisoryTerraformInventorySnapshotId,
            Candidates = candidates.ToList(),
        };

    private async Task<GraphSnapshot?> TryLoadGraphSnapshotAsync(
        ScopeContext scope,
        RunRecord run,
        CancellationToken cancellationToken)
    {
        if (run.GraphSnapshotId is not Guid graphSnapshotId || graphSnapshotId == Guid.Empty)
        {
            return null;
        }

        return await _graphSnapshotRepository.GetByIdAsync(scope, graphSnapshotId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<FindingsSnapshot?> TryLoadFindingsSnapshotAsync(
        ScopeContext scope,
        RunRecord run,
        CancellationToken cancellationToken)
    {
        if (run.FindingsSnapshotId is not Guid findingsSnapshotId || findingsSnapshotId == Guid.Empty)
        {
            return null;
        }

        return await _findingsSnapshotRepository
            .GetByIdAsync(scope, findingsSnapshotId, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<(
            IReadOnlyList<AzureInventoryResourceRecord> Resources,
            IReadOnlyList<SecurityEvidencePathWithHops> Paths,
            IReadOnlyList<SecurityEvidenceCutPointRecord> CutPoints)>
        LoadInventoryAttackPathContextAsync(
            ScopeContext scope,
            Guid inventorySnapshotId,
            CancellationToken cancellationToken)
    {
        AzureInventorySnapshotDetailReadModel? inventoryDetail = await _inventorySnapshotRepository
            .TryGetSnapshotDetailAsync(scope, inventorySnapshotId, cancellationToken)
            .ConfigureAwait(false);

        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        ProjectSnapshotScopeKey pathScope = ProjectSnapshotScopeKey.Create(projectScope, inventorySnapshotId);
        IReadOnlyList<SecurityEvidencePathWithHops> paths = await _securityEvidencePathRepository
            .ListWithHopsBySnapshotAsync(pathScope, cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints = await _securityEvidenceCutPointRepository
            .ListBySnapshotAsync(pathScope, cancellationToken)
            .ConfigureAwait(false);

        if (inventoryDetail is null || inventoryDetail.Resources.Count == 0)
        {
            return ([], paths, cutPoints);
        }

        return (inventoryDetail.Resources, paths, cutPoints);
    }

    private static SystemicRootCauseCandidate CloneCandidate(SystemicRootCauseCandidate candidate) =>
        new()
        {
            CandidateId = candidate.CandidateId,
            AttributionStatus = candidate.AttributionStatus,
            SharedCauseKind = candidate.SharedCauseKind,
            SourceDeclarationId = candidate.SourceDeclarationId,
            SharedModuleNodeId = candidate.SharedModuleNodeId,
            SharedModuleReferenceId = candidate.SharedModuleReferenceId,
            AffectedTerraformResourceNodeIds = candidate.AffectedTerraformResourceNodeIds.ToList(),
            AffectedObservedRuntimeNodeIds = candidate.AffectedObservedRuntimeNodeIds.ToList(),
            EvidenceEdgeIds = candidate.EvidenceEdgeIds.ToList(),
            AttributionGaps = candidate.AttributionGaps.ToList(),
            CorrelatedFindingIds = candidate.CorrelatedFindingIds.ToList(),
            CorrelatedAttackPathIds = candidate.CorrelatedAttackPathIds.ToList(),
            CorrelatedCutPointIds = candidate.CorrelatedCutPointIds.ToList(),
            CausalVerificationMarkers = candidate.CausalVerificationMarkers.ToList(),
        };
}