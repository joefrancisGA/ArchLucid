using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

namespace ArchLucid.Application.Architecture;

public sealed class NullSystemicRootCauseRemediationPortfolioBindingSource : ISystemicRootCauseRemediationPortfolioBindingSource
{
    public Task<(RemediationPortfolioProposal Proposal, string ReviewedProposalSha256)?> TryGetReviewedProposalForRunAsync(
        string runId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<(RemediationPortfolioProposal Proposal, string ReviewedProposalSha256)?>(null);
}