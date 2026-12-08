using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs.TechnologyLedger;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public sealed class AgenticAiMcpRunRuleProofQueryService(
    IScopeContextProvider scopeContextProvider,
    IRunRepository runRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    ITechnologyLedgerRepository technologyLedgerRepository,
    ITechnologyConsistencyFindingEngine technologyConsistencyFindingEngine,
    IOptions<TechnologyConsistencyFindingEngineOptions> technologyConsistencyFindingEngineOptions,
    IFindingEvidenceLinkageFindingEngine findingEvidenceLinkageFindingEngine,
    IOptions<FindingEvidenceLinkageFindingEngineOptions> findingEvidenceLinkageFindingEngineOptions,
    IProjectScopedOperationalSecurityFindingRepository? operationalSecurityFindingRepository = null,
    IUnifiedGoldenManifestReader? unifiedGoldenManifestReader = null,
    IAzureInventorySnapshotRepository? azureInventorySnapshotRepository = null) : IAgenticAiMcpRunRuleProofQuery
{
    public async Task<IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow>?> TryGetAssignedRuleStatusesAsync(
        Guid runKey,
        CancellationToken cancellationToken = default)
    {
        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        RunRecord? run = await runRepository.GetByIdAsync(scope, runKey, cancellationToken).ConfigureAwait(false);

        if (run is null || string.IsNullOrWhiteSpace(run.GovernanceScopeJson))
            return null;

        HashSet<string> assignedKeys = AgenticAiMcpGovernanceScopeAssignedRuleKeys.CollectAssignedAgentRuleKeys(
            run.GovernanceScopeJson);

        if (assignedKeys.Count == 0)
            return [];

        AgenticAiMcpCuratedRulesFileDocument? curatedRules = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();

        if (curatedRules is null)
            return null;

        List<Finding> findings = await PreFinalizeGateParityFindingLoader.LoadAsync(
            runKey.ToString("D"),
            scope,
            run,
            findingsSnapshotRepository,
            technologyLedgerRepository,
            technologyConsistencyFindingEngine,
            technologyConsistencyFindingEngineOptions.Value,
            findingEvidenceLinkageFindingEngine,
            findingEvidenceLinkageFindingEngineOptions.Value,
            cancellationToken).ConfigureAwait(false);

        FindingsSnapshot? findingsSnapshot = null;

        if (run.FindingsSnapshotId is Guid snapshotId)
        {
            findingsSnapshot =
                await findingsSnapshotRepository.GetByIdAsync(scope, snapshotId, cancellationToken).ConfigureAwait(false);
        }

        string updatedScopeJson = PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes(
            run.GovernanceScopeJson,
            findings,
            findingsSnapshot);

        Guid? azureEvidencePackageId = AgenticAiMcpRunAzureEvidencePackageResolver.TryGetAzureEvidencePackageId(run);

        PolicyPackCoverageProofOptions? coverageProofOptions =
            await AgenticAiMcpPackCoverageProofOptionsBuilder.TryBuildAsync(
                scope,
                runKey,
                updatedScopeJson,
                operationalSecurityFindingRepository,
                unifiedGoldenManifestReader,
                azureInventorySnapshotRepository,
                azureEvidencePackageId,
                cancellationToken).ConfigureAwait(false);

        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> pathFindings =
            coverageProofOptions?.SecureNowPathFindings ?? [];

        bool contentSafetyEnabled = coverageProofOptions?.ContentSafetyFilterEnabled ?? false;

        AgenticAiMcpSecureNowPathRuleProofRequest pathRequest = new()
        {
            Findings = pathFindings,
            ContentSafetyFilterEnabled = contentSafetyEnabled,
        };

        List<AgenticAiMcpRunRuleProofStatusRow> rows = [];

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null)
                continue;

            string ruleId = rule.Id.Trim();

            if (!assignedKeys.Contains(ruleId))
                continue;

            if (rule.SecureNowPathEvidence is not null)
            {
                AgenticAiMcpSecureNowPathRuleProofResult pathProof =
                    AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(rule, pathRequest);

                rows.Add(MapPathProof(ruleId, pathProof));
            }
            else
            {
                AgenticAiMcpGoldenManifestRuleProofResult manifestProof =
                    AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(
                        ruleId,
                        coverageProofOptions?.ExecuteGoldenManifest,
                        rule.EvidenceHints);

                rows.Add(MapManifestProof(ruleId, manifestProof));
            }
        }

        rows.Sort(static (left, right) => string.Compare(left.RuleId, right.RuleId, StringComparison.OrdinalIgnoreCase));

        return rows;
    }

    private static AgenticAiMcpRunRuleProofStatusRow MapPathProof(
        string ruleId,
        AgenticAiMcpSecureNowPathRuleProofResult proof)
    {
        return new AgenticAiMcpRunRuleProofStatusRow
        {
            RuleId = ruleId,
            ProofStatus = proof.Status == AgenticAiMcpSecureNowPathRuleProofStatus.Proven ? "Proven" : "Unproven",
            Reason = proof.Reason,
        };
    }

    private static AgenticAiMcpRunRuleProofStatusRow MapManifestProof(
        string ruleId,
        AgenticAiMcpGoldenManifestRuleProofResult proof)
    {
        string status = proof.Status == AgenticAiMcpGoldenManifestRuleProofStatus.Proven ? "Proven" : "Unproven";

        return new AgenticAiMcpRunRuleProofStatusRow
        {
            RuleId = ruleId,
            ProofStatus = status,
            Reason = proof.Reason,
        };
    }
}