using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Builds <see cref="PolicyPackCoverageProofOptions"/> for AI-06 coverage proof at pre-finalize.</summary>
public static class AgenticAiMcpPackCoverageProofOptionsBuilder
{
    public static async Task<PolicyPackCoverageProofOptions?> TryBuildAsync(
        ScopeContext scope,
        Guid runKey,
        string governanceScopeJson,
        IProjectScopedOperationalSecurityFindingRepository? findingRepository,
        IUnifiedGoldenManifestReader? manifestReader,
        IAzureInventorySnapshotRepository? inventorySnapshotRepository = null,
        Guid? azureEvidencePackageId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(governanceScopeJson);

        if (!AgenticAiMcpGovernanceScopeProbe.MayRequireAgenticCoverageProof(governanceScopeJson))
            return null;

        PolicyPackCoverageProofOptions options = new();

        if (AgenticAiMcpGovernanceScopeProbe.MayRequireOperationalPathFindings(governanceScopeJson)
            && findingRepository is not null)
        {
            options = await MergePathFindingsAsync(scope, findingRepository, options, cancellationToken)
                .ConfigureAwait(false);
        }

        if (manifestReader is not null)
        {
            GoldenManifest? manifest = await manifestReader
                .ReadByRunIdAsync(scope, runKey, cancellationToken)
                .ConfigureAwait(false);

            options = CopyOptions(options, executeGoldenManifest: manifest);
        }

        if (AgenticAiMcpGovernanceScopeProbe.MayRequireContentSafetyInventoryProbe(governanceScopeJson)
            && inventorySnapshotRepository is not null)
        {
            bool contentSafetyEnabled = await AgenticAiMcpContentSafetyInventoryLoader
                .TryDetectContentSafetyEnabledAsync(
                    scope,
                    inventorySnapshotRepository,
                    azureEvidencePackageId,
                    cancellationToken)
                .ConfigureAwait(false);

            options = CopyOptions(options, contentSafetyFilterEnabled: contentSafetyEnabled);
        }

        return options;
    }

    private static PolicyPackCoverageProofOptions CopyOptions(
        PolicyPackCoverageProofOptions source,
        GoldenManifest? executeGoldenManifest = null,
        bool? contentSafetyFilterEnabled = null)
    {
        return new PolicyPackCoverageProofOptions
        {
            ExecuteGoldenManifest = executeGoldenManifest ?? source.ExecuteGoldenManifest,
            SecureNowPathFindings = source.SecureNowPathFindings,
            ContentSafetyFilterEnabled = contentSafetyFilterEnabled ?? source.ContentSafetyFilterEnabled,
        };
    }

    private static async Task<PolicyPackCoverageProofOptions> MergePathFindingsAsync(
        ScopeContext scope,
        IProjectScopedOperationalSecurityFindingRepository findingRepository,
        PolicyPackCoverageProofOptions seed,
        CancellationToken cancellationToken)
    {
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
            return seed;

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

        return CopyOptions(seed, secureNowPathFindings: adapted);
    }

    private static PolicyPackCoverageProofOptions CopyOptions(
        PolicyPackCoverageProofOptions source,
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding>? secureNowPathFindings = null)
    {
        return new PolicyPackCoverageProofOptions
        {
            ExecuteGoldenManifest = source.ExecuteGoldenManifest,
            SecureNowPathFindings = secureNowPathFindings ?? source.SecureNowPathFindings,
            ContentSafetyFilterEnabled = source.ContentSafetyFilterEnabled,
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