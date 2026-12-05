using ArchLucid.Application.Common;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Operator writes for a global product defect. Confirmation requires one image binding and then freezes the row.</summary>
public sealed class HistoricalProductDefectRegistry(IHistoricalProductDefectStore store, IActorContext actors, TimeProvider time)
{
    public Task<HistoricalProductDefectWriteOutcome> CreateDraftAsync(
        Guid defectId,
        HistoricalLineage.ComponentKind componentKind,
        string componentId,
        IReadOnlyList<string> affectedVersions,
        IReadOnlyList<string> affectedSha256Digests,
        HistoricalCampaign.Severity severity,
        string correctedVersion,
        string correctedSha256,
        CancellationToken cancellationToken)
    {
        if (defectId == Guid.Empty || !IsIdentity(componentId) || componentId.Length > 128
            || !IsIdentity(correctedVersion) || correctedVersion.Length > 128
            || !IsDigest(correctedSha256) || !Enum.IsDefined(componentKind) || !Enum.IsDefined(severity)
            || affectedVersions is not { Count: > 0 } || affectedVersions.Any(version => !IsIdentity(version)))
            throw new ArgumentException("A draft product defect requires a component, affected versions, and a corrected build.");

        string actor = RequireActor();
        HistoricalProductDefectRecord draft = new(
            defectId,
            HistoricalProductDefectStatus.Draft,
            componentKind,
            componentId.Trim(),
            affectedVersions,
            affectedSha256Digests ?? [],
            severity,
            correctedVersion.Trim(),
            correctedSha256.Trim().ToLowerInvariant(),
            actor,
            time.GetUtcNow(),
            null,
            null,
            []);
        return store.CreateDraftAsync(draft, cancellationToken);
    }

    public Task<HistoricalProductDefectWriteOutcome> AddImageAsync(
        Guid defectId,
        HistoricalProductDefectImageBinding image,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (!IsReplayProduct(image.Product) || !IsIdentity(image.Mode)
            || !IsImageId(image.ImageId)
            || !IsIdentity(image.EngineBuild) || !IsIdentity(image.RuntimeVersion)
            || !IsIdentity(image.DependencyVersion) || !IsIdentity(image.ConfigurationVersion)
            || !IsIdentity(image.OutputSchema) || !IsIdentity(image.CanonicalizationVersion))
            throw new ArgumentException("A corrected replay image binding is incomplete.");

        RequireActor();
        return store.AddImageAsync(defectId, image, cancellationToken);
    }

    public Task<HistoricalProductDefectWriteOutcome> ConfirmAsync(Guid defectId, CancellationToken cancellationToken)
    {
        string actor = RequireActor();
        return store.ConfirmAsync(defectId, actor, time.GetUtcNow(), cancellationToken);
    }

    public Task<HistoricalProductDefectRecord?> ReadAsync(Guid defectId, CancellationToken cancellationToken) =>
        store.ReadAsync(defectId, cancellationToken);

    private string RequireActor()
    {
        string actor = actors.GetActorId();

        if (!IsIdentity(actor) || actor.Length > 128)
            throw new UnauthorizedAccessException("An ArchLucid operator identity is required.");

        return actor;
    }

    private static bool IsReplayProduct(string product) =>
        product is "ArchLucid" or "SecureNow";

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);

    private static bool IsImageId(string? imageId) => imageId is { Length: 71 }
        && imageId.StartsWith("sha256:", StringComparison.Ordinal)
        && imageId.AsSpan(7).IndexOfAnyExcept("0123456789abcdef") == -1;
}
