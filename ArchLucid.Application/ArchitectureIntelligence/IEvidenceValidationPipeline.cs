using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.ArchitectureIntelligence;

public interface IEvidenceValidationPipeline
{
    ScopedEvidenceAssertions.Report DetectContradictions(
        ResourceAnalysisCoverage.Binding authorized,
        IReadOnlyList<ScopedEvidenceAssertions.Assertion> assertions,
        CancellationToken cancellationToken = default);

    EvidenceValidationResult Validate(
        string findingId,
        IReadOnlyList<string> citedArtifactIds,
        IReadOnlyList<string> citedQuotes,
        IImmutableSourceStore sourceStore,
        string claimedConclusion);

    Task<EvidenceValidationResult> ValidateAsync(
        string findingId,
        IReadOnlyList<string> citedArtifactIds,
        IReadOnlyList<string> citedQuotes,
        IImmutableSourceStore sourceStore,
        string claimedConclusion,
        CancellationToken cancellationToken = default);
}
