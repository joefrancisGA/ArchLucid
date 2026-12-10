using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Architecture;

internal sealed record PortfolioConcentrationEvaluationContext(
    bool WantsConcentration,
    bool IncludeRecordedConcentrationPreview,
    IReadOnlyList<SystemicRootCauseConcentrationContingency> ConcentrationContingencies,
    ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding? GraphBinding,
    ProjectScopeKey ProjectScope,
    Guid GraphSnapshotId);