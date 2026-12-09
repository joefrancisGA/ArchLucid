using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRootCauseRemediationPortfolioBindingSource
{
    Task<(RemediationPortfolioProposal Proposal, string ReviewedProposalSha256)?> TryGetReviewedProposalForRunAsync(
        string runId,
        CancellationToken cancellationToken = default);
}