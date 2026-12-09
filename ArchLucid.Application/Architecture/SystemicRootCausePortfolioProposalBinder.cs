using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

public static class SystemicRootCausePortfolioProposalBinder
{
    public const string ArchitectureFindingSourceSystem = "architecture.run.finding";

    public const string EvidenceKindArchitectureFinding = "architectureFinding";

    public const string EvidenceKindSystemicCandidate = "systemicRootCauseCandidate";

    public const string EvidenceKindFinding = "finding";

    public const string EvidenceKindPath = "path";

    public const string EvidenceKindCutPoint = "cutPoint";

    public static SystemicRootCausePortfolioProposalBinding Bind(
        SystemicRootCauseCandidateResponse candidates,
        ProjectScopeKey? projectScope,
        IReadOnlyDictionary<string, Guid> architectureFindingToOperationalId)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(architectureFindingToOperationalId);

        SystemicRootCausePortfolioProposalBinding binding = new()
        {
            InventorySnapshotId = candidates.AdvisoryTerraformInventorySnapshotId,
        };

        List<string> globalGaps = [];

        foreach (SystemicRootCauseCandidate candidate in candidates.Candidates.OrderBy(static c => c.CandidateId, StringComparer.Ordinal))
        {
            List<Guid> operationalFindingIds = ResolveOperationalFindingIds(
                candidate.CorrelatedFindingIds,
                architectureFindingToOperationalId,
                globalGaps);

            List<PortfolioProposalEvidenceRef> causeEvidence = BuildEvidence(candidate, operationalFindingIds);

            binding.Causes.Add(new SystemicRootCausePortfolioCauseDraft
            {
                ProposalKey = BuildProposalKey($"cause:{candidate.CandidateId}"),
                SystemicCandidateId = candidate.CandidateId,
                AttributionStatus = candidate.AttributionStatus,
                OperationalFindingIds = operationalFindingIds.Select(static id => id.ToString("D")).ToList(),
                ArchitectureFindingIds = candidate.CorrelatedFindingIds.ToList(),
                Evidence = causeEvidence,
            });

            binding.Actions.Add(BuildSharedModuleAction(candidate, operationalFindingIds, causeEvidence));
            binding.Actions.AddRange(BuildResourceActions(candidate, operationalFindingIds, architectureFindingToOperationalId));
        }

        if (projectScope is null)
        {
            globalGaps.Add("project_scope_unavailable");
        }

        if (candidates.AdvisoryTerraformInventorySnapshotId is not Guid snapshotId || snapshotId == Guid.Empty)
        {
            globalGaps.Add("inventory_snapshot_unpinned");
        }

        binding.BindingGaps = globalGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        return binding;
    }

    public static async Task<IReadOnlyDictionary<string, Guid>> ResolveArchitectureFindingOperationalMapAsync(
        ProjectScopeKey scope,
        IReadOnlyList<string> architectureFindingIds,
        IOperationalSecurityFindingRepository findingRepository,
        CancellationToken cancellationToken)
    {
        Dictionary<string, Guid> map = new(StringComparer.Ordinal);

        foreach (string findingId in architectureFindingIds.Distinct(StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(findingId))
            {
                continue;
            }

            if (Guid.TryParse(findingId, out Guid asGuid))
            {
                OperationalSecurityFindingRecord? byId =
                    await findingRepository.TryGetByIdInScopeAsync(scope, asGuid, cancellationToken).ConfigureAwait(false);

                if (byId is not null)
                {
                    map[findingId] = byId.FindingId;
                }

                continue;
            }

            OperationalSecurityFindingRecord? byKey = await findingRepository.TryGetByNaturalKeyInScopeAsync(
                    scope,
                    CloudProvider.Azure,
                    ArchitectureFindingSourceSystem,
                    findingId,
                    cancellationToken)
                .ConfigureAwait(false);

            if (byKey is not null)
            {
                map[findingId] = byKey.FindingId;
            }
        }

        return map;
    }

    private static SystemicRootCausePortfolioActionDraft BuildSharedModuleAction(
        SystemicRootCauseCandidate candidate,
        IReadOnlyList<Guid> operationalFindingIds,
        IReadOnlyList<PortfolioProposalEvidenceRef> causeEvidence)
    {
        List<string> gaps = [];

        if (operationalFindingIds.Count == 0)
        {
            gaps.Add("operational_finding_binding_absent");
        }

        if (!string.Equals(
                candidate.AttributionStatus,
                SystemicRootCauseAttributionStatus.Confirmed,
                StringComparison.Ordinal))
        {
            gaps.Add("human_approval_required_for_shared_module");
        }

        if (candidate.CorrelatedCutPointIds.Count == 0 && candidate.CorrelatedAttackPathIds.Count > 0)
        {
            gaps.Add("cut_point_pattern_unbound");
        }

        return new SystemicRootCausePortfolioActionDraft
        {
            ProposalKey = BuildProposalKey($"action:shared-module:{candidate.CandidateId}"),
            ActionKind = RemediationCausalLayerKind.SharedModule,
            LinkedLayerOptionId = $"shared-module:{candidate.CandidateId}",
            OperationalFindingIds = operationalFindingIds.Select(static id => id.ToString("D")).ToList(),
            Evidence = causeEvidence.ToList(),
            BindingGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
        };
    }

    private static IEnumerable<SystemicRootCausePortfolioActionDraft> BuildResourceActions(
        SystemicRootCauseCandidate candidate,
        IReadOnlyList<Guid> operationalFindingIds,
        IReadOnlyDictionary<string, Guid> architectureFindingToOperationalId)
    {
        foreach (string architectureFindingId in candidate.CorrelatedFindingIds.Order(StringComparer.Ordinal))
        {
            List<string> gaps = ["pattern_version_not_resolved"];
            string? targetResource = null;

            if (architectureFindingToOperationalId.TryGetValue(architectureFindingId, out Guid operationalId))
            {
                targetResource = operationalId.ToString("D");
            }
            else
            {
                gaps.Add("operational_finding_binding_absent");
            }

            yield return new SystemicRootCausePortfolioActionDraft
            {
                ProposalKey = BuildProposalKey($"action:resource:{candidate.CandidateId}:{architectureFindingId}"),
                ActionKind = RemediationCausalLayerKind.Resource,
                LinkedLayerOptionId = $"resource:{candidate.CandidateId}:{architectureFindingId}",
                TargetCloudResourceId = targetResource,
                OperationalFindingIds = operationalIdKnown(architectureFindingId, operationalFindingIds, architectureFindingToOperationalId),
                Evidence =
                [
                    Ref(EvidenceKindArchitectureFinding, architectureFindingId),
                    Ref(EvidenceKindSystemicCandidate, candidate.CandidateId),
                ],
                BindingGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            };
        }
    }

    private static List<string> operationalIdKnown(
        string architectureFindingId,
        IReadOnlyList<Guid> operationalFindingIds,
        IReadOnlyDictionary<string, Guid> map)
    {
        if (map.TryGetValue(architectureFindingId, out Guid id))
        {
            return [id.ToString("D")];
        }

        return [];
    }

    private static List<Guid> ResolveOperationalFindingIds(
        IReadOnlyList<string> architectureFindingIds,
        IReadOnlyDictionary<string, Guid> map,
        IList<string> globalGaps)
    {
        List<Guid> operationalIds = [];

        foreach (string findingId in architectureFindingIds)
        {
            if (map.TryGetValue(findingId, out Guid operationalId))
            {
                operationalIds.Add(operationalId);
            }
            else
            {
                globalGaps.Add("operational_finding_binding_absent");
            }
        }

        return operationalIds.Distinct().Order().ToList();
    }

    private static List<PortfolioProposalEvidenceRef> BuildEvidence(
        SystemicRootCauseCandidate candidate,
        IReadOnlyList<Guid> operationalFindingIds)
    {
        List<PortfolioProposalEvidenceRef> evidence =
        [
            Ref(EvidenceKindSystemicCandidate, candidate.CandidateId),
        ];

        foreach (Guid findingId in operationalFindingIds)
        {
            evidence.Add(Ref(EvidenceKindFinding, findingId.ToString("D")));
        }

        foreach (string findingId in candidate.CorrelatedFindingIds)
        {
            evidence.Add(Ref(EvidenceKindArchitectureFinding, findingId));
        }

        foreach (string pathId in candidate.CorrelatedAttackPathIds)
        {
            evidence.Add(Ref(EvidenceKindPath, pathId));
        }

        foreach (string cutPointId in candidate.CorrelatedCutPointIds)
        {
            evidence.Add(Ref(EvidenceKindCutPoint, cutPointId));
        }

        return evidence
            .GroupBy(static row => (row.Kind, row.RecordId), StringTupleComparer.Ordinal)
            .Select(static group => group.First())
            .OrderBy(static row => row.Kind, StringComparer.Ordinal)
            .ThenBy(static row => row.RecordId, StringComparer.Ordinal)
            .ToList();
    }

    private static PortfolioProposalEvidenceRef Ref(string kind, string recordId) =>
        new() { Kind = kind, RecordId = recordId };

    private static string BuildProposalKey(string seed)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"archlucid/fnd-143/proposal-key|{seed}"));

        return Convert.ToHexStringLower(hash);
    }

    private sealed class StringTupleComparer : IEqualityComparer<(string Kind, string RecordId)>
    {
        public static StringTupleComparer Ordinal { get; } = new();

        public bool Equals((string Kind, string RecordId) x, (string Kind, string RecordId) y) =>
            string.Equals(x.Kind, y.Kind, StringComparison.Ordinal)
            && string.Equals(x.RecordId, y.RecordId, StringComparison.Ordinal);

        public int GetHashCode((string Kind, string RecordId) obj) =>
            HashCode.Combine(StringComparer.Ordinal.GetHashCode(obj.Kind), StringComparer.Ordinal.GetHashCode(obj.RecordId));
    }
}