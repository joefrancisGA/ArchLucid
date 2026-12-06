using ArchLucid.Contracts.Analysis;

namespace ArchLucid.Application.Analysis;

/// <summary>Coverage information consumed when checkpointing or replaying a SecureNow stage.</summary>
internal interface ISecureNowRecoveryStageOutput
{
    bool IdentityEvidenceIncomplete { get; }
    bool? ResourceAnalysisCoverageIncomplete { get; }
    string? ResourceAnalysisCoverageDigest { get; set; }
    ResourceAnalysisCoverageDetail? ResourceCoverageDetail { get; }
    bool IsCurrentCoverageBuild { get; }
}
