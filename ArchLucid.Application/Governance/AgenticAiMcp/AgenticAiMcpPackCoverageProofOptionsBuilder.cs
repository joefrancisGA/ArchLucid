using ArchLucid.Application.Governance;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Builds <see cref="PolicyPackCoverageProofOptions"/> from scoped operational security findings.</summary>
public static class AgenticAiMcpPackCoverageProofOptionsBuilder
{
    public static async Task<PolicyPackCoverageProofOptions?> TryBuildForGovernanceScopeAsync(
        ScopeContext scope,
        string governanceScopeJson,
        IProjectScopedOperationalSecurityFindingRepository findingRepository,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(governanceScopeJson);
        ArgumentNullException.ThrowIfNull(findingRepository);

        if (!AgenticAiMcpGovernanceScopeProbe.MayRequireOperationalPathFindings(governanceScopeJson))
            return null;

        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);

        IReadOnlyList<OperationalSecurityFindingRecord> openFindings =
            await findingRepository.ListByScopeAsync(
                projectScope,
                OperationalSecurityFindingStatus.Open,
                cancellationToken).ConfigureAwait(false);

        IReadOnlyList<OperationalSecurityFindingRecord> recurredFindings =
            await findingRepository.ListByScopeAsync(
                projectScope,
                OperationalSecurityFindingStatus.Recurred,
                cancellationToken).ConfigureAwait(false);

        List<OperationalSecurityFindingRecord> secureNowFindings = [];

        AppendSecureNowFindings(secureNowFindings, openFindings);
        AppendSecureNowFindings(secureNowFindings, recurredFindings);

        if (secureNowFindings.Count == 0)
        {
            return new PolicyPackCoverageProofOptions();
        }

        Guid[] findingIds = secureNowFindings
            .Select(finding => finding.FindingId)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadataRows =
            await findingRepository.ListMetadataByFindingIdsInScopeAsync(
                projectScope,
                findingIds,
                cancellationToken).ConfigureAwait(false);

        Dictionary<Guid, List<OperationalSecurityFindingMetadataRecord>> metadataByFindingId = new();

        foreach (OperationalSecurityFindingMetadataRecord row in metadataRows)
        {
            if (!metadataByFindingId.TryGetValue(row.FindingId, out List<OperationalSecurityFindingMetadataRecord>? list))
            {
                list = [];
                metadataByFindingId[row.FindingId] = list;
            }

            list.Add(row);
        }

        Dictionary<Guid, IReadOnlyList<OperationalSecurityFindingMetadataRecord>> readonlyMetadata =
            metadataByFindingId.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<OperationalSecurityFindingMetadataRecord>)pair.Value);

        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> adapted =
            AgenticAiMcpOperationalFindingPathProofAdapter.Adapt(secureNowFindings, readonlyMetadata);

        return new PolicyPackCoverageProofOptions
        {
            SecureNowPathFindings = adapted,
            ContentSafetyFilterEnabled = false,
        };
    }

    private static void AppendSecureNowFindings(
        List<OperationalSecurityFindingRecord> destination,
        IReadOnlyList<OperationalSecurityFindingRecord> candidates)
    {
        foreach (OperationalSecurityFindingRecord? finding in candidates)
        {
            if (finding is null)
                continue;

            if (!string.Equals(
                    finding.SourceSystem,
                    SecureNowArchitectConstants.SourceSystem,
                    StringComparison.Ordinal))
            {
                continue;
            }

            destination.Add(finding);
        }
    }
}