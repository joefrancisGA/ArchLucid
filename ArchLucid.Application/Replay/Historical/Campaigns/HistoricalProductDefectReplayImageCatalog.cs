using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Loads confirmed defect image bindings into the scoped recorded replay approval catalog (FND-108).</summary>
public sealed class HistoricalProductDefectReplayImageCatalog(IHistoricalProductDefectStore store)
{
    public async Task<IReadOnlyList<RecordedReplayImage>> ListApprovedAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<HistoricalProductDefectImageBinding> bindings =
            await store.ReadConfirmedImageBindingsAsync(cancellationToken).ConfigureAwait(false);

        return bindings.Select(HistoricalProductDefectReplayImageProjection.ToRecordedReplayImage).ToArray();
    }
}