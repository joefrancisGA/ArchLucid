using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Decisioning.Merge;

namespace ArchLucid.Application.Agents.Evidence;

/// <summary>Holds unproven agent findings in the review lane before persistence.</summary>
public sealed class AgentArchitectureFindingEmissionEnricher(AgentInventoryFindingVerifier verifier) : IAgentResultPostExecutionEnricher
{
    public async Task EnrichAsync(
        string runId,
        ArchitectureRequest request,
        AgentEvidencePackage evidence,
        IReadOnlyList<AgentResult> results,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(results);

        Dictionary<ArchitectureFinding, string> contradictions = new();
        // Do not cache positive receipts across results or runs. Each authority boundary rereads.
        foreach (AgentResult result in results)
        {
            if (result is null)
                continue;

            foreach (ArchitectureFinding finding in result.Findings)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (finding is null)
                    continue;

                finding.InventoryVerification = null;
                if (!AgentArchitectureFindingEmissionGate.CanRequestIndependentVerification(finding) ||
                    !Guid.TryParse(runId, out Guid activeRun) || activeRun == Guid.Empty ||
                    !Guid.TryParse(result.RunId, out Guid resultRun) || resultRun != activeRun ||
                    !Guid.TryParse(evidence.RunId, out Guid evidenceRun) || evidenceRun != activeRun)
                    continue;

                AgentInventoryFindingVerification verified = await verifier.VerifyAsync(runId, finding.InventoryClaim, cancellationToken);
                if (verified.Receipt is { } receipt)
                {
                    finding.InventoryVerification = receipt;
                    finding.Message = receipt.Claim.VerifiedStatement;
                    finding.Classification = FindingClassification.DecisionGradeFinding;
                    finding.PolicyRuleId = null;
                    finding.Category = "Inventory configuration";
                    finding.Severity = FindingSeverity.Info;
                    finding.SeverityStored = true;
                    finding.EnforcementTier = FindingEnforcementTier.Advisory;
                    finding.EnforcementTierStored = true;
                    finding.ReasoningTrace = null;
                    finding.IacStub = null;
                    finding.EstimatedUsdSavings = null;
                    finding.WhyThisIsNotGeneric = null;
                    finding.PrincipalArchitectValue = null;
                    finding.DecisionConsequence = null;
                    finding.TrustLabel = null;
                    finding.TrustLabelReason = null;
                }
                else if (verified.Contradiction is { } contradiction)
                {
                    contradictions[finding] = contradiction;
                }
            }
        }

        AgentArchitectureFindingEmissionGate.ApplyVerifiedToResults(results, runId, contradictions);
    }
}
