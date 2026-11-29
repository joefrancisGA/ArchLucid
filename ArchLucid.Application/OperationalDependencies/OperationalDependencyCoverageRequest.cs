using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Application.OperationalDependencies;

public sealed class OperationalDependencyCoverageRequest
{
    private static readonly TimeSpan MaximumInterval = TimeSpan.FromDays(366);

    private OperationalDependencyCoverageRequest(string serviceId, string environment, DateTimeOffset fromUtc,
        DateTimeOffset toUtc, IReadOnlyList<OperationalDependencyKind> kinds)
    {
        ServiceId = serviceId;
        Environment = environment;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        Kinds = kinds;
    }

    public string ServiceId { get; }
    public string Environment { get; }
    public DateTimeOffset FromUtc { get; }
    public DateTimeOffset ToUtc { get; }
    public IReadOnlyList<OperationalDependencyKind> Kinds { get; }

    public static OperationalDependencyCoverageRequest? TryCreate(
        string serviceId, string? environment, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, string? dependencyClasses)
    {
        if (string.IsNullOrWhiteSpace(serviceId) || serviceId.Length > 2048 || serviceId.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(environment) || environment.Length > 64 || environment.Any(char.IsControl)
            || fromUtc is not { } from || toUtc is not { } to || from >= to || to - from > MaximumInterval)
        {
            return null;
        }

        if (dependencyClasses is { Length: > 256 })
            return null;

        HashSet<OperationalDependencyKind> kinds = [];
        if (dependencyClasses is not null)
        {
            foreach (string token in dependencyClasses.Split(',', StringSplitOptions.TrimEntries))
            {
                if (!DefinedEnum.TryParse(token, ignoreCase: true, out OperationalDependencyKind kind)
                    || !string.Equals(Enum.GetName(kind), token, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                kinds.Add(kind);
            }
        }

        OperationalDependencyKind[] selected = kinds.Count == 0 ? Enum.GetValues<OperationalDependencyKind>() : kinds.Order().ToArray();
        return new OperationalDependencyCoverageRequest(serviceId, environment.Trim(), from.ToUniversalTime(),
            to.ToUniversalTime(), Array.AsReadOnly(selected));
    }
}
