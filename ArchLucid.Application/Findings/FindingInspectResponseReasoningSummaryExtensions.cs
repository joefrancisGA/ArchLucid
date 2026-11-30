using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Findings;

/// <summary>Attaches <see cref="FindingInspectResponse.ReasoningSummary" /> without mutating persistence read-models.</summary>
public static class FindingInspectResponseReasoningSummaryExtensions
{
    /// <summary>Copies <paramref name="source" /> and sets <see cref="FindingInspectResponse.ReasoningSummary" /> from the builder.</summary>
    public static FindingInspectResponse WithReasoningSummaryFromBuilder(
        this FindingInspectResponse source,
        IReasoningSummaryBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(builder);

        return source.CopyWithReasoningSummary(builder.TryBuild(source));
    }
}
