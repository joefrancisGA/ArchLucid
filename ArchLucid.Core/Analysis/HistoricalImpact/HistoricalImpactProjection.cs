using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Core.Analysis.HistoricalImpact;

/// <summary>Derived metadata for one retained source. Links name records within that source.</summary>
public static class HistoricalImpactProjection
{
    public const int MaxRecords = 10_000;
    public const int MaxPayloadBytes = 4 * 1024 * 1024;
    public const int MaxPageSize = 16;

    public enum Product { Authority = 1, SecureNow = 2 }
    public enum WriteResult { Created, AlreadyCurrent, Conflict, SourceUnavailable }

    public sealed record Row(string RecordId, RecordKind Kind, bool Complete,
        IReadOnlyList<ComponentPin> Components, IReadOnlyList<InputLink> Inputs,
        IReadOnlyList<ComponentIdentity>? CompleteFor = null)
    {
        public Entry Bind(ProjectScopeKey scope) => new(scope, RecordId, Kind, Complete, Components, Inputs, CompleteFor);
    }

    public sealed record Source(Guid SourceId, Product Product, string WitnessSha256, IReadOnlyList<Row> Records);
    public sealed record RetainedSource(Guid SourceId, Source? Projection);
    public sealed record Page(IReadOnlyList<RetainedSource> Sources, Guid? NextAfterSourceId);

    public static bool IsIdentity(string? value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();

    public static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}
