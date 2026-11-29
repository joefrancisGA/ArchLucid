using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed partial class EvidenceValidationPipeline
{
    /// <inheritdoc />
    public ScopedEvidenceAssertions.Report DetectContradictions(ResourceAnalysisCoverage.Binding authorized,
        IReadOnlyList<ScopedEvidenceAssertions.Assertion> assertions, CancellationToken cancellationToken = default) =>
        ScopedEvidenceContradictionDetector.DetectContradictions(authorized, assertions, cancellationToken);
}
