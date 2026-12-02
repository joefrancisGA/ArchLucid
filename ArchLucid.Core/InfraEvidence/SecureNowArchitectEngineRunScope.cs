using System.Collections.Frozen;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Optional neighborhood scope for SecureNow architect engines (SA-13).</summary>
public sealed class SecureNowArchitectEngineRunScope
{
    private readonly FrozenSet<Guid> _seedCloudResourceIds = FrozenSet<Guid>.Empty;

    public IReadOnlySet<Guid> SeedCloudResourceIds
    {
        get => _seedCloudResourceIds;
        init => _seedCloudResourceIds = value.ToFrozenSet();
    }

    public bool IsFullEstate
    {
        get;
        init;
    }

    public static SecureNowArchitectEngineRunScope FullEstate() =>
        new()
        {
            IsFullEstate = true,
        };

    public static SecureNowArchitectEngineRunScope Neighborhood(IReadOnlySet<Guid> seedCloudResourceIds) =>
        new()
        {
            SeedCloudResourceIds = seedCloudResourceIds,
            IsFullEstate = false,
        };
}
