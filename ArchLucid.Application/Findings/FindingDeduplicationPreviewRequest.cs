namespace ArchLucid.Application.Findings;

public sealed record FindingDeduplicationPreviewRequest(
    EvidenceBoundFindingPairReviewService.Selection? Left,
    EvidenceBoundFindingPairReviewService.Selection? Right,
    FindingDeduplicationProposalBinding? Proposal = null);
