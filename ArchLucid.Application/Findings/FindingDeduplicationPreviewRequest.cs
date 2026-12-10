using ArchLucid.Decisioning.Findings;

namespace ArchLucid.Application.Findings;

public sealed record FindingDeduplicationPreviewRequest(
    EvidenceBoundFindingPairReviewService.Selection? Left,
    EvidenceBoundFindingPairReviewService.Selection? Right,
    EvidenceBoundFindingDeduplication.Proposal? Proposal = null);
