using ArchLucid.Application.Audit;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;

namespace ArchLucid.Application.Runs;

/// <summary>Application read model for run detail timelines page bundle.</summary>
public sealed class RunDetailTimelinesBundleReadModel
{
    public IReadOnlyList<RunPipelineTimelineItemDto> PipelineTimeline
    {
        get;
        init;
    } = [];

    public IReadOnlyList<StageTimelineSummary> StageTimeline
    {
        get;
        init;
    } = [];
}