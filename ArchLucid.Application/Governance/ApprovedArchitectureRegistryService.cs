using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public interface IApprovedArchitectureRegistryService
{
    Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken);

    Task<(ApprovedArchitectureRegistryEntry? Entry, bool Changed)> CreateAsync(
        ScopeContext scope,
        CreateApprovedArchitectureRegistryEntryRequest request,
        Guid entryId,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken);

    Task<(ApprovedArchitectureRegistryEntry Entry, bool Changed)> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        IArchLucidUnitOfWork unitOfWork,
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

    public async Task<(ApprovedArchitectureRegistryEntry? Entry, bool Changed)> CreateAsync(
        ScopeContext scope,
        CreateApprovedArchitectureRegistryEntryRequest request,
        Guid entryId,
        IArchLucidUnitOfWork unitOfWork,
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
            EntryId = entryId,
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

        if (await _repository.CreateAsync(scope, entry, cancellationToken, unitOfWork))
            return (entry, true);

        ApprovedArchitectureRegistryEntry existing =
            await _repository.GetByEntryIdAsync(scope, entryId, cancellationToken, unitOfWork)
            ?? throw new InvalidOperationException("The registry could not read the winning scoped entry.");

        if (!string.Equals(existing.DisplayName, entry.DisplayName, StringComparison.Ordinal)
            || !string.Equals(existing.TechnologyName, entry.TechnologyName, StringComparison.Ordinal)
            || !string.Equals(existing.Summary, entry.Summary, StringComparison.Ordinal))
        {
            return (null, false);
        }

        // Replay the creation receipt. Retirement changes the stored status and update time,
        // but it does not change the immutable creation data or the original response.
        DateTime createdUtc = DateTime.SpecifyKind(existing.CreatedUtc, DateTimeKind.Utc);
        entry.CreatedUtc = createdUtc;
        entry.UpdatedUtc = createdUtc;
        return (entry, false);
    }

    public async Task<(ApprovedArchitectureRegistryEntry Entry, bool Changed)> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (entryId == Guid.Empty)
            throw new ArgumentException("entryId is required.", nameof(entryId));

        DateTime nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        bool changed = await _repository.RetireAsync(scope, entryId, nowUtc, cancellationToken, unitOfWork);
        ApprovedArchitectureRegistryEntry? entry =
            await _repository.GetByEntryIdAsync(scope, entryId, cancellationToken, unitOfWork);

        if (entry is null)
            throw new ApprovedArchitectureRegistryEntryNotFoundException(entryId);

        return (entry, changed);
    }
}
