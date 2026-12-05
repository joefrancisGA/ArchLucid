using ArchLucid.Application.Replay.Historical.Retention;

namespace ArchLucid.Application.Replay.Historical.Execution;

/// <summary>Default host gate: recorded historical replay reports are never authorized without an explicit adapter.</summary>
public sealed class DenyRecordedReplayAuthority : IRecordedReplayAuthority
{
    public ValueTask<bool> IsAuthorizedAsync(HistoricalRetentionGrant grant, string descriptorSha256, CancellationToken cancellationToken) =>
        new(false);
}