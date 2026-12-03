using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public interface IApprovedArchitectureRegistryService
{
    Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken);

    Task<ApprovedArchitectureRegistryEntry> CreateAsync(
        ScopeContext scope,
        CreateApprovedArchitectureRegistryEntryRequest request,
        CancellationToken cancellationToken);

    Task<ApprovedArchitectureRegistryEntry> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken);
}

public sealed class ApprovedArchitectureRegistryService(
    IApprovedArchitectureRegistryRepository repository,
    TimeProvider timeProvider) : IApprovedArchitectureRegistryService
{
    private readonly IApprovedArchitectureRegistryRepository _repository =
        repository ?? throw new ArgumentNullException(nameof(repository));

    private readonly TimeProvider _timeProvider =
        timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    public Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return _repository.ListAsync(scope, cancellationToken);
    }

    public async Task<ApprovedArchitectureRegistryEntry> CreateAsync(
        ScopeContext scope,
        CreateApprovedArchitectureRegistryEntryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        string displayName = request.DisplayName?.Trim() ?? string.Empty;

        if (displayName.Length == 0)
            throw new ArgumentException("displayName is required.", nameof(request));

        string technologyName = request.TechnologyName?.Trim() ?? string.Empty;

        if (technologyName.Length == 0)
            throw new ArgumentException("technologyName is required.", nameof(request));

        DateTime nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        ApprovedArchitectureRegistryEntry entry = new()
        {
            EntryId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DisplayName = displayName,
            Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim(),
            TechnologyName = technologyName,
            Status = ApprovedArchitectureRegistryEntryStatus.Approved,
            CreatedUtc = nowUtc,
            UpdatedUtc = nowUtc,
        };

        await _repository.CreateAsync(scope, entry, cancellationToken);

        return entry;
    }

    public async Task<ApprovedArchitectureRegistryEntry> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (entryId == Guid.Empty)
            throw new ArgumentException("entryId is required.", nameof(entryId));

        DateTime nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        bool retired = await _repository.RetireAsync(scope, entryId, nowUtc, cancellationToken);

        if (!retired)
            throw new ApprovedArchitectureRegistryEntryNotFoundException(entryId);

        ApprovedArchitectureRegistryEntry? entry = await _repository.GetByEntryIdAsync(scope, entryId, cancellationToken);

        if (entry is null)
            throw new ApprovedArchitectureRegistryEntryNotFoundException(entryId);

        return entry;
    }
}
