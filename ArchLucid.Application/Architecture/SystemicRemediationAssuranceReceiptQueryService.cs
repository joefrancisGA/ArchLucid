using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRemediationAssuranceReceiptQueryService
{
    Task<SystemicRemediationAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        CancellationToken cancellationToken = default);
}

public sealed class SystemicRemediationAssuranceReceiptQueryService(
    ISystemicRootCauseCandidateQueryService candidateQueryService,
    ISystemicRootCauseRemediationAdvisoryService advisoryService,
    IRunRepository runRepository,
    IScopeContextProvider scopeContextProvider,
    IProjectScopedRemediationInstanceRepository remediationInstanceRepository,
    ISecurityEvidencePathRepository securityEvidencePathRepository) : ISystemicRemediationAssuranceReceiptQueryService
{
    private static readonly HashSet<string> AllowedProducts = new(StringComparer.Ordinal)
    {
        "ArchLucid",
        "SecureNow",
    };

    public async Task<SystemicRemediationAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedProducts.Contains(product))
        {
            return null;
        }

        SystemicRootCauseCandidateResponse? candidates =
            await candidateQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (candidates is null || candidates.Candidates.Count == 0)
        {
            return null;
        }

        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await advisoryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (advisory is null)
        {
            return null;
        }

        Dictionary<string, DurableRemediationInstanceMilestone> remediationMilestonesByInstanceKey = [];

        if (Guid.TryParse(runId, out Guid runGuid) && runGuid != Guid.Empty)
        {
            ScopeContext scope = scopeContextProvider.GetCurrentScope();
            RunRecord? run = await runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

            if (run is not null)
            {
                ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
                remediationMilestonesByInstanceKey = await LoadRemediationMilestonesAsync(
                        candidates,
                        advisory,
                        projectScope,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        IReadOnlyList<SecurityEvidencePathWithHops> attackPathsWithHops = [];

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal)
            && advisory.PortfolioProposalBinding?.InventorySnapshotId is Guid inventorySnapshotId
            && inventorySnapshotId != Guid.Empty
            && Guid.TryParse(runId, out Guid runGuidForPaths)
            && runGuidForPaths != Guid.Empty)
        {
            ScopeContext pathScope = scopeContextProvider.GetCurrentScope();
            ProjectScopeKey projectScope = ProjectScopeKey.Create(pathScope.TenantId, pathScope.WorkspaceId, pathScope.ProjectId);
            ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(projectScope, inventorySnapshotId);
            attackPathsWithHops = await securityEvidencePathRepository
                .ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                .ConfigureAwait(false);
        }

        SystemicRemediationAssuranceReceiptResponse receipt = string.Equals(product, "SecureNow", StringComparison.Ordinal)
            ? SystemicRemediationAssuranceSecureNowReceiptBuilder.Build(
                runId,
                candidates,
                advisory,
                remediationMilestonesByInstanceKey,
                attackPathsWithHops)
            : SystemicRemediationAssuranceReceiptBuilder.Build(
                runId,
                candidates,
                advisory,
                remediationMilestonesByInstanceKey);

        receipt.Product = product;

        return receipt;
    }

    private async Task<Dictionary<string, DurableRemediationInstanceMilestone>> LoadRemediationMilestonesAsync(
        SystemicRootCauseCandidateResponse candidates,
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        ProjectScopeKey projectScope,
        CancellationToken cancellationToken)
    {
        Dictionary<string, DurableRemediationInstanceMilestone> results = new(StringComparer.Ordinal);

        if (advisory.PortfolioProposalBinding is null)
        {
            return results;
        }

        HashSet<Guid> operationalFindingIds = advisory.PortfolioProposalBinding.Causes
            .SelectMany(static cause => cause.OperationalFindingIds)
            .Concat(advisory.PortfolioProposalBinding.Actions.SelectMany(static action => action.OperationalFindingIds))
            .Select(static id => Guid.TryParse(id, out Guid parsed) ? parsed : Guid.Empty)
            .Where(static id => id != Guid.Empty)
            .ToHashSet();

        foreach (Guid findingId in operationalFindingIds)
        {
            IReadOnlyList<RemediationInstanceRecord> instances =
                await remediationInstanceRepository.ListByFindingIdInScopeAsync(projectScope, findingId, cancellationToken)
                    .ConfigureAwait(false);

            RemediationInstanceRecord? instance = instances.OrderByDescending(static row => row.UpdatedUtc).FirstOrDefault();

            if (instance is null)
            {
                continue;
            }

            DurableRemediationInstanceMilestone? milestone =
                RemediationInstanceDurableMilestoneReader.TryRead(instance, deploymentProof: null);

            if (milestone is null)
            {
                continue;
            }

            string? instanceKey = ResolveInstanceKey(candidates, findingId);

            if (instanceKey is null)
            {
                continue;
            }

            results[instanceKey] = milestone;
        }

        return results;
    }

    private static string? ResolveInstanceKey(SystemicRootCauseCandidateResponse candidates, Guid operationalFindingId)
    {
        string findingText = operationalFindingId.ToString("D");

        foreach (SystemicRootCauseCandidate candidate in candidates.Candidates)
        {
            if (!candidate.CorrelatedFindingIds.Contains(findingText, StringComparer.Ordinal)
                && !candidate.CorrelatedFindingIds.Contains(operationalFindingId.ToString("N"), StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            string? nodeKey = candidate.AffectedTerraformResourceNodeIds
                .Concat(candidate.AffectedObservedRuntimeNodeIds)
                .FirstOrDefault(static id => !string.IsNullOrWhiteSpace(id));

            if (nodeKey is not null)
            {
                return nodeKey.ToLowerInvariant();
            }
        }

        return null;
    }
}