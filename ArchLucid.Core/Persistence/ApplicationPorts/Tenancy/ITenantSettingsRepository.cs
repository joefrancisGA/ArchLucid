using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>Per-tenant key/value overrides in <c>dbo.TenantSettings</c>.</summary>
public interface ITenantSettingsRepository
{
    Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken);

    Task UpsertAsync(Guid tenantId, string settingKey, string settingValue, CancellationToken cancellationToken);

    Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken);
    /// <summary>Reads the project and service policy from the authoritative settings store.</summary>
    async Task<TenantOperationalSafetySettingValues> ReadOperationalSafetySettingsAsync(
        Guid tenantId, string projectSettingKey, string? serviceSettingKey, CancellationToken ct)
    {
        string? project = await TryGetAsync(tenantId, projectSettingKey, ct);
        string? service = serviceSettingKey is null ? null : await TryGetAsync(tenantId, serviceSettingKey, ct);
        return new(project, service);
    }

    /// <summary>Changes one reserved policy row only if its current bytes match, without committing the supplied audit transaction.</summary>
    Task<bool> TryReplaceOperationalSafetySettingAsync(Guid tenantId, string settingKey, string? expected,
        string replacement, IArchLucidUnitOfWork work, CancellationToken ct) =>
        Task.FromException<bool>(new NotSupportedException("Transactional operational safety settings are unavailable."));
}

public sealed record TenantOperationalSafetySettingValues(string? Project, string? Service);
