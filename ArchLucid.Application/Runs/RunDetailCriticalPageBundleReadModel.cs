using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Runs;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <summary>Application read model for run detail critical page bundle assembly (HTTP mapping stays in Api).</summary>
public sealed class RunDetailCriticalPageBundleReadModel
{
    public BuyerRunDetailSummaryDto BuyerSummary
    {
        get;
        init;
    } = null!;

    public RunSummaryDto? ProgressSummary
    {
        get;
        init;
    }

    public ManifestSummaryDto? ManifestSummary
    {
        get;
        init;
    }

    public Guid? ManifestId
    {
        get;
        init;
    }

    public IReadOnlyList<ArtifactDescriptor> ManifestArtifacts
    {
        get;
        init;
    } = [];

    public IReadOnlyList<ArtifactDescriptor> VerificationArtifacts
    {
        get;
        init;
    } = [];
}